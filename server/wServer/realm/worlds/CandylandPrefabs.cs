namespace wServer.realm.worlds
{
    public static class CandylandPrefabs
    {
        public sealed class Prefab
        {
            public string Name;
            public int CaptureX, CaptureY;
            public int SpotX = -1, SpotY = -1;
            public string[] Cells;
            public string[] Rows;
            public string[] Doors;
            public string[] Spots;
            public string[] Butterflies;

            public int Width { get { return Rows[0].Length; } }
            public int Height { get { return Rows.Length; } }
            public string Cell(int x, int y) { return Cells[Alphabet.IndexOf(Rows[y][x])]; }
            public bool Floor(int x, int y) { return Rows[y][x] != '.'; }
        }

        private const string Alphabet = ".ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+-*/=<>()[]{}:;,!?@#$%^&_~";

        public static readonly Prefab Spawn = new Prefab
        {
            Name = "Spawn",
            CaptureX = 54,
            CaptureY = 112,
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Cobble|",
                "Candy Grahm Cracker|",
                "Candy Grahm Cracker|Candy Choc Column Whole",
                "Candy Grahm Cracker|Candy Choc Column Broken",
            },
            Rows = new[]
            {
                "..AAAAAAAAAAAA...",
                ".AAABAABBBAAAAAA.",
                "AAAAAABBABBBAAAA.",
                "AAACCCCCCCCCCAAA.",
                "AABCDCCCCCCDCBAA.",
                "AAACCCCCCCCCCAAAA",
                "AABCCCBBBBCCCBAAA",
                "AAACCCBBBBCCCBAAA",
                "ABBCCCBBBBCCCBBA.",
                "ABBCCCBBBBCCCAAA.",
                "AABCCCCCCCCCCABA.",
                "AABCDCCCCCCECBAA.",
                "AAACCCCCCCCCCAAA.",
                "AAAAAABBBBBBAAAA.",
                ".AAAABAAABAAAAA..",
                "..AAAAAAAAAAAA...",
                ".....AAAAAA......",
                ".....AAAAAA......",
                "........AAA......",
            },
            Doors = new[] { "S,5,17,10,18,Lobe", "E,15,1,16,7,Pond" },
            Spots = new string[] {  },
            Butterflies = new string[] {  },
        };

        public static readonly Prefab Lobe = new Prefab
        {
            Name = "Lobe",
            CaptureX = 55,
            CaptureY = 130,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Grass|Candy Ground Flowers",
            },
            Rows = new[]
            {
                "....AAA....",
                "..AAAAAAAA.",
                ".AAAAAAAAA.",
                ".BAAAAAAAA.",
                "AAAAAAAAAAA",
                "AAAAAAAAAAA",
                "BAAAABABAAA",
                ".BAAAAAAAA.",
                ".ABAAAAAAA.",
                "..AAAAAAA..",
                "....AAA....",
            },
            Doors = new[] { "N,4,0,9,1,Spawn" },
            Spots = new string[] { "6,2" },
            Butterflies = new string[] { "1.25,2.00", "2.75,4.00", "8.75,1.50" },
        };

        public static readonly Prefab Pond = new Prefab
        {
            Name = "Pond",
            CaptureX = 70,
            CaptureY = 105,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Grass|Candy Ground Flowers",
                "Candy Beach|",
                "Candy Water|",
            },
            Rows = new[]
            {
                ".........AABAAAAAAA............",
                "......ABAAAAAABABAAAAAA........",
                "....AAAAAABBAAABBBAABBAA.......",
                "....BAABAAAABBBABBABAAAAAA.....",
                "...AAAAABBBAAAAABBBABBBBAAAA...",
                "..AABBBBAAAAAAAAAAAAAABBBABAA..",
                "..AABABBAAACCCCCCCAAAAAAABBAAA.",
                "..AAABBAACCCCCCCCCCCCCAABABBBA.",
                "AAAAAABACCCCCDDDCCCCCCCAAAAABA.",
                "AAAAABAACCCDDDDDDDDDCCCCABAABA.",
                "AAABAAACCCCDDDDDDDDDDCCCAAAABAA",
                "AABABBACCCDDDDDDDDDDDDCCCABAAAA",
                ".AABBBACCCDDDDDDDDDDDDCCCAABBBA",
                ".AABABACCCDDDDDDDDDDDDCCCABABAA",
                ".ABBABACCCDDDDDDDDDDDDCCCAABABB",
                ".ABABAAACCCDDDDDDDDDDDCCCAAABAA",
                ".AAABABACCCDDDDDDDDDDCCCCAAAAA.",
                "..AAABAAACCCCDDDDDDDCCCCAAABAA.",
                "..AABBAAACCCCCCCCCCCCCCABAAAAAA",
                "...AAABBBAACCCCCCCCCCCAAAAAAAAA",
                "....ABABAABAAAACCCCAAAAABAABAAA",
                ".....AABBBABBBAAAAAAABABBAABAAA",
                "......AAAAAABBBAABBAAABAAAAAAAA",
                ".........AAABBBBBAABBABABAAAAAA",
                "...........AAAAAAAABBAAAAAAAAAA",
                "................BAAAAABA.......",
            },
            Doors = new[] { "W,0,8,1,14,Spawn", "E,30,18,30,24,Wafer" },
            Spots = new string[] { "23,8" },
            Butterflies = new string[] { "3.25,7.50", "4.50,17.50", "5.75,16.00", "9.25,23.50", "13.25,3.75", "18.50,1.25", "19.00,23.25", "25.50,7.75", "26.00,13.25", "26.00,20.25", "29.50,17.00", "30.75,11.25" },
        };

        public static readonly Prefab Wafer = new Prefab
        {
            Name = "Wafer",
            CaptureX = 101,
            CaptureY = 114,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Grass|Candy Happy Flower 1",
                "Candy Grahm Cracker|",
                "Candy Grahm Cracker|Candy Choc Column Broken",
                "Candy Grahm Cracker|Candy Choc Column Whole",
            },
            Rows = new[]
            {
                "..........AAAAAAAAAA...........",
                "......AAAAAAAAAAAAAAAAAAA......",
                "....AAAABAAAAABAABAAAAAAAA.....",
                "..AAAAAAAAAAAAAAAAAAABAABAAA...",
                "..AAAAAAAAABAAAAABAAAAAAAAAA...",
                ".AAAAAAAAAAAAAAAAAAAAAAAAAAAA..",
                ".AABAACDCCCCECCCCECCCCECAAAAA..",
                ".AAAABCCCCCCCCCCCCCCCCCCAAAAA..",
                ".AAAAACCCCCCCCCCCCCCCCCCAAAAA..",
                "AAAAAACCCCCCCCCCCCCCCCCCAABAAA.",
                "AAAAAACCCCCCCCCCCCCCCCCCAAAAAA.",
                "AAAABACCCCCCCCCCCCCCCCECAAAAAA.",
                "AAAAAACCCCCCCCCCCCCCCCCCAAAABA.",
                "AAAAAACCCCCCCCCCCCCCCCCCAAAAAA.",
                "AAAAAACCCCCCCCCCCCCCCCCCAAAAAA.",
                "AAAAAAAAAAAAAAACCCCCCCCCAAAABA.",
                "....AABAABAAABACCCCCCCDCAAAAAA.",
                ".....AAAAAAAAAACCCCCCCCCAABAAA.",
                "........AAABAAACCCCCCCCCAAAAAAA",
                ".........AAAAAACCCCCCCCCAAABAAA",
                "...........AAAACCCCCCCCCAAAAAA.",
                "...........AABACCCCCCCECAAAAAA.",
                "............AAACCCCCCCCCABAAA..",
                "............AAAABAAAABAAAAA....",
                ".............AAAAAAAAAAAAAA....",
                "...............AAAABAAAA.......",
            },
            Doors = new[] { "W,0,9,0,15,Pond", "E,28,18,30,22,Small" },
            Spots = new string[] { "8,10", "19,18" },
            Butterflies = new string[] { "2.75,8.75", "4.00,11.00", "6.00,12.00", "11.25,19.50", "12.50,21.00", "13.75,19.00", "19.00,2.75", "20.00,2.75", "22.00,2.25", "26.75,14.50", "29.00,12.75", "29.50,12.00" },
        };

        public static readonly Prefab Small = new Prefab
        {
            Name = "Small",
            CaptureX = 130,
            CaptureY = 128,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Grass|Candy Ground Flowers",
            },
            Rows = new[]
            {
                "......AABAAAAABAAA.....",
                "...AAAAAAAABABABBBAAA..",
                "...AABABBBAABBABAABAB..",
                "...AABBBBBBABABBBABBB..",
                "..AABAABABAABBBABBBAAA.",
                "..AABBAABABBBABABBABBA.",
                ".ABBAAABABAABABABBABBA.",
                ".ABAABBBABBBABBAAABBBAA",
                "AABABAAAABAAABABABBABAA",
                "..ABAAAABABBABABABABAAA",
                "..ABBAABAABAAAAABAABBAA",
                "..ABAABAABABABBBABBBAB.",
                "..AABAAAABBAAABBABAABA.",
                "..AABAABABABBABABABBAA.",
                "..AABBBBABAAAAAABBBBAA.",
                "...AABBBABBBABBBABABA..",
                "...AABBABBBAABBBBABBA..",
                "...AAAAABAABBBBAAAAAA..",
                "......AAABAAAAAAAA.....",
            },
            Doors = new[] { "W,0,4,2,8,Wafer", "E,22,7,22,10,Hub" },
            Spots = new string[] { "8,6", "13,12" },
            Butterflies = new string[] { "6.50,12.75", "9.75,5.50", "10.75,9.25", "11.50,13.75", "15.50,0.25", "15.50,7.00" },
        };

        public static readonly Prefab Hub = new Prefab
        {
            Name = "Hub",
            CaptureX = 153,
            CaptureY = 117,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Rock Ground|",
                "Candy Grass|Candy Doughnut Sm Flat Straw",
                "Candy Grass|Candy Doughnut Sm Flat Choc",
                "Candy Rock Ground|Candy Doughnut Sm Flat Choc",
                "Candy Rock Ground|Candy Doughnut Sm Flat Straw",
                "Candy Beach|",
                "Candy Water|",
            },
            Rows = new[]
            {
                "......................A..............",
                ".......AAAAAAAAAAA....AA.............",
                ".....AAAAAAAAAAAAAAA..AAA............",
                "...AAAABAAAAABAAAAAAAAAAAA...........",
                "..AAAAAAAAABBAAAAAAAAAAAAA...........",
                "..AAACAABBBBBBABAAAAAAAAAA...........",
                "..AAAABABBBBBBBBAABAAAAAAA...........",
                ".AAABBBAABBBBBBBBBAAADAAAAAA.........",
                ".AAAABBBBBBBBEBBBBBAAAAAAAAAAA.......",
                ".AAABAABBABBBBBBBBAABAAAAAAAAAA......",
                ".AAAAABBBBBBBBBBBBBAAAAAAAAAAAAA.....",
                ".AAAAABBBBBBBBBBBBBBBABBBAACAAAAA....",
                "AAAAABBBEBBBBBBBBFBBBBBBAAAABBAAA....",
                "AAAABBBBBBBEBBBBBBBBBABBAABBBBBAAA...",
                "AACABBBBBBBBBBBBBBBBBBBAABBABBBAAAA..",
                "AAAABBBBBBBBBBBBBBBBBFBBBBBBBBBBBAA..",
                "AAAABBBBBBGGGGGGBBBBBBBBBBBBBBBBBAAA.",
                "AAABABBGGGGGGGGGGGGBBBBBBBBBBFBBAAAA.",
                "AAABBBBGGGHHHHHHGGGGBBGGGGBBBBBBABAA.",
                "ACABBBBGGHHHHHHHHGGGGGGGGGGGBBBABBAA.",
                "AAABBBGGHHHHHHHHHHGGGGHHHHGGGBBBBABAA",
                "AAABBBGGHHHHHHHHHHHHHHHHHHHGGBBBAAAAA",
                "AAABFBGGHHHHHHHHHHHHHHHHHHHHGGBBACAAA",
                "AAABBBGGHHHHHHHHHHHHHHHHHHHHGGBBAAAAA",
                ".AAABBBGGHHHHHHHHHHHHHHHHHHHGGBBBAAAA",
                ".AAABBBGGGHHHHHHHHHHHHHHHHHHGGBEBBAAA",
                "..AABBBBGGGHHHHHHHHHHHHHHHHGGBBBBBBAA",
                "..AAABBBBGGGGHHHHHHHHHHHHHGGGBBBBAAA.",
                "..AAABBBBBBGGGGGGHHHHGGGGGGGBBBBBEAA.",
                "...AAABBBBBBBBBGGGGGGGGGGGBBBBABBBA..",
                "...AAAAAABFBBBBBBGGGGBBBBBBBAAAAAAA..",
                "....AACAAAABBAABBBBBBBBBBBBAACAAA....",
                "....AAAAAAAAAAAAABBBBABBABAAAAA......",
                ".......AAAAAAAABAAAAAABBAAAAAA.......",
                "..........AAAAAAAAAAAAAAAAA..........",
                "..........AAAAAAAAAAAAAAAAA..........",
                ".............AA......................",
            },
            Doors = new[] { "W,0,18,0,21,Small", "S,10,35,14,36,Boss", "N,22,0,25,3,Big" },
            Spots = new string[] { "13,11", "26,22", "8,25", "28,26" },
            Butterflies = new string[] { "6.25,25.50", "10.00,7.25", "14.00,32.25", "15.25,12.50", "18.00,5.00", "18.25,35.00", "19.75,35.25", "25.00,34.00", "25.75,13.00", "26.50,22.00", "28.00,32.25", "30.25,15.75" },
        };

        public static readonly Prefab Boss = new Prefab
        {
            Name = "Boss",
            CaptureX = 154,
            CaptureY = 153,
            SpotX = 14,
            SpotY = 14,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Cobble|",
                "Candy Grahm Cracker|",
                "Candy Grahm Cracker|Candy Straw Column Whole",
                "Candy Grahm Cracker|Candy Straw Column Broken",
            },
            Rows = new[]
            {
                ".........AAA..................",
                ".........AAAAAAAAAA...........",
                ".......AAAAABBAAABAAAA........",
                "....AAAAAAAABBAAAAAAAAAA......",
                "...AABBAABAAABBBABBAABBAA.....",
                "..AAABBABBABBBABBBBABBBAAA....",
                "..AABAAABBABBABBBBABBBBBAAA...",
                "..AAAACCCCCCCCCCCCCCCCBAAAA...",
                ".AAAABCDCCCCCCCCCCCCECBBAAA...",
                ".AABBBCCCCCCCCCCCCCCCCAAAAAA..",
                ".AAABBCCCCCCCCCCCCCCCCAAABAA..",
                ".AABBBCCCCCCCCCCCCCCCCABBBAA..",
                ".AABABCCCCCCCCCCCCCCCCBBAAAA..",
                "AAAAABCCCCCCCCCCCCCCCCBBBBAA..",
                "AAAAABCCCCCCCCCCCCCCCCBBABAA..",
                "AAABBBCCCCCCCCCCCCCCCCAABAAA..",
                "AAABBBCCCCCCCCCCCCCCCCABBABA..",
                "AAABBACCCCCCCCCCCCCCCCBBABBA..",
                "AAAAABCCCCCCCCCCCCCCCCBAABBA..",
                "ABBAAACCCCCCCCCCCCCCCCBBAAAA..",
                "ABBABBCCCCCCCCCCCCCCCCAAAAAAAA",
                "AABAABCDCCCCCCCCCCCCDCBAAAAAA.",
                ".AAAAACCCCCCCCCCCCCCCCAAAAAA..",
                ".AABAAAAABBBBBBBBBBAAAAABBAA..",
                "..AAAAABBAABBAABBBAAABAABBAA..",
                "..AAAAABAAAAAAABBAAAAAAAAAA...",
                "....AAAAAAAAABAAAAAAAAAA......",
                "........AAAAAAAAAAAAA.........",
            },
            Doors = new[] { "N,9,0,13,1,Hub", "E,26,20,29,25,End" },
            Spots = new string[] {  },
            Butterflies = new string[] {  },
        };

        public static readonly Prefab Big = new Prefab
        {
            Name = "Big",
            CaptureX = 172,
            CaptureY = 72,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
                "Candy Beach|",
                "Candy Water|",
                "Candy Rock Ground|",
                "Candy Grass|Candy Small Tree",
                "Candy Grass|Candy Jelly Bean",
                "Candy Cobble|",
            },
            Rows = new[]
            {
                "............AAAAAAAAAAA.......",
                "..........AAAAAAAAAAAAAAA.....",
                ".........AAAAAABBBBBBBAAAA....",
                "........AAAABBBBBCCCCBBBAAA...",
                "........AAABBBCCCCCCCCCBBAA...",
                ".......AAAABBCCCCCCCCCCCBBAA..",
                "......AAAABBCCCCCCCCCCCCBBAA..",
                "......AAAABCCCCCCCCCCCCCCBAA..",
                "......AAAABCCCCCCCCCCCCCCBBAA.",
                "......AAAABCCCCCCCCCCCCCCBBAA.",
                ".....AAAADBBCCCCCCCCCCCCCBBAA.",
                ".....AEAADBBCCCCCCCCCCCCCBBAA.",
                ".....AAAADDBBCCCCCCCCCCCBBBAA.",
                "....AAAAADABBBBCCCCCCCCBBBDAA.",
                "....AAAEAAFDBBBBBBBBBBBBBDDDA.",
                "....AAAAAADDDBBBBBBBBBBBDDDDA.",
                "...AAAAAAADDDDDDBBBBBDDDDDDAA.",
                "...AEAAAAEAADDDDDDDDDDDDDDDAAA",
                "...AAAAAAAADDDDDDDDDGDDDDFAEAA",
                "...AAAAEAAADDDDDDDDDDDDDDDAAAA",
                "..AAAAAAAAADDDDDDGGGDDDDDAAAEA",
                "..AAAEAAAAAAADDDDGDGGDDDDAAAAA",
                "..AAAAAEAAAFAADDDDGGDDAAAADDAA",
                "..AAAAAADDAAAAADDDGGDDDDAADDAA",
                ".AAAAAAADAADDADDGDGDDDDDFAAAAA",
                ".AAAEAAAAAAADDDGGGDDDDDAAAEAAA",
                ".AADAAAAADADDDDGGGDDDAAAAAAAAA",
                ".AAAAAAAADDDDDDGGDDDDDAAAAAAAA",
                "AAEAAAAAFDADDDDDDDGDDDAAEAAAEA",
                "AAAAAEAADDDGGGDGGDDGGDAAAAAAAA",
                "AAAEAAAADDDGDGGGGGGDGDDFAAEAAA",
                "AAAAAAAAADDDGGGGGGDGDDDAAAAAAA",
                "AAAAAEADDDDGGGGGGGGGGDDAAAAAAA",
                "AEAAAAADDDDGGGDGGGGGGDDADAAAA.",
                "AAAADAADDDDDGDDGDGGGDDAAAEAAE.",
                "AAAAAEAAADDDGGGGGGDGGDDAAAAAA.",
                "AAEAAAAAAADGGDDDGGGGDDAAAAAA..",
                "AAAAAAAEAFDDDDDDDDDDDDDEAAAA..",
                ".AAAAADDAAADDDADDDDADFAAAAA...",
                ".AAEAADDDAAAAADADDAAAAAAAAA...",
                ".AAAAAAEAAAADAAAAAAAAAEAEA....",
                "..AAAAAAAEAAAAEAAAEAAAAAAA....",
                "...AAAAAAAAAAAAAAAAAEAAAA.....",
                "...AAAAAAAAAEAAAEAAAAAA.......",
                "...AAAA...AAAAAAAA.A..........",
                "....AAA.......................",
                ".....AA.......................",
                "......A.......................",
            },
            Doors = new[] { "S,3,44,6,47,Hub" },
            Spots = new string[] { "18,8", "14,35", "17,34", "16,22", "25,14" },
            Butterflies = new string[] { "2.50,33.75", "4.25,23.25", "5.50,24.75", "6.50,30.25", "6.75,16.75", "13.75,41.00", "17.25,43.75", "18.50,42.75", "25.75,27.00", "28.50,25.25", "29.00,26.50" },
        };

        public static readonly Prefab End = new Prefab
        {
            Name = "End",
            CaptureX = 181,
            CaptureY = 168,
            Cells = new[]
            {
                "|",
                "Candy Grass|",
            },
            Rows = new[]
            {
                "........AAAAA......",
                "......AAAAAAAAA....",
                ".....AAAAAAAAAAA...",
                "....AAAAAAAAAAAAA..",
                "...AAAAAAAAAAAAAAA.",
                "...AAAAAAAAAAAAAAA.",
                "..AAAAAAAAAAAAAAAAA",
                ".AAAAAAAAAAAAAAAAAA",
                ".AAAAAAAAAAAAAAAAAA",
                ".AAAAAAAAAAAAAAAAAA",
                "AAAAAAAAAAAAAAAAAAA",
                "...AAAAAAAAAAAAAAA.",
                "...AAAAAAAAAAAAAAA.",
                "....AAAAAAAAAAAAA..",
                ".....AAAAAAAAAAA...",
                "......AAAAAAAAA....",
                "........AAAAA......",
            },
            Doors = new[] { "W,0,5,3,10,Boss" },
            Spots = new string[] { "10,9" },
            Butterflies = new string[] {  },
        };

        public static readonly Prefab[] All = { Spawn, Lobe, Pond, Wafer, Small, Hub, Boss, Big, End };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
