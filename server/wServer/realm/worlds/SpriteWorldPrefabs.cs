namespace wServer.realm.worlds
{
    public static class SpriteWorldPrefabs
    {
        public sealed class Thing
        {
            public string Name;
            public double X, Y;
            public Thing(string name, double x, double y) { Name = name; X = x; Y = y; }
        }

        public sealed class Sighting
        {
            public int Run, CaptureX, CaptureY;
            public string[] Doors;
            public Thing[] Things;
        }

        public sealed class Prefab
        {
            public string Name;
            public bool Spawn;
            public string[] Palette;
            public string[] Rows;
            public Sighting[] Sightings;
            public int Width { get { return Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Ground(int x, int y) { return Palette[Alphabet.IndexOf(Rows[y][x])]; }
        }

        public const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public const int WalkwaysSeen = 59;
        public static readonly int[] WalkwayTrees = { 27, 14, 22, 11 };

        public static readonly Prefab[] Rooms =
        {
            new Prefab
            {
                Name = "Spawn",
                Spawn = true,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Square Lime", "Sprite Square Black", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square Right", "Sprite Square Red TL", "Sprite Square Red TR", "Sprite Square Blue BL", "Sprite Square Blue BR", "Sprite Square Red BL", "Sprite Square Red BR", "Sprite Square Up", "Sprite Square Down", "Sprite Square Purple TL", "Sprite Square Purple TR", "Sprite Square Left", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Purple BL", "Sprite Square Purple BR", "Sprite Square Green BL", "Sprite Square Green BR", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAAAAAAAAAB",
                    "CDEFGHIJKDEFGHIJKC",
                    "CKLLLLLLLLLLLLLLDC",
                    "CJLMNOOOOOOOOPQLEC",
                    "CILRSOOOOOOOOTULFC",
                    "CHLVVLLLLLLLLWWLGC",
                    "CGLVVLLLLLLLLWWLHC",
                    "CFLVVLLLLLLLLWWLIC",
                    "CELVVLLLLLLLLWWLJC",
                    "CDLVVLLLLLLLLWWLKC",
                    "CKLVVLLLLLLLLWWLDC",
                    "CJLVVLLLLLLLLWWLEC",
                    "CILVVLLLLLLLLWWLFC",
                    "CHLXYZZZZZZZZabLGC",
                    "CGLcdZZZZZZZZefLHC",
                    "CFLLLLLLLLLLLLLLIC",
                    "CEDKJIHGEFDKJIHIJC",
                    "gAAAAAAAAAAAAAAAAh",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 76, CaptureY = 23,
                        Doors = new[] { "S9", "W8" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 2), new Thing("Sprite Tree", 15, 2), new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 11, 6), new Thing("Sprite Tree", 6, 11), new Thing("Sprite Tree", 11, 11), new Thing("Sprite Tree", 2, 15), new Thing("Sprite Tree", 15, 15), new Thing("Portal of Cowardice", 9.0, 9.0), new Thing("Portal of Cowardice", 9.0, 9.0) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 20, CaptureY = 79,
                        Doors = new[] { "E9" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 2), new Thing("Sprite Tree", 15, 2), new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 11, 6), new Thing("Sprite Tree", 6, 11), new Thing("Sprite Tree", 11, 11), new Thing("Sprite Tree", 2, 15), new Thing("Sprite Tree", 15, 15), new Thing("Portal of Cowardice", 9.0, 9.0) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 72, CaptureY = 30,
                        Doors = new[] { "E15" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 2), new Thing("Sprite Tree", 15, 2), new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 11, 6), new Thing("Sprite Tree", 6, 11), new Thing("Sprite Tree", 11, 11), new Thing("Sprite Tree", 2, 15), new Thing("Sprite Tree", 15, 15), new Thing("Portal of Cowardice", 9.0, 9.0) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room01",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square White", "Sprite Square Purple", "Sprite Square Left", "Sprite Square Up", "Sprite Square Orange TL", "Sprite Square Orange TR", "Sprite Square Orange BL", "Sprite Square Orange BR", "Sprite Square Blue", "Sprite Square Cyan TL", "Sprite Square Cyan TR", "Sprite Square Cyan BL", "Sprite Square Cyan BR", "Sprite Square Green", "Sprite Square Right", "Sprite Square Down", "Sprite Square Lime TL", "Sprite Square Lime TR", "Sprite Square Lime BL", "Sprite Square Lime BR", "Sprite Square Red", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAB",
                    "CDDDDDDDDC",
                    "CDEFFFFEDC",
                    "CDGDDDDGDC",
                    "CDGDHIDGDC",
                    "CDGDJKDGDC",
                    "CDGDDDDGDC",
                    "CDLFFFFLDC",
                    "CDDDDDDDDC",
                    "CDDDMNDDDC",
                    "CDDDOPDDDC",
                    "CDDDDDDDDC",
                    "CDQRRRRQDC",
                    "CDSDDDDSDC",
                    "CDSDTUDSDC",
                    "CDSDVWDSDC",
                    "CDSDDDDSDC",
                    "CDXRRRRXDC",
                    "CDDDDDDDDC",
                    "YAAAAAAAAZ",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 45, CaptureY = 62,
                        Doors = new[] { "N6", "S5" },
                        Things = new Thing[] { new Thing("Sprite Tree", 5, 1), new Thing("Sprite Tree", 8, 1), new Thing("Sprite Tree", 8, 2), new Thing("Sprite Tree", 3, 8), new Thing("Sprite Tree", 6, 10), new Thing("Sprite Tree", 8, 11), new Thing("Sprite Tree", 8, 13), new Thing("Sprite Tree", 8, 15), new Thing("Sprite Tree", 2, 18), new Thing("Sprite Tree", 5, 18), new Thing("Native Magic Sprite", 9.7, 1.6), new Thing("Native Greater Magic Sprite", 8.5, 9.5), new Thing("Native Ice Sprite", 9.7, 17.2) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 77, CaptureY = 57,
                        Doors = new[] { "N7", "S5", "W6", "W18" },
                        Things = new Thing[] { new Thing("Sprite Tree", 8, 1), new Thing("Sprite Tree", 5, 3), new Thing("Native Nature Sprite", 1.4, 15.8), new Thing("Native Ice Sprite", 7.6, 14.4), new Thing("Native Greater Magic Sprite", 4.2, 6.6) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 54, CaptureY = 67,
                        Doors = new[] { "E6", "W4" },
                        Things = new Thing[] { new Thing("Sprite Tree", 1, 4), new Thing("Sprite Tree", 6, 4), new Thing("Sprite Tree", 1, 5), new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 1, 7), new Thing("Sprite Tree", 5, 8), new Thing("Sprite Tree", 1, 9), new Thing("Sprite Tree", 8, 9), new Thing("Sprite Tree", 3, 11), new Thing("Sprite Tree", 1, 13), new Thing("Sprite Tree", 4, 13), new Thing("Sprite Tree", 5, 13), new Thing("Sprite Tree", 3, 16), new Thing("Sprite Tree", 6, 16), new Thing("Native Greater Fire Sprite", 8.0, 10.8), new Thing("Native Nature Sprite", 3.3, 17.1), new Thing("Native Greater Darkness Sprite", 0.8, 18.5), new Thing("Native Magic Sprite", 4.5, 14.6) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 92, CaptureY = 45,
                        Doors = new[] { "E0", "N7", "S4", "W0" },
                        Things = new Thing[] { new Thing("Sprite Tree", 5, 3), new Thing("Sprite Tree", 8, 10), new Thing("Sprite Portal Generator", 1.5, 4.5), new Thing("Native Fire Sprite", 6.9, 1.7), new Thing("Native Darkness Sprite", 7.3, 13.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room02",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Square Lime", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAAAAB",
                    "CDEFGHIJKDEFC",
                    "CKDEFGHIJKDEC",
                    "CJKDEFGHIJKDC",
                    "CIJKDEFGHIJKC",
                    "LAAAAAAAAAAAM",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 75, CaptureY = 89,
                        Doors = new[] { "E2", "W1" },
                        Things = new Thing[] { new Thing("Native Ice Sprite", 5.2, 2.6) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 52, CaptureY = 97,
                        Doors = new[] { "N10" },
                        Things = new Thing[] {  }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 74, CaptureY = 25,
                        Doors = new[] { "S1" },
                        Things = new Thing[] { new Thing("Native Fire Sprite", 9.7, 4.1), new Thing("Native Fire Sprite", 8.1, 3.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room03",
                Spawn = false,
                Palette = new[] { "Sprite Square Blue", "Sprite Square White TL", "Sprite Square White TR", "Sprite Square Purple", "Sprite Square White BL", "Sprite Square White BR" },
                Rows = new[]
                {
                    ".ABABC",
                    ".DEDEC",
                    ".ABABC",
                    ".DEDEC",
                    ".ABABC",
                    ".DEDEC",
                    ".ABABC",
                    ".DEDEC",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 88, CaptureY = 57,
                        Doors = new[] { "S3" },
                        Things = new Thing[] { new Thing("Native Nature Sprite", 4.6, 2.1), new Thing("Native Nature Sprite", 3.2, 3.0) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 91, CaptureY = 78,
                        Doors = new[] { "N2", "S2" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 1.5, 2.5) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 98, CaptureY = 35,
                        Doors = new[] { "S1" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 5.5, 4.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room04",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Lime", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAB",
                    "CDEFGHIJKC",
                    "CKDEFGHIJC",
                    "CJKDEFGHIC",
                    "CIJKDEFGHC",
                    "CHIJKDEFGC",
                    "CGHIJKDEFC",
                    "CFGHIJKDEC",
                    "LAAAAAAAAM",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 84, CaptureY = 43,
                        Doors = new[] { "N1" },
                        Things = new Thing[] { new Thing("Native Sprite God", 7.9, 0.9) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 98, CaptureY = 52,
                        Doors = new[] { "S4" },
                        Things = new Thing[] { new Thing("Native Greater Ice Sprite", 6.1, 4.5) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 37, CaptureY = 44,
                        Doors = new[] { "S7" },
                        Things = new Thing[] {  }
                    },
                }
            },
            new Prefab
            {
                Name = "Room05",
                Spawn = false,
                Palette = new[] { "Sprite Square White", "Sprite Square Up", "Sprite Square Down" },
                Rows = new[]
                {
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                    ".AA.AA.A..B.BB.BB.",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 30, CaptureY = 22,
                        Doors = new[] { "S3", "S12" },
                        Things = new Thing[] { new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 11, 6), new Thing("Sprite Tree", 6, 8), new Thing("Sprite Tree", 14, 9), new Thing("Native Magic Sprite", 12.5, 3.1), new Thing("Native Fire Sprite", 8.3, 1.1), new Thing("Native Ice Sprite", 3.5, 4.6) }
                    },
                    new Sighting
                    {
                        Run = 1, CaptureX = 38, CaptureY = 49,
                        Doors = new[] { "E2", "N7", "S1", "S13" },
                        Things = new Thing[] { new Thing("Sprite Tree", 6, 1), new Thing("Sprite Tree", 9, 6), new Thing("Sprite Tree", 0, 9), new Thing("Sprite Tree", 17, 9), new Thing("Sprite Tree", 14, 10), new Thing("Native Greater Nature Sprite", 12.0, 0.1), new Thing("Native Magic Sprite", 13.6, 4.8), new Thing("Native Fire Sprite", 16.1, 6.9), new Thing("Native Greater Magic Sprite", 3.3, 0.8) }
                    },
                    new Sighting
                    {
                        Run = 1, CaptureX = 45, CaptureY = 84,
                        Doors = new[] { "E1", "N5", "S5" },
                        Things = new Thing[] { new Thing("Sprite Tree", 3, 4), new Thing("Sprite Tree", 17, 4), new Thing("Sprite Tree", 0, 9), new Thing("Sprite Portal Generator", 17.5, 0.5), new Thing("Native Greater Magic Sprite", 7.0, 9.0), new Thing("Sprite Portal Generator", 5.5, 10.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room06",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square White", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Blue BL", "Sprite Square Blue BR", "Sprite Square Green BL", "Sprite Square Green BR", "Sprite Square Up", "Sprite Square Down", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAAAAB",
                    "CDEFDEFGHFGHC",
                    "CIJFIJFKLFKLC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CMMFMMFNNFNNC",
                    "CDEFDEFGHFGHC",
                    "CIJFIJFKLFKLC",
                    "OAAAAAAAAAAAP",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 31, CaptureY = 74,
                        Doors = new[] { "N8" },
                        Things = new Thing[] { new Thing("Sprite Tree", 9, 3), new Thing("Sprite Tree", 3, 5), new Thing("Sprite Tree", 6, 8), new Thing("Sprite Tree", 3, 12), new Thing("Sprite Tree", 3, 14), new Thing("Native Greater Nature Sprite", 3.8, 1.1), new Thing("Native Magic Sprite", 4.0, 4.1), new Thing("Native Ice Sprite", 2.4, 6.2), new Thing("Native Magic Sprite", 9.6, 13.0), new Thing("Native Greater Magic Sprite", 10.5, 14.8) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 82, CaptureY = 79,
                        Doors = new[] { "E9", "N0", "N9", "W7" },
                        Things = new Thing[] { new Thing("Sprite Tree", 3, 2), new Thing("Sprite Tree", 3, 11), new Thing("Sprite Tree", 6, 11), new Thing("Native Fire Sprite", 2.5, 6.9), new Thing("Native Fire Sprite", 8.9, 5.1), new Thing("Native Magic Sprite", 8.1, 5.5), new Thing("Sprite Portal Generator", 5.5, 6.5), new Thing("Native Fire Sprite", 5.7, 3.9) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 96, CaptureY = 63,
                        Doors = new[] { "N6", "S1" },
                        Things = new Thing[] { new Thing("Sprite Tree", 3, 1), new Thing("Sprite Tree", 6, 2), new Thing("Native Fire Sprite", 0.7, 7.3), new Thing("Native Nature Sprite", 8.3, 9.2), new Thing("Sprite Portal Generator", 8.5, 0.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room07",
                Spawn = false,
                Palette = new[] { "Sprite Square Red", "Sprite Square White TL", "Sprite Square White TR", "Sprite Square White BL", "Sprite Square White BR", "Sprite Square Green" },
                Rows = new[]
                {
                    "........",
                    "ABABABAB",
                    "CDCDCDCD",
                    "ABABABAB",
                    "CDCDCDCD",
                    "EEEEEEEE",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 67, CaptureY = 72,
                        Doors = new[] { "E3", "W3" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 2.5, 2.5) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 66, CaptureY = 72,
                        Doors = new[] { "E2", "W1" },
                        Things = new Thing[] { new Thing("Native Ice Sprite", 3.1, 1.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room08",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Square Lime", "Sprite Square Green", "Sprite Square Cyan", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAAAB",
                    "CDEFGHIJKDEC",
                    "CKDEFGHIJKDC",
                    "CJKDEFGHIJKC",
                    "CIJKDEFGHIJC",
                    "CHIJKDEFGHIC",
                    "CGHIJKDEFGHC",
                    "CFGHIJKDEFGC",
                    "LAAAAAAAAAAM",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 48, CaptureY = 31,
                        Doors = new[] { "S10", "W4" },
                        Things = new Thing[] { new Thing("Native Darkness Sprite", 10.4, 6.8), new Thing("Native Nature Sprite", 7.6, 8.0) }
                    },
                    new Sighting
                    {
                        Run = 3, CaptureX = 91, CaptureY = 88,
                        Doors = new[] { "E1", "N2" },
                        Things = new Thing[] { new Thing("Native Greater Fire Sprite", 5.9, 5.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room09",
                Spawn = false,
                Palette = new[] { "Sprite Square Right", "Sprite Square Down", "Sprite Square Up", "Sprite Square White TL", "Sprite Square White TR", "Sprite Square White BL", "Sprite Square White BR", "Sprite Square Left" },
                Rows = new[]
                {
                    ".............A",
                    "B...........AA",
                    "BB.........AAA",
                    "BBB.......AAAA",
                    "BBBB.....AAAAA",
                    "BBBBB...AAAAAA",
                    "BBBBBBCDAAAAAA",
                    "BBBBBBEFAAAAAA",
                    "BBBBBBGGGAAAAA",
                    "BBBBBGGGGGAAAA",
                    "BBBBGGGGGGGAAA",
                    "BBBGGGGGGGGGAA",
                    "BBGGGGGGGGGGGA",
                    "BGGGGGGGGGGGGG",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 32, CaptureY = 27,
                        Doors = new[] { "E8" },
                        Things = new Thing[] { new Thing("Native Darkness Sprite", 12.9, 7.5), new Thing("Native Ice Sprite", 11.3, 3.1), new Thing("Native Greater Nature Sprite", 5.1, 5.6), new Thing("Native Ice Sprite", 4.4, 13.5), new Thing("Native Magic Sprite", 3.4, 6.0) }
                    },
                    new Sighting
                    {
                        Run = 2, CaptureX = 41, CaptureY = 68,
                        Doors = new[] { "E11", "S5" },
                        Things = new Thing[] { new Thing("Native Greater Darkness Sprite", 4.2, 13.2), new Thing("Sprite Portal Generator", 7.5, 9.5), new Thing("Native Greater Magic Sprite", 2.9, 3.9) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room10",
                Spawn = false,
                Palette = new[] { "Sprite Square Right", "Sprite Square Red TL", "Sprite Square Red TR", "Sprite Square Red BL", "Sprite Square Red BR", "Sprite Square Left", "Sprite Square Purple TL", "Sprite Square Purple TR", "Sprite Square Purple BL", "Sprite Square Purple BR" },
                Rows = new[]
                {
                    "......AB......",
                    "......CD......",
                    "EEEEEEFGEEEEEE",
                    "EEEEEEHIEEEEEE",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 56, CaptureY = 89,
                        Doors = new[] { "E2", "W0" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 6.5, 2.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room11",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Down", "Sprite Square Up" },
                Rows = new[]
                {
                    "......AB",
                    "......AB",
                    "......AB",
                    "......AB",
                    "......AB",
                    "......AB",
                    "......AB",
                    "......AB",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 105, CaptureY = 58,
                        Doors = new[] { "S4" },
                        Things = new Thing[] { new Thing("Native Greater Darkness Sprite", 4.5, 6.4), new Thing("Sprite Portal Generator", 6.5, 5.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room12",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Up", "Sprite Square Left" },
                Rows = new[]
                {
                    ".A.......",
                    ".A.......",
                    ".A.......",
                    ".A.......",
                    "BBBBBBBBB",
                    ".A.......",
                    ".A.......",
                    ".A.......",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 40, CaptureY = 84,
                        Doors = new[] { "N6", "W4" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 2.5, 3.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room13",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Left" },
                Rows = new[]
                {
                    "............",
                    "............",
                    "AAAAAAAAAAAA",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 62, CaptureY = 20,
                        Doors = new[] { "S8" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 1), new Thing("Sprite Tree", 8, 3), new Thing("Sprite Tree", 3, 4), new Thing("Sprite Tree", 6, 4), new Thing("Sprite Tree", 2, 5), new Thing("Sprite Tree", 8, 7), new Thing("Sprite Portal Generator", 11.5, 7.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room14",
                Spawn = false,
                Palette = new[] { "Sprite Square Left" },
                Rows = new[]
                {
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 16, CaptureY = 70,
                        Doors = new[] { "E4" },
                        Things = new Thing[] { new Thing("Native Nature Sprite", 3.2, 2.5), new Thing("Native Darkness Sprite", 1.9, 1.0), new Thing("Sprite Portal Generator", 1.5, 6.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room15",
                Spawn = false,
                Palette = new[] { "Sprite Square Left", "Sprite Square White Plain", "Sprite Square Right" },
                Rows = new[]
                {
                    "........",
                    "........",
                    "AAAAAAAA",
                    "BBBBBBBB",
                    "AAAAAAAA",
                    "AAAAAAAA",
                    "AAAAAAAA",
                    "AAAAAAAA",
                    "AAAAAAAA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 66, CaptureY = 30,
                        Doors = new[] { "E1", "N4", "W7" },
                        Things = new Thing[] { new Thing("Sprite Tree", 1, 2), new Thing("Sprite Tree", 1, 5), new Thing("Sprite Tree", 3, 5), new Thing("Sprite Tree", 6, 7), new Thing("Sprite Tree", 0, 8), new Thing("Native Nature Sprite", 6.1, 6.1), new Thing("Native Magic Sprite", 4.7, 2.5), new Thing("Native Craig", 3.5, 1.3), new Thing("Native Ice Sprite", 0.8, 4.0), new Thing("Sprite Portal Generator", 4.5, 7.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room16",
                Spawn = false,
                Palette = new[] { "Sprite Square Down" },
                Rows = new[]
                {
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 67, CaptureY = 47,
                        Doors = new[] { "S6" },
                        Things = new Thing[] { new Thing("Native Ice Sprite", 2.6, 1.1), new Thing("Sprite Portal Generator", 6.5, 6.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room17",
                Spawn = false,
                Palette = new[] { "Sprite Square Up" },
                Rows = new[]
                {
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 97, CaptureY = 81,
                        Doors = new[] { "N0", "W7" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 2.5, 7.5), new Thing("Native Magic Sprite", 4.0, 3.0), new Thing("Sprite Portal Generator", 5.5, 6.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room18",
                Spawn = false,
                Palette = new[] { "Sprite Square Left", "Sprite Square White Plain" },
                Rows = new[]
                {
                    ".........",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 90, CaptureY = 87,
                        Doors = new[] { "W4" },
                        Things = new Thing[] { new Thing("Sprite Tree", 4, 1), new Thing("Native Greater Magic Sprite", 4.3, 0.7), new Thing("Native Darkness Sprite", 5.8, 4.5), new Thing("Native Nature Sprite", 5.2, 1.4), new Thing("Native Greater Magic Sprite", 7.2, 6.6) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room19",
                Spawn = false,
                Palette = new[] { "Sprite Square Right", "Sprite Square Down", "Sprite Square Up", "Sprite Square Left", "Sprite Square White Plain" },
                Rows = new[]
                {
                    "..A.......A",
                    "BCAACCCCCCC",
                    "BAAA....B..",
                    "CCCCCCCCCCC",
                    "BAAADDDDBAA",
                    "BAAADDDDBAA",
                    "BAAADDDDBAA",
                    "BAAADDDDBAA",
                    "BAAADDDDBAA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 90, CaptureY = 67,
                        Doors = new[] { "N6", "S3", "W2" },
                        Things = new Thing[] { new Thing("Sprite Tree", 4, 7), new Thing("Native Sprite God", 4.1, 3.5), new Thing("Sprite Portal Generator", 8.5, 1.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room20",
                Spawn = false,
                Palette = new[] { "Sprite Square Up", "Sprite Square Down", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Blue BL", "Sprite Square Blue BR", "Sprite Square Green BL", "Sprite Square Green BR" },
                Rows = new[]
                {
                    "..AA",
                    "..AA",
                    "..AA",
                    "..AA",
                    "BCDE",
                    "FGHI",
                    "..AA",
                    "..AA",
                    "..AA",
                    "..AA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 37, CaptureY = 62,
                        Doors = new[] { "N2", "S2" },
                        Things = new Thing[] {  }
                    },
                }
            },
            new Prefab
            {
                Name = "Room21",
                Spawn = false,
                Palette = new[] { "Sprite Square Down", "Sprite Square Up", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square Green BL", "Sprite Square Green BR", "Sprite Square Blue BL", "Sprite Square Blue BR" },
                Rows = new[]
                {
                    "..AA",
                    "..AA",
                    "..AA",
                    "..AA",
                    "BCDE",
                    "FGHI",
                    "..AA",
                    "..AA",
                    "..AA",
                    "..AA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 89, CaptureY = 67,
                        Doors = new[] { "N2", "S2" },
                        Things = new Thing[] {  }
                    },
                }
            },
            new Prefab
            {
                Name = "Room22",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain" },
                Rows = new[]
                {
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 58, CaptureY = 46,
                        Doors = new[] { "S0", "W5" },
                        Things = new Thing[] { new Thing("Sprite Tree", 3, 0), new Thing("Sprite Tree", 0, 1), new Thing("Sprite Tree", 7, 1), new Thing("Sprite Tree", 4, 5), new Thing("Sprite Tree", 3, 6), new Thing("Native Ice Sprite", 2.0, 1.1), new Thing("Native Darkness Sprite", 5.9, 4.3), new Thing("Native Ice Sprite", 6.2, 2.5), new Thing("Native Nature Sprite", 2.0, 3.9), new Thing("Native Greater Ice Sprite", 1.9, 4.6), new Thing("Native Greater Fire Sprite", 6.0, 5.4) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room23",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Down" },
                Rows = new[]
                {
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                    "....A...",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 57, CaptureY = 73,
                        Doors = new[] { "E2", "W6" },
                        Things = new Thing[] { new Thing("Sprite Tree", 0, 2), new Thing("Sprite Tree", 2, 3), new Thing("Sprite Tree", 3, 3), new Thing("Sprite Tree", 1, 4), new Thing("Sprite Tree", 3, 6), new Thing("Sprite Tree", 0, 7), new Thing("Native Magic Sprite", 2.9, 8.1), new Thing("Native Ice Sprite", 4.4, 7.1), new Thing("Native Greater Magic Sprite", 4.7, 4.4) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room24",
                Spawn = false,
                Palette = new[] { "Sprite Square Up", "Sprite Square White Plain", "Sprite Square Down", "Sprite Square Left" },
                Rows = new[]
                {
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    "CCCCCCCC.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                    ".AAAAAAB.",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 104, CaptureY = 45,
                        Doors = new[] { "W0" },
                        Things = new Thing[] { new Thing("Sprite Tree", 3, 4), new Thing("Native Darkness Sprite", 1.9, 7.3), new Thing("Native Ice Sprite", 8.0, 6.6), new Thing("Sprite Portal Generator", 3.5, 9.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room25",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Down", "Sprite Square Left" },
                Rows = new[]
                {
                    "....A.....",
                    "....A.....",
                    "....A.....",
                    "BBBBABBBBB",
                    "....A.....",
                    "....A.....",
                    "....A.....",
                    "....A.....",
                    "....A.....",
                    "....A.....",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 57, CaptureY = 85,
                        Doors = new[] { "E3", "S5" },
                        Things = new Thing[] { new Thing("Sprite Tree", 0, 5), new Thing("Native Magic Sprite", 0.0, 2.4), new Thing("Native Fire Sprite", 7.5, 0.5), new Thing("Native Sprite God", 8.9, 3.3), new Thing("Native Greater Darkness Sprite", 9.9, 2.5), new Thing("Native Greater Nature Sprite", 9.6, 2.7) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room26",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Square Lime", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAB",
                    "CDEFGHIJKC",
                    "CKDEFGHIJC",
                    "CJKDEFGHIC",
                    "CIJKDEFGHC",
                    "CHIJKDEFGC",
                    "CGHIJKDEFC",
                    "CFGHIJKDEC",
                    "CEFGHIJKDC",
                    "LAAAAAAAAM",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 65, CaptureY = 58,
                        Doors = new[] { "E5" },
                        Things = new Thing[] { new Thing("Native Sprite God", 7.7, 2.3) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room27",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain" },
                Rows = new[]
                {
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 42, CaptureY = 57,
                        Doors = new[] { "N9" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 0), new Thing("Sprite Tree", 5, 2), new Thing("Sprite Tree", 3, 5), new Thing("Sprite Tree", 10, 5), new Thing("Sprite Tree", 2, 6), new Thing("Sprite Tree", 3, 6), new Thing("Sprite Tree", 6, 6), new Thing("Sprite Tree", 6, 7), new Thing("Sprite Tree", 1, 8), new Thing("Sprite Tree", 4, 8), new Thing("Native Magic Sprite", 2.9, 8.0), new Thing("Native Nature Sprite", 1.5, 2.3), new Thing("Native Ice Sprite", 0.2, 2.1), new Thing("Sprite Portal Generator", 2.5, 4.5), new Thing("Native Greater Nature Sprite", 1.4, 6.7), new Thing("Native Magic Sprite", 10.0, 0.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room28",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Right", "Sprite Square Left" },
                Rows = new[]
                {
                    "........",
                    "AAAAAAAA",
                    "........",
                    "........",
                    "BBBBBBBB",
                    "BBBBBBBB",
                    "........",
                    "........",
                    "........",
                    "........",
                    "........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 65, CaptureY = 82,
                        Doors = new[] { "E8", "W3" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 6), new Thing("Sprite Tree", 4, 8), new Thing("Native Greater Fire Sprite", 5.9, 3.0), new Thing("Native Nature Sprite", 0.2, 2.3), new Thing("Native Nature Sprite", 3.2, 4.5), new Thing("Sprite Portal Generator", 7.5, 2.5), new Thing("Native Darkness Sprite", 4.5, 2.7), new Thing("Native Fire Sprite", 7.1, 5.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room29",
                Spawn = false,
                Palette = new[] { "Sprite Square Right", "Sprite Square Up", "Sprite Square Down", "Sprite Square White Plain" },
                Rows = new[]
                {
                    ".......A",
                    ".......A",
                    "......B.",
                    "CCCCCCBA",
                    "CCCCCCBA",
                    "CCCCCCBA",
                    "CCCCCCBA",
                    "CCCCCCBA",
                    "......B.",
                    "CCCCCCBA",
                    "CCCCCCBA",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 105, CaptureY = 86,
                        Doors = new[] { "N3", "W3" },
                        Things = new Thing[] { new Thing("Native Magic Sprite", 0.1, 3.1), new Thing("Native Greater Ice Sprite", 3.3, 7.4), new Thing("Native Darkness Sprite", 6.6, 2.7), new Thing("Native Greater Fire Sprite", 5.2, 2.6), new Thing("Native Magic Sprite", 7.9, 8.6) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room30",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Lime", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple", "Sprite Square Red", "Sprite Square Orange", "Sprite Square Yellow", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAB",
                    "CDEFGHIJC",
                    "CKDEFGHIC",
                    "CJKDEFGHC",
                    "CIJKDEFGC",
                    "CHIJKDEFC",
                    "CGHIJKDEC",
                    "CFGHIJKDC",
                    "CEFGHIJKC",
                    "CDEFGHIJC",
                    "LAAAAAAAM",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 45, CaptureY = 88,
                        Doors = new[] { "E1" },
                        Things = new Thing[] { new Thing("Native Sprite God", 4.3, 7.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room31",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain", "Sprite Square Up", "Sprite Square Down", "Sprite Square Right", "Sprite Square Left" },
                Rows = new[]
                {
                    ".........AB",
                    ".........AB",
                    "CCCCCCCCCCC",
                    ".........AB",
                    ".........AB",
                    ".........AB",
                    ".........AB",
                    "DDDDDDDDDDD",
                    ".........AB",
                    ".........AB",
                    ".........AB",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 69, CaptureY = 81,
                        Doors = new[] { "E5", "W7" },
                        Things = new Thing[] { new Thing("Sprite Tree", 1, 0), new Thing("Sprite Tree", 8, 3), new Thing("Sprite Tree", 4, 5), new Thing("Sprite Tree", 6, 5), new Thing("Native Darkness Sprite", 1.7, 2.1), new Thing("Native Greater Ice Sprite", 2.7, 3.6), new Thing("Native Ice Sprite", 4.3, 3.2), new Thing("Native Magic Sprite", 1.9, 8.8) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room32",
                Spawn = false,
                Palette = new[] { "Sprite Square White Plain" },
                Rows = new[]
                {
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                    ".........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 31, CaptureY = 35,
                        Doors = new[] { "N2" },
                        Things = new Thing[] { new Thing("Sprite Tree", 2, 0), new Thing("Sprite Tree", 7, 0), new Thing("Sprite Tree", 2, 1), new Thing("Sprite Tree", 6, 1), new Thing("Sprite Tree", 7, 1), new Thing("Sprite Tree", 8, 1), new Thing("Sprite Tree", 4, 2), new Thing("Sprite Tree", 6, 2), new Thing("Sprite Tree", 6, 4), new Thing("Sprite Tree", 3, 5), new Thing("Sprite Tree", 7, 5), new Thing("Sprite Tree", 3, 6), new Thing("Sprite Tree", 7, 6), new Thing("Sprite Tree", 5, 7), new Thing("Sprite Tree", 7, 7), new Thing("Sprite Tree", 3, 9), new Thing("Sprite Tree", 8, 10), new Thing("Sprite Tree", 1, 11), new Thing("Sprite Portal Generator", 8.5, 0.5), new Thing("Native Greater Fire Sprite", 2.3, 1.2) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room33",
                Spawn = false,
                Palette = new[] { "Sprite Square Up" },
                Rows = new[]
                {
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 42, CaptureY = 35,
                        Doors = new[] { "E3", "N0", "S3" },
                        Things = new Thing[] { new Thing("Native Greater Ice Sprite", 6.8, 3.3), new Thing("Native Fire Sprite", 4.3, 6.5), new Thing("Native Greater Nature Sprite", 5.6, 9.3), new Thing("Native Magic Sprite", 3.5, 7.5), new Thing("Native Nature Sprite", 1.7, 2.8) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room34",
                Spawn = false,
                Palette = new[] { "Sprite Square Right" },
                Rows = new[]
                {
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                    "..........",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 54, CaptureY = 32,
                        Doors = new[] { "E5", "W6" },
                        Things = new Thing[] { new Thing("Native Darkness Sprite", 8.9, 1.3), new Thing("Native Sprite God", 9.9, 9.9), new Thing("Native Magic Sprite", 1.5, 7.7) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room35",
                Spawn = false,
                Palette = new[] { "Sprite Square Up" },
                Rows = new[]
                {
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                    "............",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 1, CaptureX = 41, CaptureY = 97,
                        Doors = new[] { "N9" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 10.5, 0.5), new Thing("Native Greater Fire Sprite", 4.3, 4.4) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room36",
                Spawn = false,
                Palette = new[] { "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Up", "Sprite Square Right", "Sprite Square Purple TL", "Sprite Square Purple TR", "Sprite Square Purple BL", "Sprite Square Purple BR", "Sprite Frame BL", "Sprite Frame BR" },
                Rows = new[]
                {
                    ".AAAAAAAAAAB",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEFGEEDDC",
                    "CDDEEHIEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "CDDEEEEEEDDC",
                    "JAAAAAAAAAAK",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 76, CaptureY = 66,
                        Doors = new[] { "E3", "N3", "S8", "W8" },
                        Things = new Thing[] { new Thing("Native Nature Sprite", 9.7, 1.9), new Thing("Native Darkness Sprite", 7.1, 1.3), new Thing("Native Greater Ice Sprite", 5.5, 7.7), new Thing("Native Fire Sprite", 5.9, 0.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room37",
                Spawn = false,
                Palette = new[] { "Sprite Square Up", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square Down", "Sprite Square Blue BL", "Sprite Square Blue BR", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Green BL", "Sprite Square Green BR" },
                Rows = new[]
                {
                    "......ABABCC",
                    "......DEDECC",
                    "......ABCCCC",
                    "......DECCCC",
                    "......CCCCCC",
                    "......CCCCCC",
                    "......CCCCCC",
                    "......CCCCCC",
                    "......CCCCCC",
                    "....FGCCCCCC",
                    "....HICCCCCC",
                    "..FGFGCCCCCC",
                    "..HIHICCCCCC",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 2, CaptureX = 51, CaptureY = 42,
                        Doors = new[] { "E4", "N7", "S0" },
                        Things = new Thing[] { new Thing("Native Sprite God", 3.7, 7.1) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room38",
                Spawn = false,
                Palette = new[] { "Sprite Square Red", "Sprite Square White TL", "Sprite Square White TR", "Sprite Square Black TL", "Sprite Square Black TR", "Sprite Square Orange", "Sprite Square White BL", "Sprite Square White BR", "Sprite Square Black BL", "Sprite Square Black BR", "Sprite Square Yellow", "Sprite Square Lime", "Sprite Square Green", "Sprite Square Cyan", "Sprite Square Blue", "Sprite Square Purple" },
                Rows = new[]
                {
                    ".ABCD.",
                    "EFGHIE",
                    "JCDABJ",
                    "KHIFGK",
                    "LABCDL",
                    "MFGHIM",
                    "NCDABN",
                    "OHIFGO",
                    ".ABCD.",
                    "EFGHIE",
                    "JCDABJ",
                    "KHIFGK",
                    "LABCDL",
                    "MFGHIM",
                    "NCDABN",
                    "OHIFGO",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 107, CaptureY = 68,
                        Doors = new[] { "N2", "S1" },
                        Things = new Thing[] { new Thing("Sprite Portal Generator", 0.5, 5.5) }
                    },
                }
            },
            new Prefab
            {
                Name = "Room39",
                Spawn = false,
                Palette = new[] { "Sprite Square Right", "Sprite Square Down", "Sprite Square Up", "Sprite Square White TL", "Sprite Square White TR", "Sprite Square White", "Sprite Square White BL", "Sprite Square White BR", "Sprite Square Left" },
                Rows = new[]
                {
                    ".............A",
                    "BCDEEEEEEEECDA",
                    "BFGEEEEEEEEFGA",
                    "BEEAHHHHHHHEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEEAEEEEEEBEEA",
                    "BEE.......BEEA",
                    "BCDEEEEEEEECDA",
                    "BFGEEEEEEEEFGA",
                    "BHHHHHHHHHHHHH",
                },
                Sightings = new[]
                {
                    new Sighting
                    {
                        Run = 3, CaptureX = 72, CaptureY = 80,
                        Doors = new[] { "N12", "W11" },
                        Things = new Thing[] { new Thing("Sprite Tree", 6, 1), new Thing("Sprite Tree", 9, 2), new Thing("Sprite Tree", 6, 4), new Thing("Sprite Tree", 1, 6), new Thing("Sprite Tree", 9, 6), new Thing("Sprite Tree", 11, 6), new Thing("Sprite Tree", 4, 7), new Thing("Sprite Tree", 7, 7), new Thing("Sprite Tree", 12, 8), new Thing("Sprite Tree", 7, 9), new Thing("Sprite Tree", 11, 9), new Thing("Sprite Tree", 7, 13), new Thing("Sprite Tree", 10, 13), new Thing("Sprite Tree", 4, 14), new Thing("Sprite Tree", 8, 14), new Thing("Native Fire Sprite", 12.5, 5.5), new Thing("Native Nature Sprite", 13.3, 12.6), new Thing("Native Magic Sprite", 8.5, 5.9) }
                    },
                }
            },
        };

        public const int ArenaSize = 22;
        public static readonly string[] ArenaInitial =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DEFGGGGGGGGGGGGGGGGHID",
            "DJKGGGGGGGGGGGGGGGGLMD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOQRSSSSEFOOOOPPD",
            "DNNOOOOTUSSSSJKOOOOPPD",
            "DNNOOOOPPOOOONNOOOOPPD",
            "DNNOOOOPPOOOONNOOOOPPD",
            "DNNOOOOPPOOOONNOOOOPPD",
            "DNNOOOOPPOOOONNOOOOPPD",
            "DNNOOOOVWGGGGHIOOOOPPD",
            "DNNOOOOXYGGGGLMOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DNNOOOOOOOOOOOOOOOOPPD",
            "DQRSSSSSSSSSSSSSSSSVWD",
            "DTUSSSSSSSSSSSSSSSSXYD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaDarkness =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DOOOOOOOOSSSSOOOOOOOOD",
            "DOOOOOOOOSSSSOOOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOSSSSSSSSSSSSSSSSOOD",
            "DOOSSSSSSSSSSSSSSSSOOD",
            "DSSSSSSSSSSSSSSSSSSSSD",
            "DSSSSSSSSSSSSSSSSSSSSD",
            "DSSSSSSSSSSSSSSSSSSSSD",
            "DSSSSSSSSSSSSSSSSSSSSD",
            "DOOSSSSSSSSSSSSSSSSOOD",
            "DOOSSSSSSSSSSSSSSSSOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOSSSSSSSSOOOOOOD",
            "DOOOOOOOOSSSSOOOOOOOOD",
            "DOOOOOOOOSSSSOOOOOOOOD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaDarknessFlash =
        {
            ".........BBBBBBBBBBBBC",
            "........bbbbbbbbbbbbbD",
            ".......bbbbbbbbbbbbbbD",
            "......bbbbbbbbbbbbbbbD",
            "......bbbbbbbbbbbbbbbD",
            ".....bbbbbbbbbbbbbbbbD",
            ".....bbbbbbbbbbbbbbbbD",
            "....bbbbbbbbbbbbbbbbbD",
            "....bbbbbbbbbbbbbbbbbD",
            "....bbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "..bbbbbbbbbbbbbbbbbbbD",
            "..bbbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...bbbbbbbbbbbbbbbbbbD",
            "...BBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaIce =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DNNNNNNNNNNNNNNNNNNNND",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaIceFlash =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            "DccccccccccccccccccccD",
            ".ccccccccccccccccccccD",
            "..cccccccccccccccccccD",
            "...BBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaLastFlash =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaLast =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DEFGGGGGGGGGGGGGGGGHID",
            "DJKGGGGGGGGGGGGGGGGLMD",
            "DNNHIGGGGGGGGGGGGVWPPD",
            "DNNLMGGGGGGGGGGGGXYPPD",
            "DNNNNVWSSSSSSSSQRPPPPD",
            "DNNNNXYSSSSSSSSTUPPPPD",
            "DNNNNPPQRSSSSEFNNPPPPD",
            "DNNNNPPTUSSSSJKNNPPPPD",
            "DNNNNPPPPOOOONNNNPPPPD",
            "DNNNNPPPPOOOONNNNPPPPD",
            "DNNNNPPPPOOOONNNNPPPPD",
            "DNNNNPPPPOOOONNNNPPPPD",
            "DNNNNPPVWGGGGHINNPPPPD",
            "DNNNNPPXYGGGGLMNNPPPPD",
            "DNNNNHIGGGGGGGGEFPPPPD",
            "DNNNNLMGGGGGGGGJKPPPPD",
            "DNNEFSSSSSSSSSSSSQRPPD",
            "DNNJKSSSSSSSSSSSSTUPPD",
            "DQRSSSSSSSSSSSSSSSSVWD",
            "DTUSSSSSSSSSSSSSSSSXYD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaDead =
        {
            "ABBBBBBBBBBBBBBBBBBBBC",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "DOOOOOOOOOOOOOOOOOOOOD",
            "ZBBBBBBBBBBBBBBBBBBBBa",
        };
        public static readonly string[] ArenaPalette = { "", "Sprite Frame TL", "Sprite Frame Horizontal", "Sprite Frame TR", "Sprite Frame Vertical", "Sprite Square Blue TL", "Sprite Square Blue TR", "Sprite Square Right", "Sprite Square Red TL", "Sprite Square Red TR", "Sprite Square Blue BL", "Sprite Square Blue BR", "Sprite Square Red BL", "Sprite Square Red BR", "Sprite Square Up", "Sprite Square Black", "Sprite Square Down", "Sprite Square Purple TL", "Sprite Square Purple TR", "Sprite Square Left", "Sprite Square Purple BL", "Sprite Square Purple BR", "Sprite Square Green TL", "Sprite Square Green TR", "Sprite Square Green BL", "Sprite Square Green BR", "Sprite Frame BL", "Sprite Frame BR", "Sprite Square Purple", "Sprite Square Blue" };
        public static string ArenaGround(string[] state, int x, int y) { return ArenaPalette[Alphabet.IndexOf(state[y][x])]; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
