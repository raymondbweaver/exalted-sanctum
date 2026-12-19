using wServer.realm.terrain;

namespace wServer.realm.setpieces
{
    internal class JotunnSetPiece : ISetPiece
    {
        private const int Radius = 17;
        private const double Reach = 17.5;

        public int Size
        {
            get { return Radius * 2 + 1; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            ushort rock;
            int cx = pos.X + Radius, cy = pos.Y + Radius;
            if (world.Manager.GameData.IdToTileType.TryGetValue("Jotunn Rock", out rock))
                for (int dy = -Radius; dy <= Radius; dy++)
                    for (int dx = -Radius; dx <= Radius; dx++)
                    {
                        int x = cx + dx, y = cy + dy;
                        if (dx * dx + dy * dy > Reach * Reach || x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) continue;
                        WmapTile tile = world.Map[x, y].Clone();
                        tile.TileId = rock;
                        tile.ObjType = 0;
                        world.Map[x, y] = tile;
                    }
            Entity e = Entity.Resolve(world.Manager, Oryx.Jotunn);
            e.Move(cx + 0.5f, cy + 0.5f);
            world.EnterWorld(e);
            world.BroadcastPacket(new networking.svrPackets.TextPacket
            {
                Name = "#" + (e.ObjectDesc.DisplayId ?? e.ObjectDesc.ObjectId),
                ObjectId = e.Id,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = ComingLine,
                CleanText = ""
            }, null);
        }

        public const string ComingLine = "Come face me in the Runic Tundra!";
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
