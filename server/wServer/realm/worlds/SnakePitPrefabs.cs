namespace wServer.realm.worlds
{
    public static class SnakePitPrefabs
    {
        public sealed class Prefab
        {
            public string Name;
            public int CaptureX, CaptureY;
            public int SpotX, SpotY;
            public string[] Cells;
            public string[] Rows;

            public int Width { get { return Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }
        }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static readonly Prefab Treasure = new Prefab
        {
            Name = "Treasure",
            CaptureX = 8,
            CaptureY = 30,
            SpotX = 6,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "SP Closed Grate|",
                "SP Grate|SP Snake Grate",
                "Composite|SP Wall Plain",
                "SP Tile|Brown Pillar",
                "SP Tile|Pit Snake",
                "SP Tile|",
                "SP Tile|Pit Viper",
                "SP Hall Tile|Snakepit Button",
                "SP Hall Tile|",
                "SP Closed Grate|Brown Pillar",
                "SP Closed Grate|Broken Brown Pillar",
                "SP Closed Grate|Snakepit Dart Thrower",
                "SP Closed Grate|Snakepit Dart Thrower 2",
                "SP Guard Grate NW|",
                "SP Guard Grate N|",
                "SP Guard Grate NE|",
                "SP Guard Grate W|",
                "SP Guard Grate M|",
                "SP Guard Grate E|",
                "SP Guard Grate SW|",
                "SP Guard Grate S|",
                "SP Guard Grate SE|",
                "SP Closed Grate|Pit Snake",
                "SP Closed Grate|Pit Viper",
                "SP Hall Tile|SP Wall Decor",
            },
            Rows = new[]
            {
                "....AABAA....",
                "...ABCDCBA...",
                "...EFGHHFE...",
                "...AHIJHHA...",
                "...EFHHHFE...",
                "EEBAKKKKKABEE",
                "ELHHHHHHHHHME",
                "ACHHHHHHHHHCA",
                "ACHHHHHHHHHCA",
                "ANHHHHHHHHHOA",
                "ACHHHHHHHHHCA",
                "ACHHHHHHHHHCA",
                "ACHHHPQRHHHCA",
                "ANHHHSTUHHHOA",
                "ACHHHVWXHHHCA",
                "ACHHHHHHHHHCA",
                "ACHHHHHHHHHCA",
                "ANHHHHHHHHHOA",
                "ACHHHHHHHHHCA",
                "ACHHHHHHHHHCA",
                "ECCCCHHHCCCCE",
                "EEAELHHHLEAEE",
                "...BCHHHCB...",
                "...BCHHHCB...",
                "AAAELHHILEAAA",
                "ADCYZHHHYCCDA",
                "AYHHHHHHHIHCB",
                "BCHHHHHHHHHCE",
                "ACHHHHHHHHHCA",
                "ACHHHHHHHHHCa",
                "BCHHHHHHHHHCA",
                "ECHHHHHHHHHCA",
                "ECCCCCCCCCCCE",
                "EEEEAAAAAEEEE",
            }
        };

        public static readonly Prefab Room1 = new Prefab
        {
            Name = "Room1",
            CaptureX = 23,
            CaptureY = 49,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "SP Tile|",
                "Composite|SP Wall Plain",
                "Composite|SP Wall Candles",
                "SP Tile|SP Mound",
                "SP Tile|Brown Python",
                "SP Tile|SP Jar",
                "SP Tile|SP Bust",
                "SP Tile|SP Foliage",
                "SP Tile|Yellow Python",
                "SP Tile|Greater Pit Snake",
            },
            Rows = new[]
            {
                "........AAA........",
                ".....AAAABAAAC.....",
                "...ADABBBBBBBAAA...",
                "..ADBBEFBBBBBBGAA..",
                "..ABBBBBBBBBBBBBD..",
                ".ACBHBBBBBBBBBBBAA.",
                ".AIBBJBBBBBBBBBBBA.",
                ".ABBBBBJBBBBBBIBBA.",
                "ADBBBBBBBBBBBIBBBAA",
                "ABBBBBBBBBBBBBBBBGA",
                "DABBBEBBBBBBIBBBBAA",
                ".ABBBBBBBBBBJBBBBA.",
                ".AIBBBBBBBBBBBBBGA.",
                ".AABBBBBBIBBIBBBAA.",
                "..ABBBJBBBBKBGBBA..",
                "..AABBBBBBBBBBBAA..",
                "...AADBBGBBBBAAA...",
                ".....ADADFAAAA.....",
                "........AAC........",
            }
        };

        public static readonly Prefab Spawn = new Prefab
        {
            Name = "Spawn",
            CaptureX = 36,
            CaptureY = 69,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "SP Closed Grate|",
                "SP Tile|",
                "Composite|SP Wall Plain",
                "SP Closed Grate|Brown Pillar",
                "SP Closed Grate|Broken Brown Pillar",
            },
            Rows = new[]
            {
                "......ABAAABA......",
                "......ACCCCCA......",
                "...AAAADDDDDEEEB...",
                "..AADDDDDDDDDDDAB..",
                "..BDDDDDDDDDDDDDB..",
                "..ADDFDDDDDDDGDDA..",
                "AEADDDDDDDDDDDDDAAB",
                "BCDDDDDDDCDDDDDDDCB",
                "ACDDDDDDCCCDDDDDDCA",
                "ACDDDDDCCCCCDDDDDCA",
                "ACDDDDDDCCCDDDDDDCA",
                "ACDDDDDDDCDDDDDDDCB",
                "AAEDDDDDDDDDDDDDBAA",
                "..EDDGDDDDDDDFDDA..",
                "..BDDDDDDDDDDDDDA..",
                "..ABDDDDDDDDDDDAA..",
                "...ABAADDDDDAAAA...",
                "......ACCCCCA......",
                "......ABAAEAA......",
            }
        };

        public static readonly Prefab Room2 = new Prefab
        {
            Name = "Room2",
            CaptureX = 55,
            CaptureY = 71,
            SpotX = 6,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "SP Tile|",
                "SP Tile|SP Jar",
                "Composite|SP Wall Plain",
                "SP Tile|Brown Python",
                "SP Tile|SP Foliage",
                "SP Tile|SP Mound",
                "SP Tile|Fire Python",
                "SP Tile|Yellow Python",
            },
            Rows = new[]
            {
                "AAAAABAAAABA",
                "ACCCDCCCDDCA",
                "ACCCCCCCCCCE",
                "ACCCCCCCCCCA",
                "ACCCCCCCFCCA",
                "ACCFCGCCCCCA",
                "ECCCCCCCCCCA",
                "ACCCCCHCCCCE",
                "ACCCCCCCCCCA",
                "AGCCCCCCCCCA",
                "EICCCCCCCCCA",
                "ACJIICCCCCCA",
                "AIICDCFCDCHA",
                "ABBAAAEEAAAA",
            }
        };

        public static readonly Prefab Boss = new Prefab
        {
            Name = "Boss",
            CaptureX = 88,
            CaptureY = 70,
            SpotX = 16,
            SpotY = 16,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Plain",
                "Composite|SP Wall Candles",
                "Composite|SP Wall Decor",
                "SP Closed Grate|",
                "SP Tile|",
                "Metal Plates|SP Wall Candles",
                "SP Hall Tile|",
                "SP Hall Tile|SP Destructible Wall",
                "Composite|SP Wall Path",
                "Composite|SP Wall End",
                "SP Tile|Rags",
                "SP Hall Tile|Rags",
                "SP Tile|Stheno the Snake Queen",
                "SP Hall Tile|SP Wall Path",
            },
            Rows = new[]
            {
                "....AAAABCCCCCACBBCCCCCCBAAAA....",
                "....ADDDDDDDDDDDDDDDDDDDDDDDA....",
                "....ADEEEEEEEEEEEEEEEEEEEEEDA....",
                "....ADDEEEEEEEEEEEEEEEEEEEDDA....",
                "AAAABFDEEEEEEGGGGGGGEEEEEEDFBAAAA",
                "ADDDFFDEEEEEEGHIDIBGEEEEEEDFFDDDA",
                "ADEDDDDEEEEEEGHJJIIGEEEEEEDDDDEDA",
                "ADEEEEEEEEEEEGGIBIGGEEEEEEEEEEEDA",
                "BDEEEEEEEEEEEEGGGGGEEEEEEEEEEEEDB",
                "CDEEEEEEEEEEEEEEEEEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEEEEEEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEKEGEEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEEEGEEEEEEEEEEEEEEDC",
                "CDEEGGGGEEEEEEKEGEKKEEEEEGGGGEEDC",
                "CDEEGBIGGEEEEKGGLGGEEEEEGGIBGEEDC",
                "BDEEGIIIGEEEEELGGLLEEEEEGIIIGEEDB",
                "BDEEGDHGGEEGGGGLMGLGGGEEGBJDGEEDB",
                "BDEEGNHHGEEEEELGLGGEEEEEGIIIGEEDB",
                "CDEEGHHGGEEEKEGLGLGKKEEEGGIBGEEDC",
                "CDEEGGGGEEEEEKEEGEEKEEEEEGGGGEEDC",
                "CDEEEEEEEEEEEEEEGEEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEEEGKEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEEEEEEEEEEEEEEEEEEDC",
                "CDEEEEEEEEEEEEEEEEEEEEEEEEEEEEEDC",
                "BDEEEEEEEEEEEEGGGGGEEEEEEEEEEEEDB",
                "ADEEEEEEEEEEEGGIBIGGEEEEEEEEEEEDA",
                "ADEDDDDEEEEEEGIIJIIGEEEEEEDDDDEDA",
                "ADDDFFDEEEEEEGBIDIBGEEEEEEDFFDDDA",
                "AAAAIFDEEEEEEGGGGGGGEEEEEEDFBAAAC",
                "....ADDEEEEEEEEEEEEEEEEEEEDDA....",
                "....BDEEEEEEEEEEEEEEEEEEEEEDA....",
                "....ADDDDDDDDDDDDDDDDDDDDDDDA....",
                "....ACBCCCCCCCCBBBCCCCCCBAAAA....",
            }
        };

        public static readonly Prefab Room3 = new Prefab
        {
            Name = "Room3",
            CaptureX = 16,
            CaptureY = 72,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "Composite|SP Wall Plain",
                "SP Grate|SP Snake Grate",
                "SP Tile|Pit Viper",
                "SP Tile|",
                "SP Tile|SP Jar",
                "Composite|SP Wall Path",
                "SP Tile|SP Foliage",
                "SP Tile|Pit Snake",
                "SP Tile|SP Mound",
                "SP Tile|Greater Pit Snake",
            },
            Rows = new[]
            {
                "......AABAAA......",
                "....CBADEFGHAC....",
                "...AAFFFEFFFGAC...",
                "..AAFFFFFFIFFFAC..",
                ".ABFFFDEJIFFFFFAA.",
                ".AFIFFJFKFFFFFFFC.",
                "AAFEFJKFKFFFFFFFAA",
                "AFFEFFFDEFFFFFFFFA",
                "AFFFFFFJLFFFFFFFFB",
                "AFFFFEFFFFFFFJFFFC",
                "AFFFFFEFFFFFFFFIFA",
                "AAFFFDFFFFFFFFFFCA",
                ".AFFFFFKFFFFFFFFC.",
                ".ACFFFFFFFFFFFFCA.",
                "..AAFFFFFFFFFFBA..",
                "...AAFFFFFFGFAA...",
                "....AACFFFFABA....",
                "......AAAAAA......",
            }
        };

        public static readonly Prefab Room4 = new Prefab
        {
            Name = "Room4",
            CaptureX = 66,
            CaptureY = 82,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "SP Tile|",
                "SP Tile|Yellow Python",
                "SP Tile|SP Jar",
                "SP Tile|SP Foliage",
                "SP Tile|Pit Viper",
                "Composite|SP Wall Plain",
                "SP Tile|SP Mound",
                "SP Grate|SP Snake Grate",
                "SP Tile|Pit Snake",
                "SP Tile|Brown Python",
                "SP Tile|SP Bust",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAABB",
                "ACCCDCCCCCCCCCECCA",
                "ACCCCCCCCCCCCCCCCA",
                "ACCCCCCCCCCCCCCCCA",
                "ACCCCFCCCCCCCCCCCA",
                "ACCCCCCCCCCCCCCGCA",
                "HCCCCCCCCCCCDCCCCH",
                "ACFCCCCCCCCCCCCCCH",
                "ACCCCCCICCCCCJCCCA",
                "BCCCCCCCCCCCCCCCCA",
                "BCCCCCCIGCCICCCCDB",
                "ACJCCKCCCICCELCKCA",
                "ACCCCCCCCCCCCDCCCA",
                "ACCMKCCCCCCCCCCCCA",
                "ACCCCCCCCCCCCKCCCA",
                "ACCCCCCCCCCCCCCCCH",
                "ACFCCCFCCCCCECCCCA",
                "AAAAAAAAAAAAAAAAHB",
            }
        };

        public static readonly Prefab Room5 = new Prefab
        {
            Name = "Room5",
            CaptureX = 52,
            CaptureY = 88,
            SpotX = 5,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Plain",
                "Composite|SP Wall Candles",
                "SP Tile|",
                "SP Tile|SP Jar",
                "SP Tile|Yellow Python",
                "SP Tile|SP Foliage",
                "SP Tile|Brown Python",
                "SP Tile|Fire Python",
                "SP Tile|SP Mound",
            },
            Rows = new[]
            {
                "ABAABCBAACB",
                "ADDEDDDDDDA",
                "BDDDDDFDDDA",
                "ADDDDDDDDDC",
                "ADDDDDFGDDB",
                "ADHDDHDGDDB",
                "BDDDDDDDDDA",
                "AIDDDDDDDDA",
                "AIGDDDDGDDA",
                "ADDDDJDDDDA",
                "AJDDDDGDFDA",
                "ADDDFDDDDDA",
                "ADDDDDDDDDA",
                "AABAAAAAAAA",
            }
        };

        public static readonly Prefab Room6 = new Prefab
        {
            Name = "Room6",
            CaptureX = 11,
            CaptureY = 89,
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "Composite|SP Wall Plain",
                "SP Tile|SP Jar",
                "SP Tile|",
                "SP Grate|SP Snake Grate",
                "SP Tile|Pit Viper",
                "SP Tile|Pit Snake",
                "SP Tile|SP Foliage",
                "SP Tile|Greater Pit Snake",
                "SP Tile|SP Mound",
                "Composite|SP Wall End",
            },
            Rows = new[]
            {
                ".....AABAA.....",
                "...CAADEECCA...",
                "..AADEFEEEDCA..",
                ".ABDGEEEEEEEAB.",
                ".AEFHEEEEGEEEC.",
                "AAEEEEEGEEIGEAB",
                "AEEEEIEJEEEEEEC",
                "CEEEEEEEEEEEEEB",
                "ADEEGEEEEEEEEKC",
                "CAEEEEGIGEEEELA",
                ".AEEEEEEEEEEEB.",
                ".ABEEEEEEEEEAB.",
                "..AAIEEEEEIBA..",
                "...AAAFEFAAA...",
                ".....AAAAA.....",
            }
        };

        public static readonly Prefab Room7 = new Prefab
        {
            Name = "Room7",
            CaptureX = 29,
            CaptureY = 91,
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Plain",
                "SP Tile|SP Jar",
                "SP Tile|",
                "Composite|SP Wall Candles",
                "SP Tile|SP Foliage",
                "SP Tile|Yellow Python",
                "SP Tile|Brown Python",
                "SP Tile|SP Mound",
            },
            Rows = new[]
            {
                "........AAABA........",
                ".....AAAACDDAAAE.....",
                "....AADDDDDDDDDAA....",
                "...EBDDDDDDDDDDDAA...",
                "..AADDDDDDDDDDDDDAB..",
                ".AACDDDDFDFDDDDDDDAA.",
                ".ADDDDDDGDDDDDDDDDDA.",
                ".BDDDHDGDDDDDDDDDDDE.",
                "AADDDDDDDDDDDIDDDDDBA",
                "ADDDDDDDDDDCDDDFDDDDA",
                "ADDDDDFDDDDDDDDDDFDDA",
                "ADDDDDDDDDDDDDDDDDDDB",
                "EADDDDDDDDDDDDDDDDDAA",
                ".ADDDDDDDDDDDDDDDDDB.",
                ".BIDDDDDDDDDDDDDDDDA.",
                ".AADDDDDDDDDDDDDDDAA.",
                "..AADDDDDDDDDDDDDAB..",
                "...AADDHDDDDDDDDBA...",
                "....BADDDDDDDDDAA....",
                ".....AAABDFDABAE.....",
                "........AEABA........",
            }
        };

        public static readonly Prefab Room8 = new Prefab
        {
            Name = "Room8",
            CaptureX = 70,
            CaptureY = 103,
            SpotX = 8,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Plain",
                "Composite|SP Wall Candles",
                "SP Tile|",
                "SP Tile|Fire Python",
                "SP Tile|SP Jar",
                "SP Tile|SP Mound",
                "SP Tile|Pit Snake",
                "SP Grate|SP Snake Grate",
                "SP Tile|Yellow Python",
                "SP Tile|SP Foliage",
                "SP Tile|Pit Viper",
            },
            Rows = new[]
            {
                "AAAAABCAAAAAAAAAA",
                "ADDDEDFEGDDDDDDFC",
                "CDDDDDDDDHDDDDDDA",
                "ADDDDDDDDHDDDDDDA",
                "ADDDDDDDDDDDDIDDA",
                "ADJDDDDDGDDDDDDKA",
                "BDDGDDDDDDDDDLDDA",
                "AHDDDDDDDDDDDDDDA",
                "ADGDDDDDDDDDIDDDA",
                "CDDDDDDDDDDDDDDDA",
                "ADFDFDDDDDFDDKDDA",
                "AACACAAAACAABAAAA",
            }
        };

        public static readonly Prefab Room9 = new Prefab
        {
            Name = "Room9",
            CaptureX = 90,
            CaptureY = 106,
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|SP Wall Plain",
                "Composite|SP Wall Decor",
                "Composite|SP Wall Candles",
                "SP Tile|",
                "SP Tile|Fire Python",
                "SP Tile|SP Jar",
                "SP Tile|SP Foliage",
                "SP Tile|SP Mound",
                "SP Tile|Brown Python",
                "SP Grate|SP Snake Grate",
                "SP Tile|Yellow Python",
                "SP Tile|SP Bust",
                "SP Tile|Pit Snake",
                "SP Tile|Pit Viper",
            },
            Rows = new[]
            {
                "ABBBCBBBBBABCB",
                "CDEFDFFDDDDDDB",
                "BDDDGDDDDDDDDB",
                "CDFDDDDDDDDDHC",
                "BDDDDIDHDDDDDA",
                "AHDDDDJDDDDDDB",
                "BDKJDDDDDDDDDA",
                "BDDDDDLDDDDDDB",
                "BDDDDDDDDDDDDB",
                "ADDDDDDDDHDDDB",
                "BDKDDDDDDDDDDB",
                "BDMDMDDNDDDDDB",
                "ADDDDMDDDGDDGB",
                "BBBBBBBCABBBCC",
            }
        };

        public static readonly Prefab[] Rooms = { Room1, Room2, Room3, Room4, Room5, Room6, Room7, Room8, Room9 };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
