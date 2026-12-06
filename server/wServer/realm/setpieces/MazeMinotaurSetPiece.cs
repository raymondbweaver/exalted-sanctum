using wServer.realm.terrain;

namespace wServer.realm.setpieces
{
    internal class MazeMinotaurSetPiece : ISetPiece
    {
        private static readonly string[] Layout =
        {
            "++WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW++",
            "++++++++++++W+++++++++W+++++W++++++",
            "W++++++++WWWW+++++++++W+++++W++W++W",
            "W++W++W+++++W++W+++W++W++W++WWWW++W",
            "W+++++W++++++++W+++W+++++W++++++++W",
            "W++WWWWWWWWWWWWW+++WWWWWWWWWWW++W+W",
            "W++++W.......................W++++W",
            "W++++W.......................W++++W",
            "W++++W.......................W+WWWW",
            "WWWW+W...PP+++++++++++++PP...W+W++W",
            "W+W++W...PP+++++++++++++PP...W+W++W",
            "W+W++W...+++++++++++++++++...W++++W",
            "W++++W...+++++++++++++++++...W++++W",
            "W++++W...+++++++++++++++++...W++++W",
            "W++++W...+++++++++++++++++...W++++W",
            "W++WWW...+++++++++++++++++...WWW++W",
            "W+++++...+++++++++++++++++...+++++W",
            "W+++++...+++++++++++++++++...+++++W",
            "W+++++...+++++++++++++++++...+++++W",
            "W++WWW...+++++++++++++++++...WWW++W",
            "W++++W...+++++++++++++++++...W++++W",
            "W+W++W...+++++++++++++++++...W++++W",
            "W++++W...+++++++++++++++++...WWWW+W",
            "WWWW+W...+++++++++++++++++...W++++W",
            "W++++W...PP+++++++++++++PP...W++++W",
            "W++++W...PP+++++++++++++PP...W++++W",
            "W+WWWW.......................W+WWWW",
            "W++++W.......................W++W+W",
            "W++++W.......................W++W+W",
            "W+W++WWWWWWWWWWW+++WWWWWWWWWWW++++W",
            "W+W++++W+++++++W+++W+++W++++++++++W",
            "W++++++W+++++++W+++W+++WWWW++++W++W",
            "W+++W++WWW++W++++++++++W+++++W++++W",
            "++++W+++++++W++++++++++++++++W+++++",
            "++WWWWWWWWWWWWWWWWWWWWWWWWWWWWWWW++"
        };

        public int Size
        {
            get { return 35; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            var dat = world.Manager.GameData;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    char c = Layout[y][x];
                    WmapTile tile = world.Map[x + pos.X, y + pos.Y].Clone();
                    tile.TileId = dat.IdToTileType[c == '.' ? "Shatters Castle Brick Floor" : "Shatters Cobble"];
                    tile.ObjType = c == 'W' ? dat.IdToObjectType["Shatters King Wall"] : c == 'P' ? dat.IdToObjectType["Shatters King Pillar"] : (ushort)0;
                    if (tile.ObjType != 0 && tile.ObjId == 0) tile.ObjId = world.GetNextEntityId();
                    world.Map[x + pos.X, y + pos.Y] = tile;
                }
            Entity e = Entity.Resolve(world.Manager, "Maze Minotaur");
            e.Move(pos.X + Size / 2 + 0.5f, pos.Y + Size / 2 + 0.5f);
            world.EnterWorld(e);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
