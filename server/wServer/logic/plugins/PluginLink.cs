using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.logic.plugins
{
    internal static class PluginLink
    {
        internal static bool Killed(Enemy e)
        {
            return e != null && e.isDead && (e.HP <= 0 || e.KilledByAdmin) && e.DamageCounter.LastHitter != null;
        }

        internal static bool Hurt(Enemy source, Enemy target, double share, double floor, double most, double? absorbed = null)
        {
            if (target == null || target == source || target.isDead || target.Owner == null || target.Fight != null && !target.Fight.Running) return false;
            int least = Math.Max(Math.Max(1, target.HpFloor), (int)Math.Ceiling(floor * target.MaxHP));
            int whole = (int)Math.Round(share * target.MaxHP), loss = Math.Max(0, Math.Min(whole, target.HP - least));
            foreach (int account in source.DamageCounter.ByAccount().Keys) target.DamageCounter.Enter(account, target.HP);
            target.HP -= loss;
            target.UpdateCount++;
            if (loss > 0) target.Owner.BroadcastPacket(new DamagePacket { TargetId = target.Id, Damage = (ushort)Math.Min(loss, ushort.MaxValue), ObjectId = source.Id }, null);

            if (absorbed != null)
            {
                target.DamageCounter.Link(source.DamageCounter.ByAccount(), loss, whole - loss, absorbed.Value * target.MaxHP);
                return true;
            }
            var hits = source.DamageCounter.GetPlayerData();
            double all = hits.Sum(h => (double)h.Item2);
            foreach (var h in hits)
            {
                int part = (int)Math.Min(whole * h.Item2 / all, most * target.MaxHP);
                if (part > 0) target.DamageCounter.BledBy(h.Item1, part);
            }
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
