namespace wServer.realm.worlds
{
    public static class AbyssPrefabs
    {
        public sealed class Door
        {
            public readonly int X, Y, DX, DY;

            public Door(int x, int y, int dx, int dy)
            {
                X = x;
                Y = y;
                DX = dx;
                DY = dy;
            }
        }

        public sealed class Prefab
        {
            public string Name;
            public int SpotX, SpotY;
            public Door[] Doors;
            public string[] Cells;
            public string[] Rows;

            public int Width { get { return Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }
        }

        internal const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static readonly Prefab Boss = new Prefab
        {
            Name = "Boss",
            SpotX = 22,
            SpotY = 22,
            Doors = new[] { new Door(0, 13, -1, 0), new Door(0, 27, -1, 0), new Door(21, 0, 0, -1), new Door(21, 44, 0, 1), new Door(44, 13, 1, 0), new Door(44, 27, 1, 0) },
            Cells = new[]
            {
                "|",
                "|Abyss Fort Wall",
                "|Abyss Column Wall",
                "Abyss Volcanic Tile|",
                "Abyss Lava|",
                "Abyss Fort Tile|",
                "Abyss Fort Tile Dual|",
                "Abyss Lava Path|Abyss Partial Volcanic Floor",
                "Abyss Lava|Abyss Fireball",
                "Abyss Lava|Abyss Sunken Statue",
                "Abyss Fort Tile Symbol|",
                "Abyss Fort Tile Checkboard|",
                "Abyss Fort Tile|Abyss Anvil",
                "Abyss Fort Tile Checkboard|Abyss Column",
                "Abyss Fort Tile|Abyss Forge Unlit",
                "Abyss Fort Tile Dark|",
                "Abyss Fort Tile Dual|Abyss Column",
                "Abyss Fort Tile Dark|Abyss Hammer",
                "Abyss Fort Tile|Abyss Hammer",
                "Abyss Lava|Abyss Hot Rock",
                "Abyss Lava Clean|Abyss Partial Fort Floor TL",
                "Abyss Lava Clean|Abyss Partial Fort Floor U",
                "Abyss Lava Clean|Abyss Partial Fort Floor TR",
                "Abyss Lava Clean|Abyss Partial Fort Floor L",
                "Abyss Fort Tile Clean|",
                "Abyss Lava Clean|Abyss Partial Fort Floor R",
                "Abyss Fort Tile Clean|Abyss Forge Lit",
                "Abyss Fort Tile Clean|@Fire",
                "Abyss Lava Clean|",
                "Abyss Lava|Abyss Column",
                "Abyss Lava Clean|Abyss Fireball",
                "Abyss Fort Tile|Abyss Column",
                "Abyss Lava Clean|Abyss Hot Rock",
                "Abyss Fort Tile Glyph Z|",
                "Abyss Fort Tile Glyph N|",
                "Abyss Fort Tile Glyph X|",
                "Abyss Fort Tile Glyph O|",
                "Abyss Fort Tile Glyph S|",
                "Abyss Fort Tile Glyph D|",
                "Abyss Fort Tile|Abyss Skull",
                "Abyss Fort Tile Symbol|Abyss Forge Unlit",
                "Abyss Fort Tile Dual|Abyss Forge Unlit",
                "Abyss Fort Tile|@Statue",
                "Abyss Lava|Abyss Hammer",
                "Abyss Lava Clean|Abyss Partial Fort Floor BL",
                "Abyss Lava Clean|Abyss Partial Fort Floor D",
                "Abyss Lava Clean|Abyss Partial Fort Floor BR",
                "Abyss Fort Tile|Abyss Props",
                "Abyss Fort Tile Checkboard|Abyss Forge Unlit",
                "Abyss Lava|Abyss Anvil"
            },
            Rows = new[]
            {
                ".........AAAAAAAAABAACCCCDBAAAAAAAAA.........",
                ".........AEFEDDDDDDDDDDGGDDDDHDDDDDA.........",
                ".........ADDDDDIDDDDDDDGGDFJEFEKEFKA.........",
                ".........BDDDDDDDKEEELFEKEEEEEFKFEEB.........",
                ".........AKFEEMEEEFEKFEENOEEFEPOEFEA.........",
                ".........AEEFKOEOFEEQKEEEEEEEEOEEEEA.........",
                "......AAAAEFJEEEEEOEEEERFJEFEEEOOFOAAAA......",
                "......AEEEFEEEOEFEEFKFKKEJEEEEEDSDDDDDA......",
                "......AETUUUUUUUUUUUUUUUUUUUUUUUUUUUVDA......",
                "AAABAAAEWXXXXXXXXXXXXXXXXXXXXXXXXXXXYDAAABAAA",
                "AEEEEFEEWXZXaXXXXXXXXXXXXXXXXXXXaXZXYOEEKEOEA",
                "AEEFKEEEWXXXXXXXXXXXXXXXXXXXXXXXXXXXYFKKEEEKA",
                "ADDEEEEFWXaXTUUUUUUUUUUUUUUUUUUUVXaXYEJEEEOEA",
                "ADDDHDDDWXXXWbbbbbbGGGGbbbbbbbbbYXXXYEFEEEEEA",
                "ADDDcHDDWXXXWbbbbbbbGGGGbbdbbbbbYXXXYEEEeKEEA",
                "ADDDDDDDWXXXWbbbbfbbbGGGGbbbbbbbYXXXYDDDHDEFA",
                "ADDDDDDDWXXXWbbbbbbbGGGGbbbbbbbbYXXXYDDDHDDDA",
                "ADDDDDDDWXXXWbbbbbbbghijkbbbfbbbYXXXYEEHHDDDA",
                "BDHDDDDDWXXXWbdbbbbkXXXXXgbbbbbbYXXXYEFEEEDDA",
                "AFKDDDDDWXXXWbbbbbiXXXXXXXlbbbGGYXXXYEEEJKEFA",
                "AEEmLEDDWXXXWbbGGlXXXXXXXXXiGGGGYXXXYEKEEFEKA",
                "AEEOEEEEWXXXWGGGGhXXXXXXXXXjGGGGYXXXYEKEFnFEA",
                "AFEEEEJEWXXXWGGGGjXXXXXXXXXhGGGGYXXXYFEEJFEEA",
                "AEEoERKEWXXXWGGGGgXXXXXXXXXkGGbbYXXXYJELEEEEA",
                "AEFpEJEEWXXXWGGbbkXXXXXXXXXgbbbbYXXXYEKEJREEA",
                "AEEREEKFWXXXWbbbbbjXXXXXXXhbbbbbYXXXYDDEFOEEA",
                "BHDEEFEEWXXXWbbdbbblXXXXXibbbbfbYXXXYDDqDFEEA",
                "ADDDDDDDWXXXWbbbbbbbhglkjbbbbbbbYXXXYDDDDSDEC",
                "ADDDDHDDWXXXWbbbfbbbGGGGbbbdbbbbYXXXYDGHGGDDC",
                "AEKEEEEEWXXXWbbbbbdbbGGGbbbbbbbbYXXXYGGGGGHDC",
                "AEEKeEEEWXXXWbbbbbbbbGGGGbbbbbbbYXXXYGGGcGGGC",
                "AmEEEEEEWXXXWbbbbbbbbbGGGGbbbbbbYXXXYEEEDGGGC",
                "AEKEJFEEWXaXrssssssssssssssssssstXaXYEJEEEEDA",
                "AEEEEFKFWXXXXXXXXXXXXXXXXXXXXXXXXXXXYEJEEEEEA",
                "AHDDDDDDWXZXaXXXXXXXXXXXXXXXXXXXaXZXYEFJJEJEA",
                "AAABAAADWXXXXXXXXXXXXXXXXXXXXXXXXXXXYEAAABAAA",
                "......AFrssssssssssssssssssssssssssstEA......",
                "......AEFKEEEEKEEEEEEFEEEEEEEEOEEFmOEEA......",
                "......AAAAEEFEEEEJKEFEEEFEOEEEEEEJuAAAA......",
                ".........AOKKOEEEKKvKKKFEFEEEEEFEJEA.........",
                ".........ADDDDcDDDHDDwDOOEEEEEeEEEJA.........",
                ".........BDDDHDDDDqDDDDDDHDDDDDDDDDB.........",
                ".........AEEEOEKEEmDqDDDDDDDDDDDDDDA.........",
                ".........AOEFEOFEOEJKJOEFDDDDDHHDDDA.........",
                ".........AAAAAAAAABAAAAAAABAAAAAAAAA........."
            }
        };

        public static readonly Prefab Treasure = new Prefab
        {
            Name = "Treasure",
            SpotX = 14,
            SpotY = 8,
            Doors = new[] { new Door(0, 6, -1, 0) },
            Cells = new[]
            {
                "|",
                "Abyss Fort Tile Clean|Abyss Fort Wall",
                "Abyss Fort Tile Clean|",
                "Abyss Fort Tile Checkboard|",
                "Abyss Fort Tile Dual|",
                "Abyss Fort Tile Clean|Abyss Column Wall",
                "Abyss Fort Tile Symbol|",
                "Abyss Fort Tile Checkboard|Abyss Column Wall",
                "Abyss Fort Tile Dark|"
            },
            Rows = new[]
            {
                ".......AAAAA.....AAAAA.",
                "......AABBBAAAAAAABBBAA",
                "......ABCDCBEBBBEBCDCBA",
                "......ABDFDBBCDCBBDFDBA",
                "......ABCDCBBDFDBBCDCBA",
                "AAAAAAAABBBBBCDCBBBBBAA",
                "CECECECAEBBBBBBBBBBBGA.",
                "CCCCCCCCBCDCBHHHBCDCBA.",
                "CCCCCCCCBDFDBHHHBDFDBA.",
                "CCCCCCCCBCDCBHHHBCDCBA.",
                "CECECECAEBBBBBBBBBBBGA.",
                "AAAAAAAABBBBBCDCBBBBBAA",
                "......ABCDCBBDFDBBCDCBA",
                "......ABDFDBBCDCBBDFDBA",
                "......ABCDCBEBBBEBCDCBA",
                "......AABBBAAAAAAABBBAA",
                ".......AAAAA.....AAAAA."
            }
        };

        public static readonly Prefab FortQuad = new Prefab
        {
            Name = "FortQuad",
            SpotX = 18,
            SpotY = 18,
            Doors = new[] { new Door(0, 7, -1, 0), new Door(7, 0, 0, -1), new Door(35, 7, 1, 0) },
            Cells = new[]
            {
                "|",
                "|Abyss Volcanic Wall",
                "Abyss Volcanic Tile|",
                "Abyss Volcanic Tile|@Statue",
                "Abyss Lava|",
                "Abyss Fort Tile Clean|",
                "Abyss Lava Path|Abyss Partial Volcanic Floor",
                "Abyss Lava|Abyss Fireball",
                "|Abyss Column Wall",
                "|Abyss Fort Wall",
                "Abyss Fort Tile Clean|@Statue",
                "Abyss Fort Tile Clean|@Fire",
                "Abyss Lava|Abyss Column Wall",
                "Abyss Volcanic Tile|Abyss Fort Wall",
                "Abyss Volcanic Tile|Abyss Skull",
                "Abyss Volcanic Tile|Abyss Column Wall",
                "Abyss Volcanic Tile|Abyss Flame 2",
                "Abyss Lava|Abyss Fort Wall",
                "Abyss Lava|Abyss Sunken Statue"
            },
            Rows = new[]
            {
                "AAAAAAABBCBDAAAAAAAAAAAAAAAAAAAAAAAA",
                "ADDDDDDEEEEEFDDDDDGDFDDFEEEEEDGDFDDA",
                "ADFDDDDEEEEEFDFDDDFDFDDDEEEEEDDDDFDA",
                "AGDHIIIEEEEEIIIHFDDDHIIIEEEEEIIIHDDA",
                "AGDIEEEEEEEEEEEIDDDDIEEEEEEEEEEEIDDA",
                "ADDIEJEEEEEEEKEIDDDDIEKEEEEEEEJEIDDA",
                "ADDIEEEEEEEEEEEIFDDFIEEEEEEEEEEEIGDA",
                "BEEEEEEEEEEEEEELMBBNOEEEEEEEEEEEEEEB",
                "GEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEB",
                "GEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEB",
                "FEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEF",
                "FEEEEEEEEEEEEEEOPBDFFEEEEEEEEEEEEEED",
                "ADDIEEEEEEEEEEEIFFDFIEEEEEEEEEEEIDDA",
                "ADFIEKEEEEEEEJEIFFFFIEJEEEEEEEKEIGDA",
                "ADDIEEEEEEEEEEEIFFFFIEEEEEEEEEEEIDGA",
                "ADDHIIIOEEEFIIIHDDFFHIIIHEEEHIIIHDDA",
                "AFDDDFDMEEEFFDDDDFFFGDDDIEEEIDDDDDDA",
                "ADDDDFDMEEEQFFFFDDFFDDDDIEEEIDDDDDDA",
                "AFDGDDDDEEEDFFFFFFFFFDDDIEEEIDDDDDFA",
                "ADDDDDDIEEEIFFDDFFFFDDDDIEEEIDFDGDDA",
                "ADDHIIIHEEEHIIIHDFDFHIIIHEEEHIIIHDDA",
                "AGDIEEEEEEEEEEEIDDFFIEEEEEEEEEEEIDDA",
                "ADDIEKEEEEEEEJEIGDDDIEJEEEEEEEKEIDDA",
                "ADFIEEEEEEEEEEEIDDDDIEEEEEEEEEEEIDDA",
                "AEEEEEEEEEEEEEEHIIIIHEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEA",
                "AEEEEEEEEEEEEEEHIIIIHEEEEEEEEEEEEEEA",
                "ADDIEEEEEEEEEEEIGDDGIEEEEEEEEEEEIDDA",
                "ADDIEJEEEEEEEKEIDDDDIEKEEEEEEEJEIDDA",
                "ADDIEEEEEEEEEEEIDGDDIEEEEEEEEEEEIDDA",
                "ADDHIIIEEEEEIIIHDDDDHIIIEEEEEIIIHDDA",
                "ADDDDDDEEEEEDDDGDDFDDDRDEEEEEGDDDDDA",
                "ADDDDDDEEEEEDDDDDDDDGDDDEEEEEDDDDDDA",
                "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA"
            }
        };

        public static readonly Prefab FortHall = new Prefab
        {
            Name = "FortHall",
            SpotX = 9,
            SpotY = 14,
            Doors = new[] { new Door(0, 19, -1, 0), new Door(18, 4, 1, 0) },
            Cells = new[]
            {
                "|",
                "|Abyss Volcanic Wall",
                "Abyss Lava|",
                "Abyss Lava|Abyss Fireball",
                "Abyss Lava Path|Abyss Partial Volcanic Floor",
                "|Abyss Fort Wall",
                "Abyss Fort Tile Clean|",
                "Abyss Volcanic Tile|",
                "Abyss Fort Tile Clean|@Fire",
                "Abyss Fort Tile Clean|Abyss Fort Wall",
                "Abyss Fort Tile Clean|Abyss Anvil",
                "Abyss Fort Tile Clean|Abyss Hammer"
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAAA",
                "ABBBBCBBBBBDBBBBBBA",
                "ABBBBBBBBBBBBBBBCBA",
                "ABBEEEBBBBBEEEEEBBA",
                "ABCEFFFFFFFFFFFBBBG",
                "ABDEFFFFFFFFFFFDBBG",
                "ACDEFFHFFFFFFFFBBDG",
                "ABBEFFFFFFFFFFFDDBG",
                "ABBEFFFFFFFFFFFDDDG",
                "ABBEFFFFFIIFFFIEBDA",
                "ABBEFFFFFFFFFFFEBBA",
                "ABBEFFFFFFFFFFFEBDA",
                "ABBEFFFFFFFFFFFEDDA",
                "ADBEFFFFFFFFFFFEBCA",
                "ADBEFFFFFFFFFFFECBA",
                "ADBEIFFFIIFFFFFEBBA",
                "ABBEFFFFFIFFFFFEBBA",
                "ABBEFJFFFIFFFFFEBBA",
                "ABDEFFKFFIFFFFFEBBA",
                "DDDDFFFFFIFFFFFEBBA",
                "GDBBFFFFFFFFFFFEDDA",
                "BBDBFFFFFFFFFHFEDBA",
                "BBBBFFFFFFFFFFFEBDA",
                "BBBBFFFFFFFFFFFEBBA",
                "ABBEEEEBBDDCEEEEDBA",
                "ADBBBBBBDBBBBBDBBCA",
                "ABDBBBCBCBBBBBBBBCA",
                "AAAAAAAAAAAAAAAAAAA"
            }
        };

        public static readonly Prefab FortL = new Prefab
        {
            Name = "FortL",
            SpotX = 13,
            SpotY = 14,
            Doors = new[] { new Door(6, 0, 0, -1), new Door(15, 28, 0, 1) },
            Cells = new[]
            {
                "|",
                "|Abyss Volcanic Wall",
                "Abyss Lava|Abyss Fireball",
                "Abyss Lava|",
                "Abyss Lava Path|Abyss Partial Volcanic Floor",
                "Abyss Volcanic Tile|",
                "|Abyss Column Wall",
                "|Abyss Fort Wall",
                "Abyss Fort Tile Clean|",
                "Abyss Fort Tile Clean|@Statue",
                "Abyss Fort Tile Checkboard|",
                "Abyss Fort Tile Symbol|",
                "Abyss Fort Tile Dark|",
                "Abyss Fort Tile Dual|",
                "Abyss Fort Tile Clean|@Fire",
                "Abyss Lava|Abyss Hot Rock"
            },
            Rows = new[]
            {
                "AAAAAABCDDEAAAAAA.........",
                "ACCCCBCDDBCCCCCDA.........",
                "ACCCBCCCDDDDCCCCA.........",
                "ACCFGGCDDDDGGFCCA.........",
                "ACBGHHHHHHHHHGCCA.........",
                "ACBGHIHHHHHIHGCDA.........",
                "ACBGJHHKLHHHHGCCA.........",
                "ACCGHHHHHHHHHGCCAAAAAAAAAA",
                "ACCGHHHHHHHHHGDCCCCCCCCDDA",
                "ACCGHLHHHHHHHGCBDCCCCCCCCA",
                "ACCGHHHHHHHLHFGGGGGGGGFBCA",
                "ACCGHHHHMHHKHHHHHHHJHHGDCA",
                "ACCGHHHHHHJHHLHHMHHHNHGCOA",
                "ACCGHHHLHHHHHHHHHHHHHHGCCA",
                "ACBGHMHHHHHHHHHHHKHHHHGCCA",
                "ACCGHHHHHLHHHHLHHHHHHHGCCA",
                "ABCGHNHHHHHHMHHHHHHLHHGCCA",
                "ACCGHHHHJHHHHLHHHJHHHHGCCA",
                "ACCFGGGGGGGGFHHHHMHHHHGCCA",
                "ACCCCBCCCCCCGHHHHHHHHHGCDA",
                "ACCCCCCCBBCCGHHHHHLHHHGCCA",
                "AAAAAAAAAADCGKHHHHKHHKGCCA",
                ".........ACCGHHHHMHHHHGCDA",
                ".........ACCGHIHHHHHIHGDCA",
                ".........ACCGHHHHHHHHHGCCA",
                ".........ACCFGGCCDDCGGFDCA",
                ".........ADCCCCDCDDCCCCCCA",
                ".........ACDCCCDCDDCCDCDCA",
                ".........AAAAAAECDDCAAAAAA"
            }
        };

        public static readonly Prefab FortPlus = new Prefab
        {
            Name = "FortPlus",
            SpotX = 15,
            SpotY = 15,
            Doors = new[] { new Door(0, 13, -1, 0), new Door(13, 0, 0, -1), new Door(13, 30, 0, 1), new Door(30, 13, 1, 0) },
            Cells = new[]
            {
                "|",
                "|Abyss Volcanic Wall",
                "Abyss Lava|",
                "Abyss Volcanic Tile|",
                "Abyss Lava Path|Abyss Partial Volcanic Floor",
                "Abyss Lava|Abyss Fireball",
                "|Abyss Column Wall",
                "|Abyss Fort Wall",
                "Abyss Fort Tile Dark|",
                "Abyss Fort Tile|",
                "Abyss Fort Tile Dual|",
                "Abyss Fort Tile Symbol|",
                "Abyss Fort Tile|@Fire",
                "Abyss Lava|Abyss Sunken Statue",
                "Abyss Lava|Abyss Hot Rock",
                "Abyss Fort Tile|@Statue",
                "Abyss Fort Tile Checkboard|",
                "Abyss Lava|@Statue",
                "Abyss Fort Tile Symbol|Abyss Hammer",
                "Abyss Fort Tile|Abyss Props",
                "Abyss Fort Tile|Abyss Anvil",
                "Abyss Lava|Abyss Hammer"
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAABBCCCAAAAAAAAAAAAA",
                "ABBBDBBBBBBBBDDBDDBBBBDDBBBBBBA",
                "ADBBBBBBBBBBBBDDDDDDBDBBBBBDBBA",
                "AEBBBBBBBBBFGDHIIJGFBDDDBBDBDBA",
                "ABBBBBBEDDBGDDIIIJIGBEEEBBBBBDA",
                "ABBBBFGGGGGFDDDKKIIFGGGGGFBBBDA",
                "ABBBBGEBBIIIBDDIIIHIKIBDBGDBBBA",
                "ABBBBGBBIKIKIDDDHIILKIHEEGBBBBA",
                "ABBBBGBBIIIIIIBBMKKIJIKHBGBBBBA",
                "ADBENGBBBKIIIIIBBDIIJIIIIGBBBBA",
                "ABEBBGIBBOIIKPIDDDDIIPIIHGBDBBA",
                "ABEFGFPBBBIIKKIIDBDDIIJIHFGFBBA",
                "ABBGIIIIBBBJIIJIIBQBDIIIIIIGBDA",
                "CBBDIIIIIBBBIIIIIIBBBIIHPIPBDEA",
                "CBDDIIKIKRBBBJPIIIIBBBIIIIIIBBA",
                "CDDDDPIKIIJBBDIIIIIIBBBIIIIIBBA",
                "CDDBBBJIIIIIDDDIIIKIIBBBIPIIBBA",
                "CBBSBBIJIILIIDDDIIKIIIBBBHIIBBA",
                "ABBGBBBIIPIIIDDDBIIIIHIEEBIGBBA",
                "ABBFGFBBIKIIIIDBBIKIIPITBFGFBBA",
                "ABBBBGBBIIIIIIIBEBJILIIIBGDBBBA",
                "ABBBBGBBBIOIIIIBBBBKIIIIIGBDBBA",
                "AEBBBGBBBKKIIIIIBBBUIIIIDGBDEBA",
                "ABBBBGBBBIIIIHHIIBBBBIIBDGDBBBA",
                "ABBDBGBBEBIIIIIIIIBBBBBBDGDBBBA",
                "ABBDBFGGGGGFKIIIIIKFGGGGGFBBDBA",
                "ABBBBBBBBEBGIIIIIIIGBBBBBBBBBBA",
                "ABBBBBEBBBEFGIIIIPGFDBBBDBBDBBA",
                "ABDBBBBBBBBBDDDDBBBEEBBBBBBBBBA",
                "ABBBBEBBBBBBEBDDBBBBBBBBBBBBBEA",
                "AAAAAAAAAAAAACCCCCAAAAAAAAAAAAA"
            }
        };

        public static readonly Prefab[] Forts = { FortQuad, FortHall, FortL, FortPlus };
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
