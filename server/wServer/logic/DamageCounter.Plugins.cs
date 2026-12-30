using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.logic
{
    public partial class DamageCounter
    {
        internal void Keep(Func<int, bool> account)
        {
            foreach (var p in hitters.Select(h => h.Key).Where(p => !account(p.AccountId)).ToList()) hitters.Remove(p);
            if (linked != null) foreach (int a in linked.Keys.Where(a => !account(a)).ToList()) linked.Remove(a);
        }

        internal void Bank(Dictionary<int, int> byAccount)
        {
            if (hitters.All(h => h.Key.Owner != null)) return;
            foreach (var h in hitters.Where(h => h.Key.Owner == null).ToList())
            {
                int had;
                byAccount.TryGetValue(h.Key.AccountId, out had);
                byAccount[h.Key.AccountId] = had + h.Value;
                hitters.Remove(h.Key);
            }
        }

        internal void GiveBack(Player player, int damage)
        {
            int had;
            hitters.TryGetValue(player, out had);
            hitters[player] = had + damage;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
