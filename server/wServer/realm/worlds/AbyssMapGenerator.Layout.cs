using System;

namespace wServer.realm.worlds
{
    public static partial class AbyssMapGenerator
    {
        private static int Counted(Piece piece)
        {
            return piece != null && piece.Prefab == AbyssPrefabs.FortQuad ? 4 : 1;
        }

        private static int Pick(Random random, int[][] table)
        {
            int total = 0;
            foreach (int[] row in table) total += row[row.Length - 1];
            int roll = random.Next(total);
            for (int i = 0; i < table.Length; i++)
            {
                roll -= table[i][table[i].Length - 1];
                if (roll < 0) return i;
            }
            return table.Length - 1;
        }

        private static Layout BuildLayout(Random random, Variant v)
        {
            var layout = new Layout();
            int sx = Width / 2 - SpawnSize / 2 + random.Next(-20, 21), sy = Height / 2 - SpawnSize / 2 + random.Next(-20, 21);
            int spawnW = SpawnSize, spawnH = SpawnSize;
            if (random.Next(7) < 4)
            {
                if (random.Next(4) == 0) spawnH -= 2;
                else spawnW -= 2;
            }
            layout.Spawn = new Room { Area = new Rect(sx, sy, spawnW, spawnH), Kind = RoomKind.Spawn };
            if (v.Spawn != null)
            {
                layout.Spawn.Piece = new Piece(v.Spawn, 0);
                layout.Spawn.Area = new Rect(sx, sy, v.Spawn.Width, v.Spawn.Height);
                layout.Spawn.FreeDoors.AddRange(layout.Spawn.Piece.Doors);
            }
            layout.Rooms.Add(layout.Spawn);
            layout.Count = 1;

            layout.Route = random.Next(MinimumRoute, MaximumRoute + 1);
            Room parent = layout.Spawn;
            for (int step = 1; step < layout.Route; step++)
            {
                Room next = null;
                for (int attempt = 0; attempt < 40 && next == null; attempt++)
                    next = Attach(layout, parent, NormalKind(random), null, random);
                if (next == null) return null;
                parent = next;
            }
            for (int attempt = 0; attempt < 60 && layout.Boss == null; attempt++)
                layout.Boss = Attach(layout, parent, RoomKind.Boss, new Piece(v.BossRoom, Turned(random, v)), random);
            if (layout.Boss == null) return null;

            int fortsWanted = random.Next(v.MinForts, v.MaxForts + 1);
            int plainWanted = random.Next(MinimumPlain, MaximumPlain + 1);
            bool treasure = random.Next(TreasureOdds) == 0 && v.Treasure;
            for (int attempt = 0; attempt < 800 && (layout.Plain < plainWanted || layout.Forts < fortsWanted || (treasure && layout.Treasure == null)); attempt++)
            {
                Room from = layout.Rooms[random.Next(layout.Rooms.Count)];
                if (from == layout.Boss || from == layout.Treasure) continue;
                if (treasure && layout.Treasure == null && layout.Count >= MinimumRooms / 2)
                {
                    layout.Treasure = Attach(layout, from, RoomKind.Treasure, new Piece(AbyssPrefabs.Treasure, random.Next(4)), random);
                    continue;
                }
                if (layout.Forts < fortsWanted && (layout.Plain >= plainWanted || random.Next(3) == 0))
                {
                    var fort = v.Forts[Pick(random, v.FortChances)];
                    for (int tries = 0; tries < 12; tries++)
                    {
                        Room at = layout.Rooms[random.Next(layout.Rooms.Count)];
                        if (at == layout.Boss || at == layout.Treasure) continue;
                        if (Attach(layout, at, RoomKind.Fort, new Piece(fort, Turned(random, v)), random) == null) continue;
                        layout.Forts++;
                        break;
                    }
                    continue;
                }
                if (layout.Plain < plainWanted) Attach(layout, from, NormalKind(random), null, random);
            }
            if (layout.Plain < plainWanted || layout.Count < MinimumRooms || layout.Count > MaximumRooms) return null;
            if (treasure && layout.Treasure == null) return null;
            return layout;
        }

        private static int Turned(Random random, Variant v)
        {
            int turns = random.Next(4);
            return v.Turn ? turns : 0;
        }

        private static RoomKind NormalKind(Random random)
        {
            return random.Next(100) < 12 ? RoomKind.Round : RoomKind.Square;
        }

        private static Room Attach(Layout layout, Room parent, RoomKind kind, Piece piece, Random random)
        {
            int x, y, dx, dy;
            AbyssPrefabs.Door used = null;
            Rect from = parent.Area;
            if (parent.Piece != null)
            {
                if (parent.FreeDoors.Count == 0) return null;
                used = parent.FreeDoors[random.Next(parent.FreeDoors.Count)];
                dx = used.DX;
                dy = used.DY;
                x = from.X + used.X + dx;
                y = from.Y + used.Y + dy;
            }
            else
            {
                int side = random.Next(4);
                dx = side == 0 ? -1 : side == 1 ? 1 : 0;
                dy = side == 2 ? -1 : side == 3 ? 1 : 0;
                bool round = parent.Kind == RoomKind.Round;
                int alongX = round ? from.W / 2 - CorridorWidth / 2 : random.Next(0, from.W - CorridorWidth + 1);
                int alongY = round ? from.H / 2 - CorridorWidth / 2 : random.Next(0, from.H - CorridorWidth + 1);
                x = dx < 0 ? from.X - 1 : dx > 0 ? from.X + from.W : from.X + alongX;
                y = dy < 0 ? from.Y - 1 : dy > 0 ? from.Y + from.H : from.Y + alongY;
            }

            int length = CorridorLengths[Pick(random, CorridorLengths)][0];
            int endX = x + dx * (length - 1), endY = y + dy * (length - 1);
            bool vertical = dx == 0;
            var corridor = new Corridor
            {
                Area = vertical ? new Rect(x, Math.Min(y, endY), CorridorWidth, length) : new Rect(Math.Min(x, endX), y, length, CorridorWidth),
                Vertical = vertical
            };

            var room = new Room { Kind = kind, Depth = parent.Depth + 1, Piece = piece };
            AbyssPrefabs.Door door = null;
            if (piece != null)
            {
                var fits = piece.Doors.FindAll(d => d.DX == -dx && d.DY == -dy);
                if (fits.Count == 0) return null;
                door = fits[random.Next(fits.Count)];
                room.Area = new Rect(endX + dx - door.X, endY + dy - door.Y, piece.Width, piece.Height);
            }
            else
            {
                int w, h;
                if (kind == RoomKind.Round) w = h = RoundSizes[Pick(random, RoundSizes)][0];
                else
                {
                    int[] size = SquareSizes[Pick(random, SquareSizes)];
                    bool turned = random.Next(2) == 0;
                    w = turned ? size[1] : size[0];
                    h = turned ? size[0] : size[1];
                }
                int along = kind == RoomKind.Round ? w / 2 - CorridorWidth / 2 : random.Next(0, (vertical ? w : h) - CorridorWidth + 1);
                room.Area = vertical
                    ? new Rect(x - along, dy < 0 ? endY - h : endY + 1, w, h)
                    : new Rect(dx < 0 ? endX - w : endX + 1, y - along, w, h);
            }

            Rect footprint = room.Footprint, walls = corridor.Area.Grown(1);
            if (!footprint.Inside() || !walls.Inside()) return null;
            foreach (Room other in layout.Rooms)
            {
                if (other.Footprint.Touches(footprint, 1)) return null;
                if (other != parent && other.Footprint.Touches(walls, 1)) return null;
            }
            foreach (Corridor other in layout.Corridors)
                if (other.Area.Touches(footprint, 2) || other.Area.Touches(corridor.Area, 3)) return null;

            if (used != null)
            {
                parent.FreeDoors.Remove(used);
                parent.UsedDoors.Add(used);
            }
            else parent.Entries.Add(new[] { x + Math.Abs(dy) * 2, y + Math.Abs(dx) * 2, -dx, -dy });
            if (piece != null)
            {
                room.FreeDoors.AddRange(piece.Doors);
                room.FreeDoors.Remove(door);
                room.UsedDoors.Add(door);
            }
            else room.Entries.Add(new[] { endX + Math.Abs(dy) * 2, endY + Math.Abs(dx) * 2, dx, dy });
            layout.Corridors.Add(corridor);
            layout.CorridorLengths.Add(length);
            layout.Rooms.Add(room);
            layout.Count += Counted(piece);
            if (piece == null) layout.Plain++;
            return room;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
