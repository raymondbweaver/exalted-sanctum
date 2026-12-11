using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.loot
{
    public class KilledLast : ILootDef
    {
        private readonly double range;
        private readonly string[] others;
        private readonly ILootDef[] children;
        private ushort[] types;

        public KilledLast(double range, string[] others, params ILootDef[] children)
        {
            this.range = range;
            this.others = others;
            this.children = children;
        }

        public bool IsLast(RealmManager manager, Enemy enemy)
        {
            if (enemy == null || enemy.Owner == null) return false;
            if (types == null)
                types = others.Select(o => { ushort t; return manager.GameData.IdToObjectType.TryGetValue(o, out t) ? t : (ushort)0; }).ToArray();
            return enemy.GetNearestEntity(range, false, e => !e.isDead && Array.IndexOf(types, e.ObjectType) != -1) == null;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (!IsLast(manager, enemy)) return;
            foreach (ILootDef c in children)
                c.Populate(manager, enemy, playerDat, rand, lootDefs);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
