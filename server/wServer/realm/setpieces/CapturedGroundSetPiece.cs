using System;
using wServer.realm.terrain;
using db;

namespace wServer.realm.setpieces
{
    internal class CapturedGroundSetPiece : ISetPiece
    {
        private readonly string name;
        private readonly string[] spawn;
        private static readonly System.Collections.Generic.HashSet<string> LaidByFight =
            new System.Collections.Generic.HashSet<string> { "Tower Obstacle Large", "Tower Obstacle Small" };

        private readonly float at;

        public CapturedGroundSetPiece(string name, string[] spawn, float at = 0.5f)
        {
            this.name = name;
            this.spawn = spawn;
            this.at = at;
        }

        public int Size
        {
            get
            {
                var g = Oryx.GroundOf(name);
                return g != null ? 2 * g.half + 1 : 5;
            }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            var g = Oryx.GroundOf(name);
            int size = Size;
            if (g != null)
            {
                XmlData dat = world.Manager.GameData;
                for (int y = 0; y < size && y < g.rows.Length; y++)
                    for (int x = 0; x < size && x < g.rows[y].Length; x++)
                    {
                        string tileName;
                        ushort type;
                        if (g.rows[y][x] == '.' || !g.key.TryGetValue(g.rows[y][x].ToString(), out tileName) ||
                            !dat.IdToTileType.TryGetValue(tileName, out type))
                            continue;
                        int wx = pos.X + x, wy = pos.Y + y;
                        if (wx < 0 || wy < 0 || wx >= world.Map.Width || wy >= world.Map.Height) continue;
                        WmapTile tile = world.Map[wx, wy].Clone();
                        tile.TileId = type;
                        tile.ObjType = 0;
                        world.Map[wx, wy] = tile;
                    }
                foreach (object[] o in g.objects ?? new object[0][])
                {
                    ushort kind;
                    double ox = pos.X + Convert.ToDouble(o[1]), oy = pos.Y + Convert.ToDouble(o[2]);
                    int wx = (int)ox, wy = (int)oy;
                    if (LaidByFight.Contains((string)o[0]) ||
                        !dat.IdToObjectType.TryGetValue((string)o[0], out kind) || wx < 0 || wy < 0 || wx >= world.Map.Width || wy >= world.Map.Height)
                        continue;
                    ObjectDesc desc;
                    if (dat.ObjectDescs.TryGetValue(kind, out desc) && desc.Enemy)
                    {
                        Entity e = Entity.Resolve(world.Manager, kind);
                        e.Move((float)ox, (float)oy);
                        world.EnterWorld(e);
                        continue;
                    }
                    WmapTile tile = world.Map[wx, wy].Clone();
                    tile.ObjType = kind;
                    if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                    world.Map[wx, wy] = tile;
                }
            }
            foreach (string id in spawn)
            {
                Entity e = Entity.Resolve(world.Manager, id);
                e.Move(pos.X + size / 2 + at, pos.Y + size / 2 + at);
                world.EnterWorld(e);
            }
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
