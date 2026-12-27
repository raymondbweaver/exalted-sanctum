using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private ExaltationProgress exaltations = new ExaltationProgress();
        private int exaltationTotal;
        private Dictionary<int, int[]> classExaltations = new Dictionary<int, int[]>();
        private int armorProficiency, weaponProficiency;
        private int exaltationReward = Exaltation.NoReward;
        private bool exaltationClaimable;
        private HashSet<int> ownedPetSkins = new HashSet<int>();
        private static Random exaltRandom => wServer.logic.Behavior.Random;

        private sealed class ExaltClass { public ushort Type; public string Id; public int Weapon, Armor; }
        private static List<ExaltClass> exaltClasses;

        private List<ExaltClass> ExaltClasses
        {
            get
            {
                if (exaltClasses != null) return exaltClasses;
                var list = new List<ExaltClass>();
                foreach (var kv in Manager.GameData.ObjectsOfClass("Player"))
                {
                    if (kv.Value.Element("SlotTypes") == null) continue;
                    int[] slots = Utils.FromCommaSepString32(kv.Value.Element("SlotTypes").Value);
                    list.Add(new ExaltClass { Type = kv.Key, Id = (string)kv.Value.Attribute("id"), Weapon = slots[0], Armor = slots.Length > 2 ? slots[2] : 0 });
                }
                return exaltClasses = list;
            }
        }

        private int[] LevelsOf(int classType)
        {
            int[] l;
            return classExaltations.TryGetValue(classType, out l) ? l : new int[Exaltation.StatCount];
        }

        public int ExaltationInCombatMs { get { return armorProficiency * Exaltation.InCombatMsPerLevel; } }

        public float ExaltationLoot
        {
            get
            {
                int all = ExaltClasses.Count * Exaltation.StatCount * Exaltation.MaxLevel;
                return 1f + (weaponProficiency * Exaltation.LootPercentPerLevel + (exaltationTotal >= all ? Exaltation.AllExaltedLootPercent : 0)) / 100f;
            }
        }

        private void RecountExaltations()
        {
            classExaltations[ObjectType] = exaltations.Level;
            exaltationTotal = classExaltations.Values.Sum(l => l.Sum());
            var me = ExaltClasses.FirstOrDefault(c => c.Type == ObjectType);
            armorProficiency = me == null ? 0 : Exaltation.GroupLevel(ExaltClasses.Where(c => c.Armor == me.Armor).Select(c => LevelsOf(c.Type)));
            weaponProficiency = me == null ? 0 : Exaltation.GroupLevel(ExaltClasses.Where(c => c.Weapon == me.Weapon).Select(c => LevelsOf(c.Type)));

            var table = Manager.GameData.Exaltations;
            int classSum = exaltations.Level.Sum(), classAll = Exaltation.StatCount * table.MaxLevel;
            int skin = ClassSkinType();
            bool skinOwned = skin < 0 || client.Account.OwnedSkins.Contains(skin);
            int reward = Exaltation.NoReward, left = int.MaxValue;
            bool claimable = false;
            for (int i = 0; i < table.Rewards.Count; i++)
            {
                if (PetSkinOwned(table.Rewards[i])) continue;
                int need = table.Rewards[i].Count - exaltationTotal;
                if (need <= 0) { reward = i; claimable = true; break; }
                if (need < left) { reward = i; left = need; }
            }
            if (!claimable && !skinOwned && (classSum >= classAll || classAll - classSum <= left))
            {
                reward = Exaltation.ClassReward;
                claimable = classSum >= classAll;
            }
            exaltationReward = reward;
            exaltationClaimable = claimable;
        }

        private int ClassSkinType()
        {
            ushort type;
            var me = ExaltClasses.FirstOrDefault(c => c.Type == ObjectType);
            return me != null && Manager.GameData.IdToObjectType.TryGetValue(string.Format(Manager.GameData.Exaltations.ClassSkin, me.Id), out type) ? type : -1;
        }

        private bool PetSkinOwned(ExaltationReward r)
        {
            ushort type;
            return !Manager.GameData.IdToObjectType.TryGetValue(r.PetSkin, out type) || ownedPetSkins.Contains(type);
        }

        public float ExaltationDamage { get { return Exaltation.DamagePerMille(exaltations.Level) / 1000f; } }

        public int ExaltationXpPercent { get { return Exaltation.XpPercent(exaltations.Level); } }

        private void LoadExaltations(PlayerPreload pre)
        {
            if (pre.Exaltations != null)
            {
                exaltations = pre.Exaltations;
                classExaltations = pre.ClassExaltations;
                ownedPetSkins = pre.OwnedPetSkins;
            }
            else log.WarnFormat("Exaltations of {0} could not be read", Name);
            RecountExaltations();
        }

        private void AddExaltationBoosts()
        {
            var table = Manager.GameData.Exaltations;
            for (int i = 0; i < Exaltation.StatCount; i++) Boost[i] += table.Bonus(i, exaltations.Level[i]);
        }

        private int ExaltationBonus(int stat) { return Manager.GameData.Exaltations.Bonus(stat, exaltations.Level[stat]); }

        private void ExportExaltationStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.ExaltedHP] = StatBox.Int(ExaltationBonus(0));
            stats[StatsType.ExaltedMP] = StatBox.Int(ExaltationBonus(1));
        }

        private void ExportOwnExaltationStats(IDictionary<StatsType, object> stats)
        {
            for (int i = 2; i < Exaltation.StatCount; i++) stats[(StatsType)Exaltation.BonusStat[i]] = StatBox.Int(ExaltationBonus(i));
            stats[StatsType.ExaltationDamage] = StatBox.Int(Exaltation.DamagePerMille(exaltations.Level));
            for (int i = 0; i < Exaltation.StatCount; i++) stats[(StatsType)((int)StatsType.ExaltProgress0 + i)] = StatBox.Int(exaltations.Completions[i]);
            stats[StatsType.ExaltTotal] = StatBox.Int(exaltationTotal);
            stats[StatsType.ExaltProficiency] = StatBox.Int(Exaltation.PackState(armorProficiency, weaponProficiency, exaltationReward, exaltationClaimable));
        }

        public void ExaltationKill(Enemy boss)
        {
            if (Owner is worlds.OryxmaniaSanctuary) return;
            var table = Manager.GameData.Exaltations;
            var stats = table.StatsOfBoss(boss.ObjectDesc.ObjectId, req => Owner != null && Owner.EnteredWith.Contains(req)).ToList();
            if (boss.ObjectDesc.ExaltationBannerStat >= 0) stats.Add(boss.ObjectDesc.ExaltationBannerStat);
            else if (boss.SpecialSpawnOf != null && boss.ObjectDesc.ObjectId == "ExaltationBanner")
                stats.AddRange(table.StatsOfBoss(boss.SpecialSpawnOf, req => Owner != null && Owner.EnteredWith.Contains(req)));
            if (stats.Count == 0 || GetMaxed().Count < 8) return;
            foreach (int stat in stats)
            {
                int n;
                double extra = table.ExtraChance(stat, boss.ObjectDesc.ObjectId);
                int count = extra > 0 && exaltRandom.NextDouble() < extra ? 2 : 1;
                if (Owner != null && Owner.Advanced) count = exaltRandom.NextDouble() < 0.66 ? 3 : 2;
                exaltations.Bosses[stat].TryGetValue(boss.ObjectDesc.ObjectId, out n);
                exaltations.Bosses[stat][boss.ObjectDesc.ObjectId] = n + count;
                exaltations.Completions[stat] += count;
                int level = Math.Max(exaltations.Level[stat], table.LevelFor(exaltations.Completions[stat]));
                if (level > exaltations.Level[stat])
                {
                    exaltations.Level[stat] = level;
                    SendInfo("You completed all challenges and have Exalted " + table.Stats[stat].Name + "!");
                }
                else if (level < table.MaxLevel)
                    SendInfo("Complete " + (table.Needed(level + 1) - exaltations.Completions[stat]) + " more to permanently increase " +
                             table.Stats[stat].Name + " by " + table.Stats[stat].Bonus);
                SaveExaltation(stat);
            }
            RecountExaltations();
            CalculateBoost();
            UpdateCount++;
        }

        public void SetExaltation(int classType, int stat, int level)
        {
            var table = Manager.GameData.Exaltations;
            level = Math.Max(0, Math.Min(level, table.MaxLevel));
            int accId = AccountId;
            if (classType == ObjectType)
            {
                exaltations.Level[stat] = level;
                exaltations.Completions[stat] = table.Needed(level);
                SaveExaltation(stat);
                Exalted();
                return;
            }
            DatabaseStep(db =>
            {
                var p = db.ReadExaltations(accId, classType);
                p.Level[stat] = level;
                p.Completions[stat] = table.Needed(level);
                db.WriteExaltation(accId, classType, stat, p);
                return p;
            }, (p, error) =>
            {
                if (error != null) { SendError("The Exaltation could not be saved, try again."); return; }
                classExaltations[classType] = p.Level;
                Exalted();
            });
        }

        private void Exalted()
        {
            RecountExaltations();
            CalculateBoost();
            (Owner as worlds.Vault)?.GoldStatues(classExaltations);
            UpdateCount++;
        }

        public void ClaimExaltationReward()
        {
            if (Owner is worlds.Vault) { SendError("You can only claim rewards outside the Vault"); return; }
            if (!exaltationClaimable) { SendError("No Exaltation reward to claim"); return; }
            var table = Manager.GameData.Exaltations;
            int accId = AccountId;
            if (exaltationReward == Exaltation.ClassReward)
            {
                int skin = ClassSkinType();
                Client.QueueDatabaseOperation(db => db.AddOwnedSkin(accId, skin));
                var acc = Client.Account;
                if (!acc.OwnedSkins.Contains(skin)) acc._OwnedSkins = string.IsNullOrEmpty(acc._OwnedSkins) ? skin.ToString() : acc._OwnedSkins + "," + skin;
                SendInfo("Exaltation Reward: " + Manager.GameData.ObjectTypeToId[(ushort)skin] + " skin. Change skins in your Vault.");
            }
            else
            {
                var r = table.Rewards[exaltationReward];
                ushort skin = Manager.GameData.IdToObjectType[r.PetSkin];
                Client.QueueDatabaseOperation(db => db.AddOwnedPetSkin(accId, skin));
                ownedPetSkins.Add(skin);
                SendInfo("Exaltation Reward: " + r.PetSkin + ". It is in your Pet Wardrobe.");
            }
            RecountExaltations();
            UpdateCount++;
        }

        private void SaveExaltation(int stat)
        {
            int accId = AccountId, cls = ObjectType;
            var p = exaltations;
            Client.QueueDatabaseOperation(db => db.WriteExaltation(accId, cls, stat, p));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
