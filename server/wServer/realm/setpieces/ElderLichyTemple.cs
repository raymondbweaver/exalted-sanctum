using System;
using wServer.realm.terrain;
using db;

namespace wServer.realm.setpieces
{
    internal class ElderLichyTemple : ISetPiece
    {
        private static readonly string Floor = "Blue Floor";
        private static readonly string WallA = "Blue Wall";
        private static readonly string WallB = "Destructible Blue Wall";
        private static readonly string PillarA = "Blue Pillar";
        private static readonly string PillarB = "Broken Blue Pillar";

        private Random rand => wServer.logic.Behavior.Random;

        public int Size
        {
            get { return 26; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            var t = new int[25, 26];

            for (int x = 2; x < 23; x++)
                for (int y = 1; y < 24; y++)
                    t[x, y] = rand.Next()%10 == 0 ? 0 : 1;

            for (int y = 1; y < 24; y++)
                t[2, y] = t[22, y] = 2;
            for (int x = 2; x < 23; x++)
                t[x, 23] = 2;
            for (int x = 0; x < 3; x++)
                for (int y = 0; y < 3; y++)
                    t[x + 1, y] = t[x + 21, y] = 2;
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 5; y++)
                {
                    if ((x == 0 && y == 0) ||
                        (x == 0 && y == 4) ||
                        (x == 4 && y == 0) ||
                        (x == 4 && y == 4)) continue;
                    t[x, y + 21] = t[x + 20, y + 21] = 2;
                }

            for (int y = 0; y < 6; y++)
                t[9, 4 + 3*y] = t[15, 4 + 3*y] = 4;

            for (int x = 0; x < 25; x++)
                for (int y = 0; y < 26; y++)
                {
                    if (t[x, y] == 1 || t[x, y] == 0) continue;
                    double p = rand.NextDouble();
                    if (p < 0.1)
                        t[x, y] = 1;
                    else if (p < 0.4)
                        t[x, y]++;
                }

            int r = rand.Next(0, 4);
            for (int i = 0; i < r; i++)
                t = SetPieces.rotateCW(t);
            int w = t.GetLength(0), h = t.GetLength(1);

            XmlData dat = world.Manager.GameData;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    if (t[x, y] == 1)
                    {
                        WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                        tile.TileId = dat.IdToTileType[Floor];
                        tile.ObjType = 0;
                        world.Map[x + pos.X, y + pos.Y] = tile;
                    }
                    else if (t[x, y] == 2)
                    {
                        WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                        tile.TileId = dat.IdToTileType[Floor];
                        tile.ObjType = dat.IdToObjectType[WallA];
                        if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                        world.Map[x + pos.X, y + pos.Y] = tile;
                    }
                    else if (t[x, y] == 3)
                    {
                        WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                        tile.TileId = dat.IdToTileType[Floor];
                        world.Map[x + pos.X, y + pos.Y] = tile;
                        Entity wall = Entity.Resolve(world.Manager, dat.IdToObjectType[WallB]);
                        wall.Move(x + pos.X + 0.5f, y + pos.Y + 0.5f);
                        world.EnterWorld(wall);
                    }
                    else if (t[x, y] == 4)
                    {
                        WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                        tile.TileId = dat.IdToTileType[Floor];
                        tile.ObjType = dat.IdToObjectType[PillarA];
                        if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                        world.Map[x + pos.X, y + pos.Y] = tile;
                    }
                    else if (t[x, y] == 5)
                    {
                        WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                        tile.TileId = dat.IdToTileType[Floor];
                        tile.ObjType = dat.IdToObjectType[PillarB];
                        if (tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                        world.Map[x + pos.X, y + pos.Y] = tile;
                    }
                }

            Entity lich = Entity.Resolve(world.Manager, "Lich");
            lich.Move(pos.X + Size/2, pos.Y + Size/2);
            world.EnterWorld(lich);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
