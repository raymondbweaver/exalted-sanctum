using System;
using db;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using Char = db.Char;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private static Item SavedItem(Client client, ushort type)
        {
            Item item = client.Manager.GameData.SavedItem(type);
            if (item != null || type == 0xffff) return item;
            log.WarnFormat("{0} holds unknown item type 0x{1:x4}; the slot is emptied (see server/setup/tools/remap-item-types.ps1)", client.Describe(), type);
            return null;
        }

        private readonly db.ItemData.JsonCache[] invJson = NewJsonCaches(12);
        internal static db.ItemData.JsonCache[] NewJsonCaches(int n)
        {
            var c = new db.ItemData.JsonCache[n];
            for (int i = 0; i < n; i++) c[i] = new db.ItemData.JsonCache();
            return c;
        }

        private string accountKey;

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            if (Paused) stats[StatsType.Effects] = StatBox.Int((int) stats[StatsType.Effects] | (int) ConditionEffects.Stasis);
            stats[StatsType.AccountId] = StatBox.Int(AccountId);
            stats[StatsType.SinkOffset] = StatBox.Int(SinkLevel);
            var realm = Owner as worlds.GameWorld;
            stats[StatsType.Seasonal] = StatBox.Int(Seasonal ? 1 : 0);
            if (realm != null && realm.OpenedAt > 0) stats[StatsType.RealmOpenedAt] = StatBox.Int(realm.OpenedAt);

            stats[StatsType.Experience] = StatBox.Int(Experience - GetLevelExp(Level));
            stats[StatsType.ExperienceGoal] = StatBox.Int(ExperienceGoal);
            stats[StatsType.Level] = StatBox.Int(Level);

            stats[StatsType.CurrentFame] = StatBox.Int(CurrentFame);
            stats[StatsType.Fame] = StatBox.Int(Fame);
            stats[StatsType.FameGoal] = StatBox.Int(FameGoal);
            stats[StatsType.Stars] = StatBox.Int(Stars);
            ExportDiscoverable(stats);

            var guild = Guild.Of(accountKey ?? (accountKey = AccountId.ToString()));
            stats[StatsType.Guild] = guild.Name;
            stats[StatsType.GuildRank] = StatBox.Int(guild.Rank);

            stats[StatsType.Credits] = StatBox.Int(Credits);
            stats[StatsType.Keys] = StatBox.Int(Keys);
            stats[StatsType.NameChosen] = StatBox.Int(NameChosen ? 1 : 0);
            stats[StatsType.BloodRitual] = StatBox.Int(BloodRitualLevel);
            stats[StatsType.AccountLevel] = StatBox.Int(AccountLevel);
            stats[StatsType.AccountLevelEarned] = StatBox.Int(EarnedAccountLevel);
            stats[StatsType.AccountXp] = StatBox.Int((int)Math.Min(AccountXp, int.MaxValue));
            ExportExaltationStats(stats);
            ExportTitleStats(stats);
            stats[StatsType.Texture1] = StatBox.Int(Texture1);
            stats[StatsType.Texture2] = StatBox.Int(Texture2);
            stats[StatsType.ArcaneStyle] = StatBox.Int(ArcaneStyle);
            ExportEntranceStats(stats);
            stats[StatsType.WorldPlayers] = StatBox.Int(Owner?.PlayerCount ?? 0);
            stats[StatsType.Skin] = StatBox.Int(ShownSkin);

            stats[StatsType.Glowing] = StatBox.Int(Glowing);
            stats[StatsType.SetProjectile] = StatBox.Int(SetProjectile);
            stats[StatsType.BaseSkin] = StatBox.Int(Skin);
            stats[StatsType.HP] = StatBox.Int(HP);
            stats[StatsType.MP] = StatBox.Int(MP);

            for (int i = 0; i < 12; i++)
                stats[(StatsType)((int)StatsType.InvData0 + i)] = invJson[i].Get(Inventory.Data[i]);

            stats[StatsType.Inventory0] = StatBox.Int((Inventory[0] != null ? Inventory[0].ObjectType : -1));
            stats[StatsType.Inventory1] = StatBox.Int((Inventory[1] != null ? Inventory[1].ObjectType : -1));
            stats[StatsType.Inventory2] = StatBox.Int((Inventory[2] != null ? Inventory[2].ObjectType : -1));
            stats[StatsType.Inventory3] = StatBox.Int((Inventory[3] != null ? Inventory[3].ObjectType : -1));
            stats[StatsType.Inventory4] = StatBox.Int((Inventory[4] != null ? Inventory[4].ObjectType : -1));
            stats[StatsType.Inventory5] = StatBox.Int((Inventory[5] != null ? Inventory[5].ObjectType : -1));
            stats[StatsType.Inventory6] = StatBox.Int((Inventory[6] != null ? Inventory[6].ObjectType : -1));
            stats[StatsType.Inventory7] = StatBox.Int((Inventory[7] != null ? Inventory[7].ObjectType : -1));
            stats[StatsType.Inventory8] = StatBox.Int((Inventory[8] != null ? Inventory[8].ObjectType : -1));
            stats[StatsType.Inventory9] = StatBox.Int((Inventory[9] != null ? Inventory[9].ObjectType : -1));
            stats[StatsType.Inventory10] = StatBox.Int((Inventory[10] != null ? Inventory[10].ObjectType : -1));
            stats[StatsType.Inventory11] = StatBox.Int((Inventory[11] != null ? Inventory[11].ObjectType : -1));

            if (Boost == null) CalculateBoost();

            stats[StatsType.MaximumHP] = StatBox.Int(Stats[0] + Boost[0]);
            stats[StatsType.MaximumMP] = StatBox.Int(Stats[1] + Boost[1]);
            stats[StatsType.Attack] = StatBox.Int(Stats[2] + Boost[2]);
            stats[StatsType.Defense] = StatBox.Int(Stats[3] + Boost[3]);
            stats[StatsType.Speed] = StatBox.Int(Stats[4] + Boost[4]);
            stats[StatsType.Vitality] = StatBox.Int(Stats[5] + Boost[5]);
            stats[StatsType.Wisdom] = StatBox.Int(Stats[6] + Boost[6]);
            stats[StatsType.Dexterity] = StatBox.Int(Stats[7] + Boost[7]);

            if (Owner is worlds.IUnderwater)
                stats[StatsType.OxygenBar] = StatBox.Int(OxygenBar);
            if (Owner is worlds.IceCitadel)
                stats[StatsType.Blizzard] = StatBox.Int(Blizzard);

            stats[StatsType.HPBoost] = StatBox.Int(Boost[0]);
            stats[StatsType.MPBoost] = StatBox.Int(Boost[1]);
            stats[StatsType.AttackBonus] = StatBox.Int(Boost[2]);
            stats[StatsType.DefenseBonus] = StatBox.Int(Boost[3]);
            stats[StatsType.SpeedBonus] = StatBox.Int(Boost[4]);
            stats[StatsType.VitalityBonus] = StatBox.Int(Boost[5]);
            stats[StatsType.WisdomBonus] = StatBox.Int(Boost[6]);
            stats[StatsType.DexterityBonus] = StatBox.Int(Boost[7]);

            stats[StatsType.XpBoost] = XpBoost;
            stats[StatsType.PowerLevel] = StatBox.Int(PowerLevel);
            stats[StatsType.SummonPower] = StatBox.Int((int)Math.Round(SummonPower));
            stats[StatsType.ProjectileSpeedMult] = StatBox.Int((int)System.Math.Round(ShotSpeedMult * 1000));
            stats[StatsType.ProjectileLifeMult] = StatBox.Int((int)System.Math.Round(ShotLifeMult * 1000));

            stats[StatsType.LootDropTimer] = StatBox.Int(LootDropTimer);
            stats[StatsType.LootTierTimer] = StatBox.Int(LootTierTimer);
            stats[StatsType.Party] = StatBox.Int(Party != null ? Party.ID : -1);
            stats[StatsType.PartyLeader] = StatBox.Int(Party != null ? (Party.Leader == this ? 1 : 0) : 0);
        }

        public void SaveToCharacter()
        {
            Char chr = client.Character;
            chr.Exp = Experience;
            chr.Level = Level;
            chr.Tex1 = Texture1;
            chr.Tex2 = Texture2;
            chr.ArcaneStyle = ArcaneStyle;
            chr.Effect = Effect;
            chr.Skin = Skin;
            chr.PermaSkin = PermaSkin ? 1 : 0;
            chr.CurrentFame = Fame;
            chr.HitPoints = HP;
            chr.MagicPoints = MP;
            chr.Equipment = Inventory.Select(_ => _ == null ? (ushort)0xffff : _.ObjectType).ToArray();
            chr.EquipData = Inventory.Data;
            chr.MaxHitPoints = Stats[0];
            chr.MaxMagicPoints = Stats[1];
            chr.Attack = Stats[2];
            chr.Defense = Stats[3];
            chr.Speed = Stats[4];
            chr.HpRegen = Stats[5];
            chr.MpRegen = Stats[6];
            chr.Dexterity = Stats[7];
            chr.XpBoost = XpBoost;
            chr.LootDropTimer = LootDropTimer;
            chr.LootTierTimer = LootTierTimer;
            chr.QuickSlots = QuickSlotsText();
            chr.BackpackSlots = BackpackSlots;
            chr.BloodRitual = BloodRitualLevel;
            SaveHeldChest(chr);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
