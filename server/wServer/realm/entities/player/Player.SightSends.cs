using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const float FarPlayerTiles = 30f;
        public const int FarPlayerStatusMs = 400;

        internal int SightRadiusNow { get { return Radius; } }

        struct ShotKeep { public int Until; public float Reach; }
        readonly Dictionary<Entity, ShotKeep> shotKept = new Dictionary<Entity, ShotKeep>();

        internal void BringForShot(Entity owner, int lifetimeMs, float reach)
        {
            shotKept[owner] = new ShotKeep { Until = LogicTicker.ServerMs + lifetimeMs, Reach = reach };
            if (!clientEntities.Add(owner)) return;
            TickProfile.VolleyOwnersBrought++;
            client.SendPacket(new UpdatePacket
            {
                Tiles = new UpdatePacket.TileData[0],
                NewObjects = new[] { owner.ToDefinition(this) },
                RemovedObjectIds = new int[0]
            });
            BirthEffects.SendAfterUpdate(this, new[] { owner });
        }

        bool KeptForShot(Entity e)
        {
            if (shotKept.Count == 0) return false;
            ShotKeep keep;
            if (!shotKept.TryGetValue(e, out keep)) return false;
            double d2 = MathsUtils.DistSqr(e.X, e.Y, X, Y);
            if (d2 <= (World.ShotRadius + 1) * (World.ShotRadius + 1))
            {
                if (LogicTicker.ServerMs < keep.Until) return true;
                if (Math.Sqrt(d2) - keep.Reach <= SightRadiusNow + 1) return true;
            }
            shotKept.Remove(e);
            return false;
        }

        bool FarStatusWaits(Entity e, int tick)
        {
            if (e == this || !(e is Player)) return false;
            if (MathsUtils.DistSqr(e.X, e.Y, X, Y) <= FarPlayerTiles * FarPlayerTiles) return false;
            int every = Manager.Logic.TicksFor(FarPlayerStatusMs);
            if (every <= 1 || (tick + e.Id) % every == 0) return false;
            TickProfile.FarStatusesHeld++;
            return true;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
