using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const string EnchanterObject = "New Enchanter Vault";
        private static Random enchantRandom => wServer.logic.Behavior.Random;

        private DustState dust;
        private bool dustReading;
        private int dustReadAt;
        private int[] dustOwed;
        private const int DustRetryMs = 2000;
        private int lastEnchant;
        private EnchantTotals enchants = new EnchantTotals();

        private EnchantTable Enchanting { get { return Manager.GameData.Enchant; } }

        private DustState DustOf()
        {
            if (dust == null) ReadDustAgain();
            return dust;
        }

        public bool DustKnown { get { return DustOf() != null; } }

        private const string DustUnknown = "Your dust is still being read. Try again in a moment.";

        private void LoadDust(PlayerPreload pre)
        {
            dust = pre.Dust;
            if (dust == null) log.WarnFormat("Dust of {0} could not be read with the character ({1}): unknown until it is read again", Client.Describe(), pre.DustError);
        }

        private void ReadDustAgain()
        {
            if (dustReading || (dustReadAt != 0 && unchecked(Environment.TickCount - dustReadAt) < DustRetryMs)) return;
            dustReading = true;
            dustReadAt = Environment.TickCount;
            var storage = Storage;
            DatabaseStep(db => db.ReadDust(storage), (read, error) =>
            {
                dustReading = false;
                if (error != null || read == null) return;
                dust = read;
                if (dustOwed != null)
                {
                    var owed = dustOwed;
                    dustOwed = null;
                    for (int k = 0; k < owed.Length; k++) if (owed[k] > 0) DustGained(k, AddDust(k, owed[k]));
                }
                if (Owner != null) SendDust();
            });
        }

        private void SaveDust()
        {
            if (dust == null) return;
            var storage = Storage;
            var d = dust.Copy();
            Client.SaveWith("dust", db => db.SaveDust(storage, d));
        }

        private void SendDust()
        {
            var d = DustOf();
            if (d == null) return;
            Client.SendPacket(new EnchantStatePacket
            {
                Dust = (int[])d.Dust.Clone(),
                Caps = Enumerable.Range(0, d.Dust.Length).Select(k => d.Cap(Enchanting.Settings, k)).ToArray(),
                TutorialDone = d.Tutorial
            });
        }

        public int DustAmount(int kind) { var d = DustOf(); return d == null ? -1 : d.Dust[kind]; }

        public int AddDust(int kind, int amount)
        {
            var d = DustOf();
            if (d == null) return 0;
            int before = d.Dust[kind];
            d.Dust[kind] = Math.Max(0, Math.Min(d.Cap(Enchanting.Settings, kind), before + amount));
            SaveDust();
            SendDust();
            return d.Dust[kind] - before;
        }

        private bool NearEnchanter()
        {
            float range = Enchanting.Settings.Range;
            if (Owner.StaticObjects.Values.Any(o => o.ObjectDesc != null && o.ObjectDesc.ObjectId == EnchanterObject && this.Dist(o) <= range))
                return true;
            var map = Owner.Map;
            int r = (int)Math.Ceiling(range);
            for (int x = (int)X - r; x <= (int)X + r; x++)
                for (int y = (int)Y - r; y <= (int)Y + r; y++)
                {
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    ObjectDesc desc;
                    if (map[x, y].ObjType == 0 || !Manager.GameData.ObjectDescs.TryGetValue(map[x, y].ObjType, out desc) || desc.ObjectId != EnchanterObject) continue;
                    float dx = x + 0.5f - X, dy = y + 0.5f - Y;
                    if (dx * dx + dy * dy <= range * range) return true;
                }
            return false;
        }

        private void EnchantRefused(string text, int slot)
        {
            Client.SendPacket(new EnchantResultPacket { Success = false, Message = text, Slot = slot });
            SendError(text);
        }

        public void Enchant(byte mode, int slot, int objectType, int lockMask, int artifactSlot = -1, int artifactType = -1, byte artifactFrom = 0)
        {
            if (AccountLevel < AccountLevels.Enchanter) { EnchantRefused(AccountLevels.EnchanterLocked, slot); return; }
            if (!(Owner is Vault)) { EnchantRefused("The Enchanter is in your Vault", slot); return; }
            if (!NearEnchanter()) { EnchantRefused("Stand at the Enchanter to enchant", slot); return; }
            if (mode == EnchantRules.Open) { SendDust(); return; }
            if (mode == EnchantRules.Tutorial) { EnchantTutorial(); return; }
            if (mode != EnchantRules.Reroll) return;

            int now = Environment.TickCount;
            if (lastEnchant != 0 && now - lastEnchant < Enchanting.Settings.CooldownMs) { EnchantRefused("Wait a moment before enchanting again.", slot); return; }
            if (tradeTarget != null) { EnchantRefused("You cannot enchant while trading.", slot); return; }
            if (slot < 0 || slot >= Inventory.Length || Inventory[slot] == null || Inventory[slot].ObjectType != objectType)
            {
                EnchantRefused("That item is no longer in your inventory.", slot);
                return;
            }
            var item = Inventory[slot];
            var data = Inventory.Data[slot];
            EnchantSlotsDef slots;
            if (!Enchanting.Slots.TryGetValue(item.ObjectType, out slots) || data == null || data.Rarity < 1)
            {
                EnchantRefused("This item has no enchantment slots.", slot);
                return;
            }
            int rarity = Math.Min(EnchantRules.MaxSlots, data.Rarity);
            int locked = EnchantRules.LockedCount(lockMask, rarity);
            if (locked >= rarity) { EnchantRefused("All slots are marked as locked, no reroll will happen", slot); return; }
            EnchantArtifactDef artifact = null;
            var store = artifactFrom == EnchantRules.FromForgeStorage ? ((Vault)Owner).ForgeChest : null;
            var holder = artifactFrom == EnchantRules.FromForgeStorage ? (store == null ? null : store.Inventory) : Inventory;
            if (artifactSlot >= 0)
            {
                if (holder == null || (holder == Inventory && artifactSlot == slot) || artifactSlot >= holder.Length || holder[artifactSlot] == null
                    || holder[artifactSlot].ObjectType != artifactType
                    || !Enchanting.Artifacts.TryGetValue(artifactType, out artifact))
                {
                    EnchantRefused("That artifact is no longer in your inventory.", slot);
                    return;
                }
                if (!Enchanting.Lists.ContainsKey(artifact.List)) { EnchantRefused("That artifact cannot be used at the Enchanter yet.", slot); return; }
            }
            int cost = EnchantRules.RerollCost(slots, Enchanting.Settings, rarity, locked);
            int artifactCost = EnchantRules.ArtifactCost(artifact, Enchanting.Settings, locked);
            var d = DustOf();
            if (d == null) { EnchantRefused(DustUnknown, slot); return; }
            var need = new int[d.Dust.Length];
            need[slots.Dust] += cost;
            if (artifact != null) need[artifact.Dust] += artifactCost;
            for (int k = 0; k < need.Length; k++)
                if (d.Dust[k] < need[k]) { EnchantRefused("Not enough dust", slot); return; }

            for (int k = 0; k < need.Length; k++) d.Dust[k] -= need[k];
            data = Inventory.Data[slot] = data.Snapshot();
            data.Enchantments = EnchantRules.Roll(Enchanting, item.Labels ?? new string[0], rarity, data.Enchantments, lockMask, enchantRandom.NextDouble,
                artifact != null ? artifact.List : slots.List, item.ObjectId);
            bool usedUp = artifact != null && enchantRandom.NextDouble() < artifact.ConsumeProb;
            if (usedUp)
            {
                UseUpArtifact(holder, artifactSlot);
                if (store != null) store.UpdateCount++;
            }
            lastEnchant = now;
            SaveDust();
            SendDust();
            if (slot < 4) CalculateBoost();
            UpdateCount++;
            Client.SendPacket(new EnchantResultPacket
            {
                Success = true,
                Message = "Enchanted " + item.ObjectId + (usedUp ? "; " + ArtifactName(artifact) + " was consumed" : ""),
                Slot = slot
            });
        }

        private void EnchantTutorial()
        {
            var d = DustOf();
            if (d == null) { EnchantRefused(DustUnknown, -1); return; }
            var set = Enchanting.Settings;
            if (d.Tutorial) { SendDust(); return; }
            ushort type;
            int free = Enumerable.Range(4, 8).Where(s => Inventory[s] == null).DefaultIfEmpty(-1).First();
            if (free < 0) { EnchantRefused("Inventory Full", -1); return; }
            if (!Manager.GameData.IdToObjectType.TryGetValue(set.TutorialItem, out type)) { EnchantRefused("Something went wrong. Try again later!", -1); return; }
            var item = Manager.GameData.Items[type];
            Inventory[free] = item;
            Inventory.Data[free] = Enchanted(Manager.GameData, item, null, set.TutorialRarity);
            d.Tutorial = true;
            AddDust(set.TutorialDust, set.TutorialDustAmount);
            UpdateCount++;
            Client.SendPacket(new EnchantResultPacket { Success = true, Message = "Tutorial", Slot = free });
        }

        private void UseUpArtifact(Inventory holder, int slot)
        {
            var a = holder[slot];
            ushort less;
            if (a.StackKind != null && a.Quantity > 1 && Manager.GameData.IdToObjectType.TryGetValue(a.StackName(a.Quantity - 1), out less))
                holder[slot] = Manager.GameData.Items[less];
            else
            {
                holder[slot] = null;
                holder.Data[slot] = null;
            }
        }

        private string ArtifactName(EnchantArtifactDef a)
        {
            Item item;
            return Manager.GameData.Items.TryGetValue((ushort)a.Type, out item) && !string.IsNullOrEmpty(item.DisplayId) ? item.DisplayId : a.Id;
        }

        public static ItemData Enchanted(XmlData data, Item item, ItemData itemData, int rarity)
        {
            EnchantSlotsDef slots;
            if (item == null || !data.Enchant.Slots.TryGetValue(item.ObjectType, out slots)) return null;
            var d = itemData ?? new ItemData();
            d.Rarity = Math.Max(0, Math.Min(EnchantRules.MaxSlots, rarity));
            d.Enchantments = d.Rarity > 0
                ? EnchantRules.Roll(data.Enchant, item.Labels ?? new string[0], d.Rarity, null, 0, enchantRandom.NextDouble, slots.List, item.ObjectId) : null;
            return d;
        }

        public static ItemData RollDrop(XmlData data, Item item, float slotMod = 1f, int min = 0, bool seasonal = false)
        {
            EnchantSlotsDef slots;
            if (item == null || !data.Enchant.Slots.TryGetValue(item.ObjectType, out slots)) return null;
            if (seasonal) slotMod *= slots.SeasonalSlotMod;
            int rarity = EnchantRules.RollRarity(slots, slotMod, enchantRandom.NextDouble, min);
            return rarity > 0 ? Enchanted(data, item, null, rarity) : null;
        }

        public static ItemData RollForged(XmlData data, Item item, int min)
        {
            EnchantSlotsDef slots;
            if (item == null || !data.Enchant.Slots.TryGetValue(item.ObjectType, out slots)) return null;
            return Enchanted(data, item, null, EnchantRules.RollRarity(slots, slots.ForgeSlotMod, enchantRandom.NextDouble, min));
        }

        public static int ForgeMinRarity(XmlData data, IEnumerable<KeyValuePair<Item, ItemData>> used)
        {
            var r = used.Where(u => u.Key != null && data.Enchant.Slots.ContainsKey(u.Key.ObjectType)).Select(u => u.Value == null ? 0 : u.Value.Rarity).ToList();
            return r.Count == 0 ? 0 : Math.Max(0, Math.Min(EnchantRules.MaxSlots, r.Min()));
        }

        private void AddEnchantmentBoosts()
        {
            var codes = new List<int>();
            var itemBonus = new int[8];
            for (int i = 0; i < 4; i++)
            {
                if (Inventory[i] == null) continue;
                foreach (var b in Inventory[i].StatsBoost)
                {
                    int idx = BoostIndex(b.Key);
                    if (idx >= 0 && idx < 8) itemBonus[idx] += b.Value;
                }
                var data = Inventory.Data[i];
                if (data != null && data.Enchantments != null)
                    codes.AddRange(data.Enchantments.Take(Math.Min(EnchantRules.MaxSlots, data.Rarity)));
            }
            enchants = EnchantRules.Sum(Enchanting, codes);
            var boosts = EnchantRules.StatBoosts(enchants, itemBonus);
            for (int i = 0; i < 8; i++) Boost[i] += boosts[i];
        }

        public float EnchantDamage { get { return Math.Max(0f, 1f + enchants.WeaponDamage / 100f); } }
        public float EnchantFireRate { get { return Math.Max(0.1f, 1f + enchants.FireRate / 100f); } }
        internal float EnchantShotSpeed { get { return 1f + enchants.Speed / 100f; } }
        internal float EnchantShotLife { get { return 1f + enchants.Lifetime / 100f; } }
        public float EnchantDamageTaken { get { return Math.Max(0f, 1f - enchants.Resist / 100f); } }
        public float EnchantMpCost { get { return Math.Max(0f, 1f - enchants.MpCost / 100f); } }
        public int EnchantXpPercent { get { return (int)Math.Round(enchants.Xp, MidpointRounding.AwayFromZero); } }
        public float EnchantLoot { get { return 1f + enchants.Loot / 100f; } }
        internal float EnchantStatMod { get { return Math.Max(0f, 1f + enchants.StatMod / 100f); } }
        internal float EnchantSummonPower { get { return enchants.SummonPower; } }

        public float EnchantHpRegen(bool inCombat)
        {
            return (enchants.LifeRegen + enchants.LifeRegenPct / 100f * (Stats[0] + Boost[0])) * (inCombat ? 1f : 2f);
        }

        public float EnchantMpRegen(bool inCombat)
        {
            return (enchants.ManaRegen + enchants.ManaRegenPct / 100f * (Stats[1] + Boost[1])) * (inCombat ? 1f : 2f);
        }

        private void ExportEnchantStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.EnchantDamage] = StatBox.Int((int)Math.Round(EnchantDamage * 1000));
            stats[StatsType.EnchantFireRate] = StatBox.Int((int)Math.Round(EnchantFireRate * 1000));
        }

        private static readonly ConcurrentDictionary<long, ProcEffect> enchantTags = new ConcurrentDictionary<long, ProcEffect>();
        private readonly Dictionary<long, long> enchantProcReady = new Dictionary<long, long>();

        private ProcEffect EnchantTag(int code, int index, EnchantEffect e)
        {
            return enchantTags.GetOrAdd((long)code << 8 | (uint)index,
                _ => new ProcEffect(EnchantRules.ProcTag(e, EnchantRules.LevelOf(code)), index));
        }

        private void RunEnchantProcs(RealmTime time, string family, Position origin, float angle, Entity target)
        {
            for (int slot = 0; slot < 4; slot++)
            {
                var item = Inventory[slot];
                var data = Inventory.Data[slot];
                if (item == null || data == null || data.Enchantments == null) continue;
                int n = Math.Min(Math.Min(EnchantRules.MaxSlots, data.Rarity), data.Enchantments.Length);
                for (int k = 0; k < n; k++)
                {
                    var d = Enchanting.Get(data.Enchantments[k]);
                    if (d == null) continue;
                    for (int i = 0; i < d.Effects.Count; i++)
                    {
                        var e = d.Effects[i];
                        if (e.Tag == null || e.Tag.Name.LocalName != family) continue;
                        var eff = EnchantTag(data.Enchantments[k], i, e);
                        if (!eff.Runs || !ProcAllowed(eff)) continue;
                        long key = (long)slot << 40 | (long)k << 32 | (uint)(data.Enchantments[k] << 4 | i);
                        long ready;
                        if (enchantProcReady.TryGetValue(key, out ready) && time.tickTimes < ready) continue;
                        bool roll = eff.Proc >= 1 || procRandom.NextDouble() < eff.Proc;
                        if (!roll) continue;
                        enchantProcReady[key] = time.tickTimes + eff.CooldownMS;
                        RunProc(time, item, eff, origin, angle, target);
                    }
                }
            }
        }

        private static int DustKind(string dustType)
        {
            string s = (dustType ?? "").Trim();
            return s.EndsWith("Dust") ? Array.IndexOf(EnchantRules.DustKeys, s.Substring(0, s.Length - 4).ToLowerInvariant()) : -1;
        }

        private void DustGained(int kind, int amount)
        {
            if (amount <= 0) return;
            var d = DustOf();
            if (d == null) return;
            Client.SendPacket(new NotificationPacket
            {
                ObjectId = Id,
                Text = string.Format("Gained +{0} {1}! ({2}/{3})", amount, EnchantRules.Dusts[kind], d.Dust[kind], d.Cap(Enchanting.Settings, kind)),
                Color = new ARGB(0xFF000000 | EnchantRules.DustColors[kind])
            });
        }

        private bool UseDustItem(ActivateEffect eff)
        {
            int kind = DustKind(eff.DustType);
            if (kind < 0 || eff.Amount <= 0) { SendError("Unknown dust."); return false; }
            var d = DustOf();
            if (d == null) { SendError(DustUnknown); return false; }
            if (d.Dust[kind] >= d.Cap(Enchanting.Settings, kind)) { SendError("Your " + EnchantRules.Dusts[kind] + " is at its cap."); return false; }
            DustGained(kind, AddDust(kind, eff.Amount));
            return true;
        }

        private bool RaiseDustCap(ActivateEffect eff)
        {
            int kind = DustKind(eff.DustType);
            if (kind < 0 || eff.Amount <= 0) { SendError("Unknown dust."); return false; }
            var d = DustOf();
            if (d == null) { SendError(DustUnknown); return false; }
            d.CapBonus[kind] += eff.Amount;
            SaveDust();
            SendDust();
            SendInfo(EnchantRules.Dusts[kind] + " cap: " + d.Cap(Enchanting.Settings, kind));
            return true;
        }

        public void BossDust(Enemy enemy, int damage)
        {
            List<SoulboundDustDef> kinds;
            if (enemy.ObjectDesc == null || !Enchanting.BossDust.TryGetValue(enemy.ObjectDesc.ObjectId, out kinds)) return;
            foreach (var s in kinds)
            {
                if (!s.ForLevel(WorldLimits.DifficultyThousandths(enemy.Owner ?? Owner))) continue;
                if (s.Threshold > 0 && damage < s.Threshold * enemy.MaxHP) continue;
                if (s.Prob < 1 && enchantRandom.NextDouble() >= s.Prob) continue;
                int amount = enchantRandom.Next(s.Min, Math.Max(s.Min, s.Max) + 1);
                double modDust = DungeonEffects != null ? DungeonEffects.DustMult : 1.0;
                amount = (int)Math.Round(amount * (100.0 + enchants.DustGain) / 100.0 * DustAccelerator(s.Dust) * modDust * (Seasonal ? 1.0 + s.SeasonalBonus : 1.0), MidpointRounding.AwayFromZero);
                if (DustOf() == null)
                {
                    if (dustOwed == null) dustOwed = new int[EnchantRules.Dusts.Length];
                    dustOwed[s.Dust] += amount;
                    continue;
                }
                DustGained(s.Dust, AddDust(s.Dust, amount));
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
