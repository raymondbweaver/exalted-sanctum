using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int heldStar = -1;

        public bool HoldingAbility { get { return heldStar >= 0; } }

        private static bool IsHeldAbility(ObjectInfo item)
        {
            return item != null && (item.Activates.Any(a => a.Kind == "ShurikenAbility") || item.AbilityBlocks.Any(b => b.Activates.Any(a => a.Kind == "ShurikenAbility")));
        }

        private void NotePress(int slot, ObjectInfo used)
        {
            if (slot == 1 && IsHeldAbility(used)) heldStar = ItemAt(1);
        }

        public void ReleaseAbility(Vector2 at)
        {
            var me = host.Me;
            int star = heldStar;
            heldStar = -1;
            if (me == null || star < 0 || ItemAt(1) != star) return;
            host.SendNow(new UseItemPacket { Time = host.NowMs, Slot = MakeSlot(1), Position = new Position(at.x, at.y), UseType = UseItemPacket.UseEnd });
            ObjectInfo item;
            if (!data.Objects.TryGetValue(star, out item) || (Stat(me, StatsType.Effects2) & CombatSystem.Fx2Silenced) != 0) return;
            int cost = item.MpEndCost;
            if (Stat(me, StatsType.MP) < cost || item.Projectiles.Count == 0) return;
            if (Combat != null) Combat.PredictShoot(star, item, at);
            if (cost > 0)
            {
                OwnMpFor(me);
                me.Stats[StatsType.MP] = ownMp.Spend(Stat(me, StatsType.MP), cost, Time.time);
            }
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
