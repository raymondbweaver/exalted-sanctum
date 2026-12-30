using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace wServer.realm.worlds
{
    public static class CrawlingDepthsMapGenerator
    {
        public const int Size = 192;
        public const float WalkBossX = 27.5f, WalkBossY = 51.5f;
        public static readonly string[] Sacs =
        {
            "Green Son of Arachna Giant Egg Sac", "Red Son of Arachna Giant Egg Sac", "Silver Son of Arachna Giant Egg Sac",
            "Blue Son of Arachna Giant Egg Sac"
        };
        public static readonly float[][] WalkSacSpots =
        {
            new[] { 36.5f, 59.5f }, new[] { 36.5f, 43.5f }, new[] { 18.5f, 43.5f }, new[] { 18.5f, 59.5f }
        };
        public static readonly float[][] WalkSpokeSpots =
        {
            new[] { 19.5f, 37.6f }, new[] { 43.5f, 51.5f }, new[] { 19.5f, 65.4f }, new[] { 35.5f, 37.6f }, new[] { 35.5f, 65.4f },
            new[] { 11.5f, 51.5f }, new[] { 23.5f, 44.6f }, new[] { 35.5f, 51.5f }, new[] { 23.5f, 58.4f }
        };
        public static readonly double[] RoomRadii =
        {
            10.3, 13.4, 11.3, 10.3, 13.3, 7.8, 9.8, 13.6, 9.1, 13.3, 9.2, 9.9, 13.4, 11.7, 10.4, 9.9, 13.4, 8.2, 10.8
        };
        public static readonly double[] ShortGaps = { 3.1, 1.1, -0.9, 1.1, 8.6, 0.6, 8.2, 0.2, 1.5, 0.7, 9.9, -0.4, 7.3, 3.8 };
        public static readonly double[] LongGaps = { 32.9, 34.5, 36.1, 34.5 };
        public const double OneLongGap = 58.2, TwoLongChance = 2 / 3.0, ArrivalLongChance = 2 / 3.0, ArrivalShortGap = 1.8;
        public const int RoomsMin = 4, RoomsMax = 8;
        public static readonly double[] SpawnRadii = { 5.4, 6.3, 6.3 };
        public static readonly double[] MouthGaps = { 3.3, 12.2, 3.5 };
        public const double ArriveOut = 6;
        private const double HallHalf = 4.5, OffAxis = 45, TurnChance = 5 / 7.0, SameWay = 4 / 5.0, MouthCone = 40;
        private const double Rock = 9, HallRock = 4, RoomRough = 1.2, HallRough = 0.6;
        public const int WalkMin = 200, WalkMax = 360, WalkPerTreasure = 40, CaveMin = 2800;
        public const double TreasureChance = 1 / 3.0, SecondTreasureChance = 0.25;
        public const int GlowingCount = 62, GlowingFirstKind = 36, GlowingReach = 7;

        public const string Dirt = "Crawling Spider Dirt", Clean = "Crawling Spider Dirt Clean", WebGround = "Crawling Spider Dirt Web";
        public const string GroundWeb = "Crawling Spider Ground Web", Egg = "Crawling Depths Egg Sac";
        public static readonly string[] Glowing = { "Glowing Egg", "Glowing Egg 2", "Glowing Egg 3" };
        private static readonly string[] BigSpiderPool = Expand(new[]
        {
            "Crawling Hunter Spider", "5", "Crawling Weaver Spider", "7", "Crawling Stalker Spider", "2", "Crawling Goliath Spider", "3",
            "Crawling Creeper Spider", "2"
        });
        public static readonly string[] BigSpiders =
        {
            "Crawling Hunter Spider", "Crawling Weaver Spider", "Crawling Stalker Spider", "Crawling Goliath Spider", "Crawling Creeper Spider",
            "Crawling Creeper Spider"
        };

        private const double CaveTiles = 4552;
        private const double Eggs = 128 / CaveTiles, Stones = 10 / CaveTiles, Webs = 20 / CaveTiles, Skitters = 12 / CaveTiles;
        private const double Fungi = 22 / CaveTiles, Remnants = 20 / CaveTiles, Foliage = 19 / CaveTiles;
        private const int SpawnWebs = 4;
        private static readonly int[] ColourCounts = { 82, 13, 10, 11, 12 };
        private static readonly int[] BlueSizes = { 70, 70, 72, 72, 72, 74, 76, 76, 76, 76, 76, 76, 76, 76, 78, 80, 80 };
        private static readonly int[] ClusterSizes = Expand(new[] { 1, 27, 2, 18, 3, 5, 4, 3, 5, 2, 6, 1, 9, 1, 13, 1 });

        public enum Kind { Spawn, Room, Treasure, Boss }

        public sealed class Thing
        {
            public string Name;
            public double X, Y;
            public int Colour = -1;
            public int Size;
        }

        public sealed class Chamber
        {
            public Kind Kind;
            public int X, Y;
            public double Radius;
            internal double[] Rough;
        }

        public sealed class Summary
        {
            public int Seed, Attempts, Rooms, Treasures, Walk, Cave, EggCount, GlowingCount, SpawnX, SpawnY, ShiftX, ShiftY;
            public int[] BossBox;
            public double Web, WebNearWall, CleanShare;
            public List<Chamber> Chain { get; } = new List<Chamber>();

            public double BossX { get { return WalkBossX + ShiftX; } }
            public double BossY { get { return WalkBossY + ShiftY; } }

            public string Line()
            {
                return "seed=" + Seed + " try=" + Attempts + " rooms=" + Rooms + " treasure=" + Treasures + " walk=" + Walk + " cave=" + Cave
                    + " eggsplaced=" + EggCount + " glowingplaced=" + GlowingCount + " shift=" + ShiftX + "," + ShiftY + " spawn=" + SpawnX + "," + SpawnY;
            }
        }

        private static string[] Expand(string[] nameCount)
        {
            var list = new List<string>();
            for (int i = 0; i < nameCount.Length; i += 2)
                for (int k = 0; k < int.Parse(nameCount[i + 1], System.Globalization.CultureInfo.InvariantCulture); k++) list.Add(nameCount[i]);
            return list.ToArray();
        }

        private static int[] Expand(int[] sizeCount)
        {
            var list = new List<int>();
            for (int i = 0; i < sizeCount.Length; i += 2)
                for (int k = 0; k < sizeCount[i + 1]; k++) list.Add(sizeCount[i]);
            return list.ToArray();
        }

        public static JmMap Generate(int seed, out Summary summary, out List<Thing> things, int? treasures = null)
        {
            var roll = new Random(seed);
            int count = treasures ?? (roll.NextDouble() < TreasureChance ? (roll.NextDouble() < SecondTreasureChance ? 2 : 1) : 0);
            var plan = new Plan
            {
                Rooms = RoomsMin + roll.Next(RoomsMax - RoomsMin + 1), TwoLong = roll.NextDouble() < TwoLongChance,
                ArrivalLong = roll.NextDouble() < ArrivalLongChance
            };
            for (int attempt = 0; attempt < 400; attempt++)
            {
                var random = new Random(unchecked(seed + attempt * 7919));
                var map = TryBuild(random, count, plan, out summary, out things);
                if (map == null) continue;
                summary.Seed = seed;
                summary.Attempts = attempt + 1;
                return map;
            }
            throw new InvalidOperationException("The Crawling Depths found no layout for seed " + seed + ".");
        }

        private sealed class Plan
        {
            public int Rooms;
            public bool TwoLong, ArrivalLong;
        }

        private static JmMap TryBuild(Random random, int treasures, Plan plan, out Summary summary, out List<Thing> things)
        {
            summary = null;
            things = null;
            int bw = CrawlingDepthsPrefabs.BossRoomWidth, bh = CrawlingDepthsPrefabs.BossRoomHeight;
            int ox = 3 + random.Next(Size - 6 - bw), oy = 3 + random.Next(Size - 40 - bh);
            double mouthX = ox + (CrawlingDepthsPrefabs.MouthX0 + CrawlingDepthsPrefabs.MouthX1) / 2.0, mouthY = oy + bh;
            double bossX = ox + WalkBossX - CrawlingDepthsPrefabs.BossRoomCaptureX - 0.5;
            double bossY = oy + WalkBossY - CrawlingDepthsPrefabs.BossRoomCaptureY - 0.5;

            List<Chamber> chain = null;
            for (int tries = 0; chain == null && tries < 300; tries++)
                chain = Chain(random, treasures, plan, mouthX, mouthY, bossX, bossY);
            if (chain == null) return null;

            var floor = new bool[Size, Size];
            foreach (var c in chain) Disc(floor, c);
            for (int i = 1; i < chain.Count; i++) Hall(floor, random, chain[i - 1].X, chain[i - 1].Y, chain[i].X, chain[i].Y);
            var last = chain[chain.Count - 1];
            for (int y = (int)mouthY; y < (int)mouthY + 3; y++)
                for (int x = ox + CrawlingDepthsPrefabs.MouthX0; x <= ox + CrawlingDepthsPrefabs.MouthX1; x++) floor[x, y] = true;
            Hall(floor, random, last.X, last.Y, (int)Math.Round(mouthX), (int)mouthY + 2);

            var ground = new string[Size, Size];
            var objects = new string[Size, Size];
            var room = new bool[Size, Size];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    char c = CrawlingDepthsPrefabs.BossRoom[y][x];
                    if (c == ' ') { floor[ox + x, oy + y] = false; continue; }
                    int k = CrawlingDepthsPrefabs.Letters.IndexOf(c);
                    room[ox + x, oy + y] = true;
                    ground[ox + x, oy + y] = CrawlingDepthsPrefabs.Grounds[k];
                    objects[ox + x, oy + y] = CrawlingDepthsPrefabs.Objects[k];
                    floor[ox + x, oy + y] = !IsWall(CrawlingDepthsPrefabs.Objects[k]);
                }

            var spawn = chain[0];
            var first = chain[1];
            double d = Dist(spawn.X, spawn.Y, first.X, first.Y);
            int ax = (int)Math.Round(spawn.X + (first.X - spawn.X) / d * ArriveOut), ay = (int)Math.Round(spawn.Y + (first.Y - spawn.Y) / d * ArriveOut);
            if (!floor[ax, ay]) return null;

            int walk = Walk(floor, ax, ay, bossX, bossY);
            if (walk < WalkMin || walk > WalkMax + WalkPerTreasure * treasures) return null;

            var s = summary = new Summary
            {
                Rooms = chain.Count - 1 - treasures, Treasures = treasures, Walk = walk, SpawnX = ax, SpawnY = ay,
                ShiftX = ox - CrawlingDepthsPrefabs.BossRoomCaptureX, ShiftY = oy - CrawlingDepthsPrefabs.BossRoomCaptureY,
                BossBox = new[] { ox, oy, ox + bw - 1, oy + bh - 1 }
            };
            s.Chain.AddRange(chain);
            var map = new JmMap(Size, Size);
            things = new List<Thing>();
            Paint(map, floor, ground, objects, room, chain, random, s, things);
            if (s.Cave < CaveMin) return null;
            int i0 = map.Index(ax, ay);
            map.Region[i0] = "Spawn";
            return map;
        }

        private static List<Chamber> Chain(Random random, int treasures, Plan plan, double mouthX, double mouthY, double bossX, double bossY)
        {
            int rooms = plan.Rooms;
            var kinds = new List<Kind>();
            var rads = new List<double>();
            var gaps = new List<double>();
            for (int i = 0; i < rooms; i++)
            {
                kinds.Add(Kind.Room);
                rads.Add(RoomRadii[random.Next(RoomRadii.Length)]);
                if (i > 0) gaps.Add(ShortGaps[random.Next(ShortGaps.Length)]);
            }
            var longs = new List<double>();
            if (plan.TwoLong)
                for (int k = 0; k < 2; k++) longs.Add(LongGaps[random.Next(LongGaps.Length)]);
            else longs.Add(OneLongGap);
            double spawnGap = ArrivalShortGap;
            if (plan.ArrivalLong)
            {
                spawnGap = longs[0];
                longs.RemoveAt(0);
            }
            var joins = Shuffled(random, Enumerable.Range(0, gaps.Count).Select(k => (double)k).ToArray());
            for (int k = 0; k < longs.Count && k < joins.Count; k++) gaps[(int)joins[k]] = longs[k];
            for (int t = 0; t < treasures; t++)
            {
                int at = 1 + random.Next(kinds.Count - 1);
                kinds.Insert(at, Kind.Treasure);
                rads.Insert(at, RoomRadii[random.Next(RoomRadii.Length)]);
                gaps.Insert(at - 1, ShortGaps[random.Next(ShortGaps.Length)]);
            }
            int n = kinds.Count;
            var built = new List<Chamber>();
            double cone = (random.NextDouble() * 2 - 1) * MouthCone * Math.PI / 180;
            double lr = rads[n - 1] + MouthGaps[random.Next(MouthGaps.Length)];
            var lastRoom = Make(random, kinds[n - 1], mouthX + Math.Sin(cone) * lr, mouthY + Math.Cos(cone) * lr, rads[n - 1]);
            if (!Fits(lastRoom, built, bossX, bossY, true)) return null;
            built.Add(lastRoom);
            int axis = random.Next(4);
            int way = random.Next(2) == 0 ? 1 : 3;
            for (int i = n - 2; i >= -1; i--)
            {
                var prev = built[built.Count - 1];
                if (built.Count > 1 && random.NextDouble() < TurnChance)
                    axis = (axis + (random.NextDouble() < SameWay ? way : 4 - way)) % 4;
                else if (built.Count == 1 && axis == 3) axis = random.Next(3);
                double heading = axis * Math.PI / 2 + (random.NextDouble() * 2 - 1) * OffAxis * Math.PI / 180;
                bool isSpawn = i < 0;
                double r = isSpawn ? SpawnRadii[random.Next(SpawnRadii.Length)] : rads[i], gap = isSpawn ? spawnGap : gaps[i];
                double step = prev.Radius + r + gap;
                var c = Make(random, isSpawn ? Kind.Spawn : kinds[i], prev.X + Math.Cos(heading) * step, prev.Y + Math.Sin(heading) * step, r);
                if (!Fits(c, built, bossX, bossY, false)) return null;
                built.Add(c);
            }
            built.Reverse();
            return built;
        }

        private static Chamber Make(Random random, Kind kind, double x, double y, double radius)
        {
            var c = new Chamber { Kind = kind, X = (int)Math.Round(x), Y = (int)Math.Round(y), Radius = radius, Rough = new double[6] };
            for (int k = 0; k < c.Rough.Length; k++) c.Rough[k] = random.NextDouble() * Math.PI * 2;
            return c;
        }

        private static bool Fits(Chamber c, List<Chamber> built, double bossX, double bossY, bool last)
        {
            double reach = c.Radius + RoomRough + 3;
            if (c.X - reach < 0 || c.Y - reach < 0 || c.X + reach >= Size || c.Y + reach >= Size) return false;
            if (!last && Dist(c.X, c.Y, bossX, bossY) - c.Radius - 20 < Rock) return false;
            for (int k = 0; k < built.Count - 1; k++)
                if (Dist(c.X, c.Y, built[k].X, built[k].Y) - c.Radius - built[k].Radius < Rock) return false;
            if (built.Count == 0) return true;
            var prev = built[built.Count - 1];
            for (int k = 0; k < built.Count - 1; k++)
                if (SegmentDist(built[k].X, built[k].Y, prev.X, prev.Y, c.X, c.Y) < built[k].Radius + HallHalf + HallRock) return false;
            if (SegmentDist(bossX, bossY, prev.X, prev.Y, c.X, c.Y) < 20 + HallHalf + HallRock) return false;
            for (int k = 0; k + 1 < built.Count - 1; k++)
            {
                if (SegmentDist(c.X, c.Y, built[k].X, built[k].Y, built[k + 1].X, built[k + 1].Y) < c.Radius + HallHalf + HallRock) return false;
                if (k + 2 < built.Count - 1 && SegmentsDist(prev.X, prev.Y, c.X, c.Y, built[k].X, built[k].Y, built[k + 1].X, built[k + 1].Y) < HallHalf * 2 + HallRock)
                    return false;
            }
            return true;
        }

        private static List<double> Shuffled(Random random, double[] items)
        {
            var list = new List<double>(items);
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                double t = list[i];
                list[i] = list[j];
                list[j] = t;
            }
            return list;
        }

        private static double RadiusAt(Chamber c, double angle)
        {
            if (c.Kind == Kind.Spawn) return c.Radius;
            double wobble = Math.Sin(angle * 2 + c.Rough[0]) * 0.5 + Math.Sin(angle * 3 + c.Rough[1]) * 0.3 + Math.Sin(angle * 5 + c.Rough[2]) * 0.2;
            return c.Radius + (0.5 + 0.5 * wobble) * RoomRough;
        }

        private static void Disc(bool[,] floor, Chamber c)
        {
            int reach = (int)Math.Ceiling(c.Radius + RoomRough);
            for (int y = c.Y - reach; y <= c.Y + reach; y++)
                for (int x = c.X - reach; x <= c.X + reach; x++)
                    if (In(x, y, 2) && Dist(x, y, c.X, c.Y) <= RadiusAt(c, Math.Atan2(y - c.Y, x - c.X))) floor[x, y] = true;
        }

        private static void Hall(bool[,] floor, Random random, int x0, int y0, int x1, int y1)
        {
            double lx = x1 - x0, ly = y1 - y0, length = Math.Sqrt(lx * lx + ly * ly);
            if (length == 0) return;
            double p1 = random.NextDouble() * 6.3, p2 = random.NextDouble() * 6.3;
            int pad = (int)Math.Ceiling(HallHalf + HallRough) + 1;
            for (int y = Math.Min(y0, y1) - pad; y <= Math.Max(y0, y1) + pad; y++)
                for (int x = Math.Min(x0, x1) - pad; x <= Math.Max(x0, x1) + pad; x++)
                {
                    if (!In(x, y, 2)) continue;
                    double px = x - x0, py = y - y0, t = (px * lx + py * ly) / length;
                    if (t < 0 || t > length) continue;
                    double side = (px * ly - py * lx) / length;
                    double half = HallHalf + HallRough * (side > 0 ? Math.Sin(t / 3.1 + p1) : Math.Sin(t / 2.7 + p2));
                    if (Math.Abs(side) <= half) floor[x, y] = true;
                }
        }

        private static void Paint(JmMap map, bool[,] floor, string[,] ground, string[,] objects, bool[,] room, List<Chamber> chain,
            Random random, Summary s, List<Thing> things)
        {
            var spawn = chain[0];
            Func<int, int, bool> inSpawn = (x, y) => Dist(x, y, spawn.X, spawn.Y) <= spawn.Radius + 1.5;
            var rock = RockDistance(floor);
            var cave = new List<int[]>();
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (floor[x, y] && !room[x, y]) cave.Add(new[] { x, y });
            s.Cave = cave.Count;

            PaintFloor(cave, floor, room, rock, ground, objects, chain, inSpawn, random, s);
            PaintWalls(floor, room, ground, objects, random);

            Func<int, int, bool> bare = (x, y) => floor[x, y] && !room[x, y] && objects[x, y] == null && !inSpawn(x, y);
            Scatter(cave, random, Fungi, bare, (x, y) => objects[x, y] = "Crawling Spider Fungi");
            Scatter(cave, random, Remnants, bare, (x, y) => objects[x, y] = "Crawling Spider Remnants");
            Scatter(cave, random, Foliage, bare, (x, y) => objects[x, y] = "Crawling Spider Foliage");

            var taken = new HashSet<int>();
            Func<int, int, bool> free = (x, y) => floor[x, y] && !room[x, y] && !inSpawn(x, y) && rock[x, y] >= 1.5 && !taken.Contains(x << 16 | y)
                && (objects[x, y] == null || objects[x, y] == GroundWeb);
            Action<string, int, int> put = (name, x, y) => { taken.Add(x << 16 | y); things.Add(new Thing { Name = name, X = x + 0.5, Y = y + 0.5 }); };
            Func<int, int, Chamber> chamberOf = (x, y) =>
            {
                foreach (var c in chain) if (Dist(x, y, c.X, c.Y) <= c.Radius + 1) return c;
                return null;
            };

            foreach (var c in chain)
            {
                if (c.Kind != Kind.Treasure) continue;
                double reach = Math.Min(GlowingReach, c.Radius - 1.5);
                int made = 0;
                for (int tries = 0; made < GlowingCount && tries < 4000; tries++)
                {
                    int x = c.X + random.Next(-GlowingReach, GlowingReach + 1), y = c.Y + random.Next(-GlowingReach, GlowingReach + 1);
                    if (!In(x, y, 0) || Dist(x, y, c.X, c.Y) > reach || !free(x, y)) continue;
                    put(Glowing[made < GlowingFirstKind ? 0 : 1], x, y);
                    things[things.Count - 1].Size = 90 + 10 * random.Next(6);
                    made++;
                }
                s.GlowingCount += made;
            }
            Func<int, int, bool> ordinary = (x, y) => !chain.Exists(c => c.Kind == Kind.Treasure && Dist(x, y, c.X, c.Y) <= c.Radius + RoomRough + 1);

            int eggTarget = (int)Math.Round(cave.Count * Eggs);
            var colours = new List<int>();
            for (int k = 0; k < ColourCounts.Length; k++)
                for (int m = 0; m < ColourCounts[k]; m++) colours.Add(k);
            for (int tries = 0; s.EggCount < eggTarget && tries < 4000; tries++)
            {
                var start = cave[random.Next(cave.Count)];
                if (!free(start[0], start[1]) || !ordinary(start[0], start[1])) continue;
                int size = Math.Min(ClusterSizes[random.Next(ClusterSizes.Length)], eggTarget - s.EggCount);
                var cluster = new List<int[]> { start };
                for (int g = 0; g < 40 && cluster.Count < size; g++)
                {
                    var from = cluster[random.Next(cluster.Count)];
                    double a = random.NextDouble() * Math.PI * 2, r = 1.5 + random.NextDouble() * 1.5;
                    int x = (int)Math.Round(from[0] + Math.Cos(a) * r), y = (int)Math.Round(from[1] + Math.Sin(a) * r);
                    if (!In(x, y, 0) || !free(x, y) || !ordinary(x, y) || cluster.Exists(e => e[0] == x && e[1] == y)) continue;
                    cluster.Add(new[] { x, y });
                }
                foreach (var e in cluster)
                {
                    int colour = colours[random.Next(colours.Count)];
                    put(Egg, e[0], e[1]);
                    var thing = things[things.Count - 1];
                    thing.Colour = colour;
                    thing.Size = colour == 0 ? BlueSizes[random.Next(BlueSizes.Length)] : 100;
                    s.EggCount++;
                }
            }

            var rooms = chain.FindAll(c => c.Kind == Kind.Room);
            var pick = new List<Chamber>(rooms);
            for (int i = pick.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                var t = pick[i];
                pick[i] = pick[j];
                pick[j] = t;
            }
            for (int k = 0; k < pick.Count; k++)
            {
                var c = pick[k];
                string kind = BigSpiderPool[random.Next(BigSpiderPool.Length)];
                for (int tries = 0; tries < 200; tries++)
                {
                    int x = c.X + random.Next(-(int)c.Radius, (int)c.Radius + 1), y = c.Y + random.Next(-(int)c.Radius, (int)c.Radius + 1);
                    if (!In(x, y, 0) || Dist(x, y, c.X, c.Y) > c.Radius - 2 || !free(x, y)) continue;
                    put(kind, x, y);
                    break;
                }
            }

            Func<int, int, bool> inRoom = (x, y) => { var c = chamberOf(x, y); return c != null && c.Kind != Kind.Spawn; };
            Scatter(cave, random, Stones, (x, y) => free(x, y) && inRoom(x, y) && rock[x, y] >= 2.5, (x, y) => put("Crawling Spider Stone", x, y));
            Scatter(cave, random, Webs, free, (x, y) => put("Spider Web", x, y));
            Scatter(cave, random, Skitters, free, (x, y) => put("Crawling Skitter Spider", x, y));
            for (int made = 0, tries = 0; made < SpawnWebs && tries < 200; tries++)
            {
                int x = spawn.X + random.Next(-4, 5), y = spawn.Y + random.Next(-4, 5);
                if (!In(x, y, 0) || !floor[x, y] || !inSpawn(x, y) || taken.Contains(x << 16 | y) || (x == s.SpawnX && y == s.SpawnY)) continue;
                put("Spider Web", x, y);
                made++;
            }

            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = map.Index(x, y);
                    map.Ground[i] = ground[x, y];
                    map.Object[i] = objects[x, y];
                }
        }

        private static void PaintFloor(List<int[]> cave, bool[,] floor, bool[,] room, double[,] rock, string[,] ground, string[,] objects, List<Chamber> chain,
            Func<int, int, bool> inSpawn, Random random, Summary s)
        {
            double nx = random.NextDouble() * 1000, ny = random.NextDouble() * 1000;
            foreach (var t in cave)
            {
                int x = t[0], y = t[1];
                double band = 1.2 + 1.6 * Noise(x / 6.0 + nx, y / 6.0 + ny);
                ground[x, y] = rock[x, y] <= band ? WebGround : Dirt;
            }
            foreach (var c in chain)
            {
                if (c.Kind == Kind.Spawn) continue;
                int streaks = 1 + random.Next(3);
                for (int k = 0; k < streaks; k++)
                {
                    double a = random.NextDouble() * Math.PI, off = (random.NextDouble() * 2 - 1) * c.Radius * 0.6;
                    double ux = Math.Cos(a), uy = Math.Sin(a);
                    int reach = (int)Math.Ceiling(c.Radius + RoomRough);
                    for (int y = c.Y - reach; y <= c.Y + reach; y++)
                        for (int x = c.X - reach; x <= c.X + reach; x++)
                        {
                            if (!In(x, y, 0) || !floor[x, y] || room[x, y] || Dist(x, y, c.X, c.Y) > c.Radius) continue;
                            double across = (x - c.X) * -uy + (y - c.Y) * ux - off;
                            if (Math.Abs(across) <= 1.5) ground[x, y] = WebGround;
                        }
                }
            }
            var points = new List<double[]>();
            foreach (var c in chain)
                points.Add(c.Kind == Kind.Spawn ? new double[] { c.X, c.Y }
                    : new[] { c.X + (random.NextDouble() * 2 - 1) * c.Radius * 0.4, c.Y + (random.NextDouble() * 2 - 1) * c.Radius * 0.4 });
            points.Add(new[] { s.BossBox[0] + (CrawlingDepthsPrefabs.MouthX0 + CrawlingDepthsPrefabs.MouthX1) / 2.0, s.BossBox[3] + 1.0 });
            foreach (var t in cave)
                for (int k = 1; k < points.Count; k++)
                    if (SegmentDist(t[0], t[1], points[k - 1][0], points[k - 1][1], points[k][0], points[k][1]) <= 0.7) { ground[t[0], t[1]] = Clean; break; }
            foreach (var t in cave)
                if (inSpawn(t[0], t[1])) ground[t[0], t[1]] = Clean;

            int web = 0, near = 0, clean = 0;
            foreach (var t in cave)
            {
                int x = t[0], y = t[1];
                if (ground[x, y] == WebGround) { objects[x, y] = GroundWeb; web++; if (rock[x, y] <= 3) near++; }
                else if (ground[x, y] == Clean) clean++;
            }
            s.Web = web / (double)cave.Count;
            s.WebNearWall = web == 0 ? 0 : near / (double)web;
            s.CleanShare = clean / (double)cave.Count;
        }

        private static void PaintWalls(bool[,] floor, bool[,] room, string[,] ground, string[,] objects, Random random)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    if (!floor[x, y] && !room[x, y] && NearFloor(floor, x, y))
                    {
                        int w = random.Next(1112);
                        objects[x, y] = w < 654 ? "Crawling Spider Wall" : w < 967 ? "Crawling Spider Wall Decor" : "Crawling Spider Wall Eyes";
                        ground[x, y] = null;
                    }
        }

        private static void Scatter(List<int[]> cave, Random random, double density, Func<int, int, bool> ok, Action<int, int> place)
        {
            int count = (int)Math.Round(cave.Count * density);
            for (int tries = 0; count > 0 && tries < count * 40; tries++)
            {
                var t = cave[random.Next(cave.Count)];
                if (!ok(t[0], t[1])) continue;
                place(t[0], t[1]);
                count--;
            }
        }

        private static double[,] RockDistance(bool[,] floor)
        {
            var d = new double[Size, Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (!floor[x, y]) continue;
                    double best = 6;
                    for (int dy = -6; dy <= 6; dy++)
                        for (int dx = -6; dx <= 6; dx++)
                        {
                            int px = x + dx, py = y + dy;
                            if ((!In(px, py, 0) || !floor[px, py]) && Math.Sqrt(dx * dx + dy * dy) < best) best = Math.Sqrt(dx * dx + dy * dy);
                        }
                    d[x, y] = best;
                }
            return d;
        }

        private static int Walk(bool[,] floor, int sx, int sy, double bx, double by)
        {
            var seen = new int[Size, Size];
            var queue = new Queue<int[]>();
            queue.Enqueue(new[] { sx, sy });
            seen[sx, sy] = 1;
            while (queue.Count > 0)
            {
                int[] p = queue.Dequeue();
                if (Dist(p[0], p[1], bx, by) < 18) return seen[p[0], p[1]] - 1;
                foreach (int[] n in new[] { new[] { p[0] + 1, p[1] }, new[] { p[0] - 1, p[1] }, new[] { p[0], p[1] + 1 }, new[] { p[0], p[1] - 1 } })
                    if (In(n[0], n[1], 0) && floor[n[0], n[1]] && seen[n[0], n[1]] == 0)
                    {
                        seen[n[0], n[1]] = seen[p[0], p[1]] + 1;
                        queue.Enqueue(n);
                    }
            }
            return -1;
        }

        private static bool IsWall(string obj) { return obj != null && obj.StartsWith("Crawling Spider Wall", StringComparison.Ordinal); }

        private static bool NearFloor(bool[,] floor, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (In(x + dx, y + dy, 0) && floor[x + dx, y + dy]) return true;
            return false;
        }

        private static double Noise(double x, double y)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            double fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx);
            fy = fy * fy * (3 - 2 * fy);
            double a = Hash(x0, y0), b = Hash(x0 + 1, y0), c = Hash(x0, y0 + 1), d = Hash(x0 + 1, y0 + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        private static double Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535.0;
            }
        }

        private static double SegmentDist(double px, double py, double x0, double y0, double x1, double y1)
        {
            double lx = x1 - x0, ly = y1 - y0, l2 = lx * lx + ly * ly;
            double t = l2 == 0 ? 0 : Math.Max(0, Math.Min(1, ((px - x0) * lx + (py - y0) * ly) / l2));
            return Dist(px, py, x0 + t * lx, y0 + t * ly);
        }

        private static double SegmentsDist(double ax, double ay, double bx, double by, double cx, double cy, double dx, double dy)
        {
            double d1 = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax), d2 = (bx - ax) * (dy - ay) - (by - ay) * (dx - ax);
            double d3 = (dx - cx) * (ay - cy) - (dy - cy) * (ax - cx), d4 = (dx - cx) * (by - cy) - (dy - cy) * (bx - cx);
            if (d1 * d2 < 0 && d3 * d4 < 0) return 0;
            return Math.Min(Math.Min(SegmentDist(ax, ay, cx, cy, dx, dy), SegmentDist(bx, by, cx, cy, dx, dy)),
                Math.Min(SegmentDist(cx, cy, ax, ay, bx, by), SegmentDist(dx, dy, ax, ay, bx, by)));
        }

        private static bool In(int x, int y, int margin) { return x >= margin && y >= margin && x < Size - margin && y < Size - margin; }
        private static double Dist(double x0, double y0, double x1, double y1) { return Math.Sqrt((x0 - x1) * (x0 - x1) + (y0 - y1) * (y0 - y1)); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
