using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static partial class AbyssMapGenerator
    {
        private static readonly string[] CrowdNames =
        {
            "Brute of the Abyss", "Brute Warrior of the Abyss", "Imp of the Abyss", "Blacksmith of the Abyss", "Demon of the Abyss",
            "Demon Mage of the Abyss", "Demon Warrior of the Abyss", WhiteDemon
        };
        private static readonly int[][] Crowd = { new[] { 135 }, new[] { 132 }, new[] { 59 }, new[] { 51 }, new[] { 51 }, new[] { 46 }, new[] { 44 }, new[] { 10 } };
        private static readonly int[][] RoomCrowd = { new[] { 3, 4 }, new[] { 4, 8 }, new[] { 5, 19 }, new[] { 6, 20 }, new[] { 7, 25 }, new[] { 8, 12 }, new[] { 9, 11 } };
        private static readonly int[][] CorridorCrowd = { new[] { 0, 47 }, new[] { 1, 19 }, new[] { 2, 7 }, new[] { 3, 4 } };

        private static string[] FortCrew(AbyssPrefabs.Prefab prefab)
        {
            if (prefab == AbyssPrefabs.FortQuad) return new[] { "Brute of the Abyss", "Brute Warrior of the Abyss", "Demon of the Abyss", "Imp of the Abyss", WhiteDemon };
            if (prefab == AbyssPrefabs.FortHall)
                return new[] { "Blacksmith of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss",
                    "Demon of the Abyss", "Imp of the Abyss", "Imp of the Abyss", WhiteDemon };
            if (prefab == AbyssPrefabs.FortPlus)
                return new[] { "Blacksmith of the Abyss", "Blacksmith of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss",
                    "Brute Warrior of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss", "Brute Warrior of the Abyss",
                    "Demon Warrior of the Abyss", "Demon Warrior of the Abyss", WhiteDemon };
            return new[] { "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Brute of the Abyss", "Demon of the Abyss",
                "Demon Mage of the Abyss", "Demon Mage of the Abyss", "Demon Warrior of the Abyss", "Demon Warrior of the Abyss", "Imp of the Abyss", WhiteDemon };
        }

        private static int AddEnemies(JmMap map, Layout layout, Random random, Summary summary, Variant v)
        {
            int placed = 0;
            foreach (Room room in layout.Rooms)
            {
                if (room.Kind == RoomKind.Spawn || room.Kind == RoomKind.Boss || room.Kind == RoomKind.Treasure) continue;
                if (room.Piece != null && v.Placed != null)
                {
                    int cut = PlaceCut(map, room, v);
                    placed += cut;
                    summary.FortCrews.Add(room.Piece.Prefab.Name + ": " + cut);
                    continue;
                }
                if (room.Piece != null)
                {
                    string[] crew = FortCrew(room.Piece.Prefab);
                    int fortPlaced = 0;
                    var areas = new List<Rect>();
                    Rect a = room.Area;
                    if (room.Piece.Prefab == AbyssPrefabs.FortQuad)
                        for (int q = 0; q < 4; q++)
                            areas.Add(new Rect(a.X + (q % 2) * (a.W / 2), a.Y + (q / 2) * (a.H / 2), a.W / 2, a.H / 2));
                    else areas.Add(a);
                    bool[] hall = FortFloor(map, a);
                    foreach (Rect area in areas)
                        foreach (string id in crew)
                            if (Place(map, area, id, random, hall)) fortPlaced++;
                    placed += fortPlaced;
                    summary.FortCrews.Add(room.Piece.Prefab.Name + ": " + fortPlaced);
                    continue;
                }
                int count = RoomCrowd[Pick(random, RoomCrowd)][0], roomPlaced = 0;
                for (int i = 0; i < count; i++)
                    if (Place(map, room.Area, (v.CrowdNames ?? CrowdNames)[Pick(random, v.Crowd ?? Crowd)], random)) roomPlaced++;
                placed += roomPlaced;
                summary.RoomCrowds.Add(roomPlaced);
            }

            Room boss = layout.Boss;
            summary.BossX = boss.Area.X + boss.Piece.SpotX;
            summary.BossY = boss.Area.Y + boss.Piece.SpotY;
            PaintEntity(map, summary.BossX, summary.BossY, v.BossName, null);
            if (v.Placed != null) placed += PlaceCut(map, boss, v);
            else for (int i = 0; i < 6; i++)
            {
                double angle = Math.PI / 3 * i + Math.PI / 6;
                if (PlaceNear(map, summary.BossX + (int)Math.Round(Math.Cos(angle) * 13), summary.BossY + (int)Math.Round(Math.Sin(angle) * 13), WhiteDemon)) placed++;
            }

            if (layout.Treasure != null)
            {
                Room t = layout.Treasure;
                summary.IdolX = t.Area.X + t.Piece.SpotX;
                summary.IdolY = t.Area.Y + t.Piece.SpotY;
                PaintEntity(map, summary.IdolX, summary.IdolY, Idol, null);
                foreach (string minion in new[] { "Brute of the Abyss", "Brute Warrior of the Abyss", "Imp of the Abyss", "Demon Warrior of the Abyss" })
                    if (Place(map, t.Area, minion, random)) placed++;
            }

            foreach (Corridor corridor in layout.Corridors)
            {
                int count = CorridorCrowd[Pick(random, CorridorCrowd)][0], corridorPlaced = 0;
                for (int i = 0; i < count; i++)
                    if (Place(map, corridor.Area, (v.CrowdNames ?? CrowdNames)[Pick(random, v.Crowd ?? Crowd)], random)) corridorPlaced++;
                placed += corridorPlaced;
                summary.CorridorCrowds.Add(corridorPlaced);
            }
            return placed;
        }

        private static bool Safe(JmMap map, int index)
        {
            string tile = map.Ground[index];
            return tile != null && tile != Composite && map.Object[index] == null && map.Region[index] == null;
        }

        private static bool[] FortFloor(JmMap map, Rect a)
        {
            var hall = new bool[map.Ground.Length];
            Func<int, int, bool> floor = (x, y) => map.Ground[map.Index(x, y)] != null && map.Ground[map.Index(x, y)] != Composite
                && map.Object[map.Index(x, y)] != Wall;
            for (int y = a.Y; y + 7 <= a.Y + a.H; y++)
                for (int x = a.X; x + 7 <= a.X + a.W; x++)
                {
                    bool fits = true;
                    for (int dy = 0; dy < 7 && fits; dy++)
                        for (int dx = 0; dx < 7 && fits; dx++)
                            fits = floor(x + dx, y + dy);
                    if (!fits) continue;
                    for (int dy = 0; dy < 7; dy++)
                        for (int dx = 0; dx < 7; dx++)
                            hall[map.Index(x + dx, y + dy)] = true;
                }
            return hall;
        }

        private static bool Place(JmMap map, Rect area, string id, Random random, bool[] within = null)
        {
            var free = new List<int>();
            var lava = new List<int>();
            int paved = 0;
            for (int y = area.Y; y < area.Y + area.H; y++)
                for (int x = area.X; x < area.X + area.W; x++)
                {
                    int index = map.Index(x, y);
                    if (within != null && !within[index]) continue;
                    if (Safe(map, index))
                    {
                        free.Add(index);
                        if (map.Ground[index] == Lava) lava.Add(index);
                    }
                    else if (map.Ground[index] == LavaPath) paved++;
                }
            if (free.Count == 0) return false;
            int pick = random.Next(free.Count + (lava.Count > 0 ? paved : 0));
            map.Object[pick < free.Count ? free[pick] : lava[random.Next(lava.Count)]] = id;
            return true;
        }

        private static int PlaceCut(JmMap map, Room room, Variant v)
        {
            int count = 0;
            foreach (var thing in v.Placed(room.Piece.Prefab))
            {
                if (PlaceNear(map, room.Area.X + thing.Value[0], room.Area.Y + thing.Value[1], thing.Key)) count++;
            }
            return count;
        }

        private static bool PlaceNear(JmMap map, int x, int y, string id)
        {
            for (int r = 0; r < 6; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        int index = map.Index(x + dx, y + dy);
                        if (!Safe(map, index)) continue;
                        map.Object[index] = id;
                        return true;
                    }
            return false;
        }

        private static void PaintEntity(JmMap map, int x, int y, string objectId, string region)
        {
            int index = map.Index(x, y);
            map.Object[index] = objectId;
            map.Region[index] = region;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
