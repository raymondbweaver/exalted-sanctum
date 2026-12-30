using System;
using System.Collections.Generic;
using System.Linq;
using db;
using Newtonsoft.Json.Linq;
using wServer.logic.loot;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.plugins
{
    internal sealed class KeepEntries : Behavior
    {
        internal static bool Wanted(JObject root)
        {
            return root["loot"] != null && root["loot"].OfType<JObject>().SelectMany(r => r.DescendantsAndSelf()).OfType<JObject>().Any(r => (bool?)r["byEntry"] ?? false);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { (host as Enemy)?.DamageCounter.KeepEntries(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal sealed class EntryThreshold : ILootDef
    {
        private readonly double share, least;
        private readonly ILootDef[] children;

        public EntryThreshold(double share, double least, ILootDef[] children)
        {
            this.share = share;
            this.least = least;
            this.children = children;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (playerDat == null || LootShare.Of(enemy, playerDat.Item2) < Math.Max(least, share * enemy.DamageCounter.EntryOf(playerDat.Item1.AccountId))) return;
            foreach (var i in children) i.Populate(manager, enemy, null, rand, lootDefs);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
