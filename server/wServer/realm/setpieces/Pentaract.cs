using System;
using wServer.realm.terrain;
using db;

namespace wServer.realm.setpieces
{
    internal class Pentaract : ISetPiece
    {
        private static readonly string Floor = "Scorch";

        private static readonly byte[,] Circle =
        {
            {0, 0, 1, 1, 1, 0, 0},
            {0, 1, 1, 1, 1, 1, 0},
            {1, 1, 1, 1, 1, 1, 1},
            {1, 1, 1, 1, 1, 1, 1},
            {1, 1, 1, 1, 1, 1, 1},
            {0, 1, 1, 1, 1, 1, 0},
            {0, 0, 1, 1, 1, 0, 0}
        };

        public int Size
        {
            get { return 41; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            XmlData data = world.Manager.GameData;
            ushort floor = data.IdToTileType[Floor];
            int cx = pos.X + 20, cy = pos.Y + 20;
            for (int i = 0; i < 5; i++)
            {
                double angle = i * 72 * Math.PI / 180;
                int tx = (int)Math.Floor(cx + 15 * Math.Cos(angle)), ty = (int)Math.Floor(cy + 15 * Math.Sin(angle));
                for (int x = 0; x < 7; x++)
                    for (int y = 0; y < 7; y++)
                        if (Circle[x, y] == 1) Lay(world, tx - 3 + x, ty - 3 + y, floor);
                Lay(world, tx + 3, ty - 3, floor);
            }

            Entity heart = Entity.Resolve(world.Manager, "New Pentaract");
            heart.Move(cx, cy);
            world.EnterWorld(heart);
        }

        private static void Lay(World world, int x, int y, ushort floor)
        {
            WmapTile tile = world.Map[x, y].Clone();
            tile.TileId = floor;
            tile.ObjType = 0;
            world.Map[x, y] = tile;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
