using wServer.realm;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class LayGroundOnDeath : Behavior
    {
        private readonly string ground;
        private readonly int delayMs;

        public LayGroundOnDeath(string ground, int delayMs)
        {
            this.ground = ground;
            this.delayMs = delayMs;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                World w = e.Host.Owner;
                var g = Oryx.GroundOf(ground);
                if (w == null || g == null) return;
                int x0 = (int)e.Host.X - g.half, y0 = (int)e.Host.Y - g.half;
                w.Timers.Add(new WorldTimer(delayMs, (world, t) =>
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
                }));
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
