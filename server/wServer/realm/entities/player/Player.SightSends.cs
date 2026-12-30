using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm.terrain;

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

        internal bool MayBringForShot(Entity owner)
        {
            if (Withheld(owner)) return false;
            int x = (int)owner.X, y = (int)owner.Y;
            if (Owner != null && Owner.FloorFillSight) return SightContains(x, y) && OverGround(owner);
            return SightContains(x, y) && TileSent(x, y);
        }

        internal void SquaresChanged(List<IntPoint> squares)
        {
            if (Owner == null || tiles == null) return;
            lastScanX = -1;
            fillX = -1;
            var map = Owner.Map;
            var list = new List<UpdatePacket.TileData>();
            foreach (var i in squares)
            {
                if (i.X >= tiles.Width || i.Y >= tiles.Height || tiles[i.X, i.Y] == 0) continue;
                byte count = map[i.X, i.Y].UpdateCount;
                if (!WmapTile.NeedsSend(tiles[i.X, i.Y], count)) continue;
                tiles[i.X, i.Y] = count;
                list.Add(new UpdatePacket.TileData { X = (short)i.X, Y = (short)i.Y, Tile = (Tile)map[i.X, i.Y].TileId });
            }
            if (list.Count > 0) client.SendPacket(new UpdatePacket { Tiles = list.ToArray(), NewObjects = new ObjectDef[0], RemovedObjectIds = new int[0] });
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
                if (Math.Sqrt(d2) - keep.Reach <= SightRadiusNow + 1 && MayBringForShot(e)) return true;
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
// Last modified by raymond at 3:22 AM EST December 30th, 2026
