using wServer.realm;
using wServer.realm.terrain;
using db;

namespace wServer.logic.behaviors
{
    internal class LayGroundOnDeath : Behavior
    {
        private readonly string ground;
        private readonly int delayMs;
        private readonly string at;

        public LayGroundOnDeath(string ground, int delayMs, string at = null)
        {
            this.ground = ground;
            this.delayMs = delayMs;
            this.at = at;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                Entity middle = e.Host;
                if (at != null)
                {
                    ushort type;
                    if (e.Host.Manager.GameData.IdToObjectType.TryGetValue(at, out type))
                        middle = e.Host.GetNearestEntity(40, type) ?? e.Host;
                }
                Lay(middle, ground, delayMs);
            };
        }

        internal static void Lay(Entity host, string ground, int delayMs)
        {
            World w = host.Owner;
            var g = Oryx.GroundOf(ground);
            if (w == null || g == null) return;
            int x0 = (int)host.X - g.half, y0 = (int)host.Y - g.half;
            System.Action<World> lay = world =>
            {
                XmlData dat = world.Manager.GameData;
                for (int y = 0; y < g.rows.Length; y++)
                    for (int x = 0; x < g.rows[y].Length; x++)
                    {
                        string tileName;
                        ushort type;
                        if (g.rows[y][x] == '.' || !g.key.TryGetValue(g.rows[y][x].ToString(), out tileName) ||
                            !dat.IdToTileType.TryGetValue(tileName, out type))
                            continue;
                        int wx = x0 + x, wy = y0 + y;
                        if (wx < 0 || wy < 0 || wx >= world.Map.Width || wy >= world.Map.Height) continue;
                        WmapTile tile = world.Map[wx, wy].Clone();
                        tile.TileId = type;
                        world.Map[wx, wy] = tile;
                    }
            };
            if (delayMs <= 0) lay(w);
            else w.Timers.Add(new WorldTimer(delayMs, (world, t) => lay(world)));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class LayGround : Behavior
    {
        private readonly string ground;
        private readonly int delayMs;

        public LayGround(string ground, int delayMs)
        {
            this.ground = ground;
            this.delayMs = delayMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            LayGroundOnDeath.Lay(host, ground, delayMs);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
