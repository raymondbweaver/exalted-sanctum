using System.Collections.Generic;

namespace wServer.realm.worlds
{
    public static class LostHallsPrefabs
    {
        public const int Pitch = 26, Size = 19, Door = 6, Lanes = 7;

        public static readonly string[] RingWalls = { "LH Main Wall", "LH Vine Wall", "LH Cracked Wall", "LH Unlit Candle Wall", "LH Face Wall 2", "LH Void Wall", "LH Water Wall", "LH Face Wall 1", "LH Lit Candle Wall 1", "LH Lit Candle Wall 2" };
        public static readonly int[] RingWeights = { 1092, 130, 117, 42, 39, 35, 32, 29, 28, 25 };
        public static readonly Dictionary<string, int> GroupWeights = new Dictionary<string, int> { { "Crusade", 7 }, { "Oryx", 8 }, { "Golem", 8 }, { "Grotto", 18 } };
        public static readonly Dictionary<string, string[]> Groups = new Dictionary<string, string[]>
        {
            { "Crusade", new[] { "LH Commander of the Crusade@2,5;LH Crusade Soldier@7,7;LH Crusade Soldier@6,11;LH Crusade Soldier@7,10;LH Crusade Soldier@9,7;LH Crusade Soldier@7,7;LH Crusade Soldier@5,12;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,5;LH Crusade Shipwright@2,2;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,3;LH Crusade Shipwright@2,4;LH Crusade Explorer@2,5;LH Crusade Explorer@3,9;LH Crusade Explorer@4,6", "LH Commander of the Crusade@13,2;LH Crusade Soldier@16,6;LH Crusade Soldier@12,5;LH Crusade Soldier@16,2;LH Crusade Soldier@16,5;LH Crusade Soldier@16,6;LH Crusade Soldier@15,3;LH Crusade Shipwright@16,6;LH Crusade Shipwright@16,5;LH Crusade Shipwright@16,5;LH Crusade Shipwright@16,6;LH Crusade Shipwright@16,5;LH Crusade Shipwright@15,6;LH Crusade Explorer@14,2;LH Crusade Explorer@14,4;LH Crusade Explorer@15,4" } },
            { "Oryx", new[] { "LH Champion of Oryx@9,9;LH Oryx Swordsman@11,12;LH Oryx Swordsman@5,10;LH Oryx Swordsman@6,7;LH Oryx Armorbearer@4,13;LH Oryx Armorbearer@11,16;LH Oryx Armorbearer@3,13;LH Oryx Armorbearer@2,9;LH Oryx Armorbearer@2,8;LH Oryx Armorbearer@6,15;LH Oryx Admiral@10,15", "LH Champion of Oryx@10,9;LH Oryx Swordsman@10,13;LH Oryx Swordsman@13,10;LH Oryx Swordsman@13,10;LH Oryx Armorbearer@15,13;LH Oryx Armorbearer@11,15;LH Oryx Armorbearer@14,14;LH Oryx Armorbearer@12,15;LH Oryx Armorbearer@10,15;LH Oryx Armorbearer@16,8;LH Oryx Admiral@16,9", "LH Champion of Oryx@10,8;LH Oryx Swordsman@6,11;LH Oryx Swordsman@9,12;LH Oryx Swordsman@6,11;LH Oryx Armorbearer@3,10;LH Oryx Armorbearer@3,8;LH Oryx Armorbearer@2,8;LH Oryx Armorbearer@15,13;LH Oryx Armorbearer@6,15;LH Oryx Armorbearer@3,12;LH Oryx Admiral@9,15", "LH Champion of Oryx@10,9;LH Oryx Swordsman@11,12;LH Oryx Swordsman@13,10;LH Oryx Swordsman@11,12;LH Oryx Armorbearer@15,14;LH Oryx Armorbearer@11,15;LH Oryx Armorbearer@12,15;LH Oryx Armorbearer@16,8;LH Oryx Armorbearer@16,11;LH Oryx Armorbearer@15,13;LH Oryx Admiral@16,6" } },
            { "Golem", new[] { "LH Tormented Golem@2,9;LH Golem of Fear@13,8;LH Golem of Fear@7,12;LH Golem of Fear@6,6;LH Golem of Anger@16,8;LH Golem of Anger@4,14;LH Golem of Anger@5,2;LH Golem of Sorrow@14,13;LH Golem of Sorrow@4,15;LH Golem of Sorrow@6,6" } },
            { "Grotto", new[] { "LH Grotto Blob@9,9;LH Grotto Bat@2,13;LH Grotto Bat@2,5;LH Grotto Rat@10,8;LH Grotto Rat@7,14;LH Grotto Rat@2,8;LH Grotto Slime@13,12;LH Grotto Slime@14,10;LH Grotto Bat@3,9;LH Grotto Rat@7,4;LH Grotto Bat@3,8;LH Grotto Rat@15,13", "LH Grotto Rat@10,2;LH Grotto Blob@9,9;LH Grotto Bat@16,9;LH Grotto Rat@16,11;LH Grotto Rat@7,11;LH Grotto Slime@16,9;LH Grotto Slime@6,10;LH Grotto Bat@16,9;LH Grotto Rat@7,10;LH Grotto Rat@5,3;LH Grotto Bat@16,8", "LH Grotto Bat@16,8;LH Grotto Rat@16,11;LH Grotto Rat@8,11;LH Grotto Blob@9,9;LH Grotto Rat@16,9;LH Grotto Slime@8,7;LH Grotto Slime@6,3;LH Grotto Rat@8,9;LH Grotto Bat@16,8;LH Grotto Rat@10,7;LH Grotto Bat@16,8" } },
        };

        public static readonly Dictionary<string, string[]> Spots = new Dictionary<string, string[]>
        {
            { "Treasure1", new[] { "LH Agonized Titan@9,9", "LH Cult Portal Locked@9,3" } },
            { "Treasure2", new[] { "LH Agonized Titan@9,9", "LH Cult Portal Locked@9,3" } },
            { "Treasure3", new[] { "LH Agonized Titan@9,9", "LH Cult Portal Locked@9,3" } },
            { "Treasure4", new[] { "LH Agonized Titan@9,9", "LH Cult Portal Locked@9,3" } },
        };

        public static readonly string[] BossSpots = { "LH Marble Defender S@1,24", "LH Marble Defender S@1,8", "LH Marble Defender S@17,23", "LH Marble Defender S@17,14", "LH Marble Defender S@17,20", "LH Marble Defender S@17,19", "LH Marble Defender S@17,22", "LH Marble Defender S@17,12", "LH Marble Defender S@17,18", "LH Marble Defender S@17,15", "LH Marble Defender S@17,9", "LH Marble Defender S@17,10", "LH Marble Defender S@17,21", "LH Marble Defender S@17,11", "LH Marble Defender S@17,17", "LH Marble Defender S@17,13", "LH Marble Defender S@17,8", "LH Marble Defender S@17,24", "LH Marble Defender@17,16", "LH Marble Colossus@42,16" };
        public const int BossCellX = 0, BossCellY = 7;

        public static readonly RoomPrefab Room1 = new RoomPrefab
        {
            Name = "Room1",
            Capture = "lh1a",
            CaptureX = 80,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Water Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Void Wall",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "AABAAACCCCCCCADEEDA",
                "AFGGGGGGGGGGGGGGGHA",
                "BIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKA",
                "MIJJJJJJJJJJJJJJJKA",
                "AINJJJJJJJJJJJJJJKA",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJPJNJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "OIJJJJJJJJJJJJJJJKC",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "DQRRRRRRRRRRRRRRRSA",
                "AAAADACTCCCCCADBAAA",
            }
        };

        public static readonly RoomPrefab Room2 = new RoomPrefab
        {
            Name = "Room2",
            Capture = "lh1a",
            CaptureX = 106,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Water Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Cracked Wall",
                "LH Gem Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile|LH Remains",
                "Space|LH Face Wall 1",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|",
            },
            Rows = new[]
            {
                "AAABCADDDDDDDAEBAAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJMJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJNJJJJKD",
                "DIJJJJJJOJJJNJJJJKD",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKL",
                "PIJJJJJJJJJJJJJJJKQ",
                "LIJJJJJJJJJJJJJJJKA",
                "ARSSSSSSSSSSSSSSSTA",
                "ALALAAUUUUUUUABABBA",
            }
        };

        public static readonly RoomPrefab Room3 = new RoomPrefab
        {
            Name = "Room3",
            Capture = "lh1a",
            CaptureX = 132,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "Space|LH Vine Wall",
                "Space|",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile Bloody|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile L|LH Remains",
                "LH Main Tile|LH Remains",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABCAAADDDDDDDAEFAEC",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKLLLLLLLLLKLLLLMA",
                "AJLLKLLLLLLLLLLLLMN",
                "AJLLLLLLLLLLLLLLLMA",
                "AJLLKLLLLLKLLLLLLMA",
                "OJLLLLLKLLLLLLLLLMO",
                "OJLLLLLLLLLLLLLLLMO",
                "OJKLLLLLKLLLLLLLLMO",
                "OJLLLLLLLPLLLLLLLMO",
                "OQLLLLLLLLKLLLLLLMO",
                "OJLLLLLLLLLLRLLLLMO",
                "OJLLLLLLLLKLLLLLLMO",
                "AJLLLLLLKLLLLLLLLMA",
                "AJLLLLLLLLLLLLLLLMA",
                "NJLLLLLLLLLLLLLLLME",
                "AJLLLLLLLLLLLKLLLMA",
                "ASTTTTTTTTTTTTTTTUA",
                "EAAEAAOOOOOOOAEAAVW",
            }
        };

        public static readonly RoomPrefab Spawn1 = new RoomPrefab
        {
            Name = "Spawn1",
            Capture = "lh1a",
            CaptureX = 158,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Face Wall 1",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|",
                "Space|LH Water Wall",
                "Space|LH Face Wall 2",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Void Wall",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Lit Candle Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABBCBBDDDDDDDBEFGBB",
                "BHIIIIIIIIIIIIIIIJB",
                "BKLLLLLLLLLMLLLLLNB",
                "BKLLLLLLLLLLMLLLLNO",
                "BKLLLLLLLLLLLLLLLNB",
                "BKLLLLLLLLMLLLLLLNB",
                "DKLMLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "DKLLLLLLLLLLMLLLLND",
                "DKLLLLLLLLLLMLLLLND",
                "DKLLMLLLLLLLLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "BKLLLLLLLLLLLLLLLNB",
                "CKLLLLLLLLLLLLLLLNP",
                "GKLLLLLLLLLLLLLLLNC",
                "CKLLLLLLLLLLLLLLLNB",
                "BQRRRRRRRRRRRRRRRSB",
                "TGBBBBUUUUVUUBBCBGP",
            }
        };

        public static readonly RoomPrefab Room4 = new RoomPrefab
        {
            Name = "Room4",
            Capture = "lh1a",
            CaptureX = 158,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "Space|LH Unlit Candle Wall",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Cracked Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "Space|LH Face Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Water Wall",
                "Space|",
            },
            Rows = new[]
            {
                "ABCDCDEEEEEEEDDDDDF",
                "DGHHHHHHHHHHHHHHHIJ",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLNLLLLLLLLLLLLMJ",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLOLLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLPLLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "EKLLLLLLLLNLLLLLLME",
                "EKLLLLLLLLLLLLLLLME",
                "DKLLLLLLLLLLLLLLLMD",
                "AKLLLLLLLLLLLLLNLMD",
                "DKLLLLLLLLLLLLLLLMQ",
                "DKLLLLLLLLLLLLLLLMD",
                "DRSSSSSSSSSSSSSSSTD",
                "UDDQDDVVVVVVVDCADDD",
            }
        };

        public static readonly RoomPrefab Treasure1 = new RoomPrefab
        {
            Name = "Treasure1",
            Capture = "lh1a",
            CaptureX = 184,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Water Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Cracked Wall",
                "LH Main Tile L|",
                "LH Titan Tile|",
                "LH Main Tile R|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Void Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 1",
                "LH Hall Tile|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "AABBBBCCCCCCCBBBABB",
                "DEFFFFFFFFFFFFFFFGH",
                "BIJJJJJJJJJJJJJJJKH",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "CIJJJJJJJJJJJJJJJKC",
                "BIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKL",
                "MNOOOOOOOOOOOOOOOPB",
                "BABBQBRRRRRRRBBSBBD",
            }
        };

        public static readonly RoomPrefab Room5 = new RoomPrefab
        {
            Name = "Room5",
            Capture = "lh1a",
            CaptureX = 184,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile L|LH Remains",
                "Space|",
                "LH Main Tile Bloody|",
                "LH Gem Tile|",
                "Space|LH Vine Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 1",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABAACADDDDDDDAAEAFB",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKLF",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKOKKKKKKKKKKKLN",
                "NJKKKKKKKPKKKKKKKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "NJKKKKKKKKKKKKKOKLN",
                "NJKKKKKKKKKKKKKKKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "QJKKKKKKKKKKKOKKKLA",
                "QMKKKKKKKKKKKKKKOLQ",
                "AJKKKKKKKKKKOKKKKLQ",
                "CRSSSSSSSSSSSSSSSTU",
                "AAEVCADWDDDDDAAAXQA",
            }
        };

        public static readonly RoomPrefab Room6 = new RoomPrefab
        {
            Name = "Room6",
            Capture = "lh1a",
            CaptureX = 184,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "Space|LH Water Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile|LH Remains",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile B|LH Remains",
                "LH Main Tile BR|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABAAAACCCCCCCAADAAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIMIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "CHIIIIIIIIIIIIIIIJL",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIINIIIIIJA",
                "DHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "AOPPPPPPPPQPPPPPPRS",
                "TATAUALLLLLLLATABTU",
            }
        };

        public static readonly RoomPrefab Treasure2 = new RoomPrefab
        {
            Name = "Treasure2",
            Capture = "lh1b",
            CaptureX = 28,
            CaptureY = 67,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Titan Tile|",
                "LH Main Tile R|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "LH Hall Tile|",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABAAAACCCCCCCAAAAAA",
                "DEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJK",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJK",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJC",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJL",
                "AMNNNNNNNNNNNNNNNOL",
                "AABAAAPPPPPPPAAQLBQ",
            }
        };

        public static readonly RoomPrefab Room7 = new RoomPrefab
        {
            Name = "Room7",
            Capture = "lh1b",
            CaptureX = 28,
            CaptureY = 93,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Water Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Void Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Face Wall 1",
                "LH Main Tile|LH Remains",
                "LH Main Tile R|LH Remains",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile|LH Slime Goop",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile|LH Broken Pillar",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile B|LH Broken Pillar",
                "LH Main Tile BR|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABCDAAEEEEEEEAFAAGA",
                "AHIIIIIIIIIIIIIIIJA",
                "KLMMMNMMMMMMMMMMMOP",
                "CLNMNMMMMQMMMMMMMOA",
                "ALMMMMMMMMMMMMMMMOA",
                "ALMMMMMMMMMMMMMNMRA",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMNMMTMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMMMMMMMOS",
                "SLMMMMMMMMMNMMMMMOS",
                "ALMMMMMNMMMMMMMMMOA",
                "ALMMMMMUMMMMMMMMMOV",
                "ALMMMMMMMMNMMMMMMOG",
                "ALMMMMMMMMMMWMMMMOA",
                "PXYYYYYYYYYZYYYYYaA",
                "PAAACAEEEEbEEAAAAAA",
            }
        };

        public static readonly RoomPrefab Room8 = new RoomPrefab
        {
            Name = "Room8",
            Capture = "lh1b",
            CaptureX = 28,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Vine Wall",
                "Space|",
                "LH Main Tile R|LH Remains",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "LH Hall Tile Bloody|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Water Wall",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABAAAACCCCCCCAADEAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJKJJKJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "MIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "NIJJJJJJJJJJJJJJJLC",
                "NIJJJJJJJJJJJJJJJOC",
                "NIJJJJJJPJJJJJJJJLC",
                "NIJJJJJJJQJJJJJJJLR",
                "NIJJJJJJJJJJJJJJJLC",
                "NIJJJKJJJJJJJJJJJLC",
                "NIJJJJJJJJJJJJJJJLC",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "ASTTTTTTTTTTTTTTTUA",
                "AVAWAANNNNNNNAAAAAA",
            }
        };

        public static readonly RoomPrefab Room9 = new RoomPrefab
        {
            Name = "Room9",
            Capture = "lh1b",
            CaptureX = 54,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Water Wall",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Gem Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABBCBBDDDEDDDBBFBBB",
                "AGHHHHHHHHHHHHHHHIJ",
                "BKLLLLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMA",
                "BKLLLLLLLLLLLLLLLMB",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLNLLLLLLLMD",
                "DKLLLLOOLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "DKLLLLLLLLLLLLLLLMD",
                "BKLLOLLLLLLLLLLLLMB",
                "BKLLLLLLLLLLLLLLLMB",
                "AKLLLLLLLLLLLLLLLMF",
                "BKLLLLLOLLLLLLLLLMF",
                "FPQQQQQQQQQQQQQQQRB",
                "FSBBBBDDDDDDDBBBBBS",
            }
        };

        public static readonly RoomPrefab Room10 = new RoomPrefab
        {
            Name = "Room10",
            Capture = "lh1b",
            CaptureX = 54,
            CaptureY = 145,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Water Wall",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Vine Wall",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "Space|LH Face Wall 1",
                "Space|LH Cracked Wall",
                "LH Main Tile Bloody|",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|LH Remains",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
                "Space|",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABBBCBDDDDDDDBBBBBB",
                "EFGGGGGGGGGGGGGGGHB",
                "AIJJJJJJJJJJJJJJJKB",
                "LIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJMJJJJJJKD",
                "DIJJJJJJJNJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "DIJJJJJJJJJJJJJJJKD",
                "BIJJJJJMJJJJJJJJJKB",
                "OIJJJJJJJJJJJJJJJKP",
                "BIJJQJJJJJJJJJJJJKL",
                "LIJJJJJJJJJJJJJJJKR",
                "CSTUUUUUUUUUUUUUUVB",
                "BBBWBBXXXXXXXBBBBYB",
            }
        };

        public static readonly RoomPrefab Room11 = new RoomPrefab
        {
            Name = "Room11",
            Capture = "lh1b",
            CaptureX = 80,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "Space|LH Water Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 2",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile L|LH Remains",
                "LH Main Tile|LH Remains",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABAACADDEDDDDAAAFAA",
                "GHIIIIIIIIIIIIIIIJA",
                "KLMMMMMMMMMMMMMMMNO",
                "ALMMMMMMMMMMMMMMMNA",
                "PLMMMQMMMMMMMMMMMNG",
                "ALMMMMMMMMMQMMMMQNA",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMMMMMMMMMMQMMMMNR",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMMMMMMMSMMMMMMMNR",
                "DLMMMMMMMMMMMMMMMNR",
                "DLMQMMMMMMMMMQMMMNR",
                "DTMMMMMMMMMMMMMMMNR",
                "ALMMMUMMMQMMMMMMMNA",
                "ALMMMMMMMMMMMMMMQNA",
                "KLMMMMMMMMMMMMMMMNA",
                "ALMMMMMMMMMMMMMMMNA",
                "AVWWWWWWWWWWWWWWWXA",
                "ABAAOARRRRRRRAOAAAY",
            }
        };

        public static readonly RoomPrefab Room12 = new RoomPrefab
        {
            Name = "Room12",
            Capture = "lh1b",
            CaptureX = 80,
            CaptureY = 145,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|",
                "Space|LH Water Wall",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile|LH Remains",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Hall Tile Bloody|",
                "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "AABAAACCCCCCCADEAAA",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJLJJJJJJLKA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "MIJJJJJJJNJJJJJJJKM",
                "OIJJJJJJJJJJJJJJJKM",
                "MIJJJJJPJJJJJJJJJKM",
                "MIJJJJJJJJJJJJJJJKM",
                "AIJJJJPJJJJJJJJJJKA",
                "EIJJJJJJJJJJJJJJJKA",
                "QIJJJJJJJJJJJJJJJKR",
                "AIJJJJJJJJJJJJJJJKA",
                "ASTTTTTTTTTTTTTTTUA",
                "AAAARAMMMMMMMAAADER",
            }
        };

        public static readonly RoomPrefab Room13 = new RoomPrefab
        {
            Name = "Room13",
            Capture = "lh1b",
            CaptureX = 106,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Void Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Face Wall 1",
                "LH Main Tile L|LH Remains",
                "LH Main Tile|LH Broken Pillar",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile|LH Remains",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "AABCAADDDDDDDAAEAFC",
                "AGHHHHHHHHHHHHHHHIB",
                "AJKKLKKKKKKKKKKKKMA",
                "AJKKKKKKKKKKKKKKKMN",
                "EJKKKKKKKKKKKKKKKMA",
                "AOKKKKKKKKKKKKKKKMA",
                "DJKKKKKKKKPKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "DJKKKKKPKKKKKKKKKMQ",
                "DJKKKKKKKRKKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "DJKKSKKKKLKKKKKKKMQ",
                "DJKKKKKKKKKKKKKKKMQ",
                "AJKKKKKKKKKKKKKKKMA",
                "CJKKKKKKKKKKLKKKKMA",
                "TOKKKKKKKKKKKKKKKMA",
                "AJLKKKKKKLKKKKKKKMA",
                "AUVVVVVVVVVVVVVVVWA",
                "AAAAAAQQQQQQQAAFAAA",
            }
        };

        public static readonly RoomPrefab Room14 = new RoomPrefab
        {
            Name = "Room14",
            Capture = "lh1b",
            CaptureX = 106,
            CaptureY = 145,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile|LH Slime Goop",
                "LH Main Tile|LH Remains",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile|LH Halls Eye",
                "Space|LH Face Wall 2",
                "LH Main Tile R|LH Slime Goop",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABCCBBDDDDDDDBBBBBE",
                "FGHHHHHHHHHHHHHHHIB",
                "BJKKKKKKKKKKKKKKKLB",
                "AJMKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKKNLB",
                "DJKKKKKKOKKKOKKKKLP",
                "DJKKKKKKKKKOKKKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "DJKKKKKKKQKKKKKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "DJKKKKKKKKKKKMKKKLP",
                "DJKKKKKKKKKKKKKKKLP",
                "BJKKKKKKKRKKKKKKKLB",
                "SJKKKKKKKKKKKKKKKLB",
                "EJKKKKKKKKKKOKKKKLC",
                "BJKKKOKKKKKKKKKKKTA",
                "BUVVVVVVVVVVVVVVVWA",
                "BABFBBPPPPPPPBBCCBB",
            }
        };

        public static readonly RoomPrefab Room15 = new RoomPrefab
        {
            Name = "Room15",
            Capture = "lh1b",
            CaptureX = 132,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile U|LH Marble Wall",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile|LH Marble Wall",
                "LH Main Tile R|",
                "Space|LH Void Wall",
                "LH Main Tile L|LH Marble Wall",
                "LH Main Tile|LH Remains",
                "Space|LH Lit Candle Wall 1",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile R|LH Marble Wall",
                "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABCBBCDDDDDDDCABCBC",
                "CEFFFFFFGFFFFFFFGHC",
                "CIJJJJJJJJJJJJKJJLM",
                "BNJKJJKJJJJOJJJJJLC",
                "PIJJJJJJJJJJJJKJJLM",
                "CIJJJJJKJKJKJJJJKLC",
                "QIJJKJJJJJJJJJJJJLQ",
                "QIJKJJJJJJKJKJJJJLQ",
                "QIJJJJJKJJJJJKJJJLQ",
                "QIJOJKJJJRJJJJJJJSQ",
                "QNJJJJJJJJJJJJJKJLQ",
                "QIJJKJJJJJJJKJJJJLQ",
                "QIJJJJJKJJJJJJJTJLQ",
                "CIJJJJJJJJKJJJJJJLC",
                "BIJJJJKJJJJJJKJKJLU",
                "BIJJJKJJJJKJJJJJJLU",
                "CIKJJJJJJJJJJJJJKLC",
                "PVWWWWWWWWWWWWWWWXC",
                "YCCCCCQQQQQQQCCCCCC",
            }
        };

        public static readonly RoomPrefab Spawn2 = new RoomPrefab
        {
            Name = "Spawn2",
            Capture = "lh1b",
            CaptureX = 132,
            CaptureY = 145,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|",
                "Space|LH Water Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABAAAACCCCCCCADAAEB",
                "AFGGGGGGGGGGGGGGGHA",
                "DIJJJJJJJJJKJJJJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJKJLA",
                "AIKJJJJJJJJJJJJJJLA",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJKJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "MIJJJJJJJJJJJJJJJLM",
                "AIJJJJJJJJJJJKJJJLA",
                "AIJJJJJJJJKJJJJJJLA",
                "AIJJJJJJJJJKJJJJJLA",
                "NIJJJKJJJJJJJJJJJLA",
                "BOPPPPPPPPPPPPPPPQD",
                "ADNNAACCCCCCCAAAAAA",
            }
        };

        public static readonly RoomPrefab Room16 = new RoomPrefab
        {
            Name = "Room16",
            Capture = "lh1b",
            CaptureX = 158,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Cracked Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Void Wall",
                "LH Hole Tile|",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile|LH Remains",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBAAAAAA",
                "CDEEEEEEEEEEEEEEEFG",
                "HIJKJJJJJJJJJJJJJLA",
                "MIJJNJJJJJJNJJNJJLA",
                "AIJJJJJNJJJJJKJJJLA",
                "AIJJJJJJJJJJJJKJJLA",
                "OIJNJJJJJJJNJJJJJLO",
                "OIJJJNJJJJJJJJNJJLO",
                "OIJJJJJJJJJJJJJJJLO",
                "OIJJJJJJJPJJNJJJJLO",
                "OIJJJNJJJJJJJJJJJLO",
                "OIJNJJJJJJJJJJJNJLO",
                "OIJKJJJJNJJJJJJJKLO",
                "AIJJJJJJJJJNJJJJJLA",
                "HIJNJNKJNJJJJJJJJLA",
                "AIJJJJJJJJJJJJJKQLA",
                "AIJJJJJJJJJJNJJJJLA",
                "ARSSSSSSSSSSSSSSSTU",
                "AHAAAABBBBBBBAUAAMH",
            }
        };

        public static readonly RoomPrefab Room17 = new RoomPrefab
        {
            Name = "Room17",
            Capture = "lh1b",
            CaptureX = 184,
            CaptureY = 119,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Main Wall",
                "Space|LH Face Wall 1",
                "Space|",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile|LH Marble Colossus Eye",
                "Space|LH Void Wall",
                "LH Main Tile R|LH Remains",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile Bloody|",
                "LH Hall Tile|",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "Space|LH Water Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile B|LH Remains",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABBBCBDDDDDDDBBBBEB",
                "FGHHHHHHHHHHHHHHHIE",
                "BJKKKKKKKKKKKKKKKLB",
                "BJKKKKKKKKKKKKKMKLN",
                "BJKKKKKKKKKKKKKKKOP",
                "BJKKKKKKKKKQKKKKKLB",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKSKKKKKKKLR",
                "RJKKKKKKKTKKKKKKKLR",
                "RJKKKQQQKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "RJKKKKKKKKKKKKKKKLR",
                "BJKKKKKKKKKKKKKKKLB",
                "FJKKKKKKKKKKKKKKKLB",
                "UJKMKKKKQKKKKKKKKLE",
                "EJKKKKKKKKKKQKQKKLE",
                "CVWWWWWWWWWWXWWWWYB",
                "BEBNBBDDDDDDDBEBBBF",
            }
        };

        public static readonly RoomPrefab Room18 = new RoomPrefab
        {
            Name = "Room18",
            Capture = "lh1c",
            CaptureX = 28,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Water Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Hole Tile UL|",
                "LH Hole Tile U|",
                "LH Hole Tile UR|",
                "LH Main Tile|LH Remains",
                "LH Hole Tile L|",
                "LH Hole Tile C|",
                "LH Hole Tile R|",
                "LH Gem Tile|",
                "LH Hole Tile BL|",
                "LH Hole Tile B|",
                "LH Hole Tile BR|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABAACADDDDDDDAEFAFA",
                "AGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKMLA",
                "AJKKKKKKKKKKKKMKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "NJKOPQKKKKKRKOPQKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKVKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKSTUKKKKKKKSTUKLN",
                "NJKWXYKKKKKKKWXYKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "BZaaaaaaaaaaaaaaabA",
                "AAAAEADDDDDDDABAAAc",
            }
        };

        public static readonly RoomPrefab Room19 = new RoomPrefab
        {
            Name = "Room19",
            Capture = "lh1c",
            CaptureX = 28,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 2",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile Bloody|",
                "Space|LH Water Wall",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABACAADDDDDDDAAAAEE",
                "AFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJMJJKN",
                "AIJJJJJJJJJJJJJJJKA",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJMMJJJMJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJPJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "OIJJJJJJJJJJJJJJJKD",
                "AIJJJMJJJJJJJJJJJKA",
                "CIJJJJJJJJJJJJJJJKC",
                "AIJJJJJJJJJJJJJJJKA",
                "EIMJMJJMJJJJJJJJJKE",
                "AQRRRRRRRRRRRRRRRSA",
                "EEAANADDDDDDDAAETAA",
            }
        };

        public static readonly RoomPrefab Room20 = new RoomPrefab
        {
            Name = "Room20",
            Capture = "lh1c",
            CaptureX = 28,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 2",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Void Wall",
                "Space|LH Face Wall 1",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|",
                "LH Gem Tile|",
                "Space|LH Water Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABCDDDEEEEEEEDADDDB",
                "DFGGGGGGGGGGGGGGGHI",
                "JKLLMLLLLLLLLLLLLNJ",
                "DKLMLLLLLLLLLLLLLNA",
                "DKLLLLLLLLLLLLLLLNJ",
                "DKLLLLLLLLLLLLLLLND",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLPLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "OKLLLLLLLLLLLLLLLNE",
                "DKLLLLLLLLLMLLLLLND",
                "DKLLLLLLLLLLLLLLLND",
                "BKLLLLLLLLLLLMLLLND",
                "QKLLLLLLLLLLLLMLLND",
                "DRSSSSSSSSSSSSSSSTD",
                "DDDDDDEEEEEEEDDDDDB",
            }
        };

        public static readonly RoomPrefab Room21 = new RoomPrefab
        {
            Name = "Room21",
            Capture = "lh1c",
            CaptureX = 28,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile U|LH Remains",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Face Wall 1",
                "Pure Evil|",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Gem Tile|",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile|LH Remains",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "AAABAACCCCDCCAAAEFA",
                "EGHHHHHHHIHHHHHHHJE",
                "EKLLLLLLLLLLLLLLLMB",
                "EKLLLLLLLLLLLLLLLMN",
                "AKLOLLLLLLLLLLLLLMA",
                "AKLLPLLPOOOLLLLLLMA",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLLLLLLLLLOLLLMC",
                "QKLLLLLLLRLLOLLLLMC",
                "QKLLLLLPLLLLLLLLLMC",
                "QKLLLLLLLLLLLLLLLMC",
                "QKLLLOLLLLLLLLLLLMC",
                "AKLLLOOLLLLLLOLLLMA",
                "SKLLLLLLLLLLOOLTLMA",
                "AKLLLLLLLLLLLLLPLMA",
                "FKLLLLLLLLLLLLLLLMU",
                "AVWWWWWWWWWWWWWWWXS",
                "AAFAAAQQQQQQQAAAAAU",
            }
        };

        public static readonly RoomPrefab Room22 = new RoomPrefab
        {
            Name = "Room22",
            Capture = "lh1c",
            CaptureX = 54,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Face Wall 2",
                "LH Gem Tile|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABABAACCCCCCCAADAAE",
                "DFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJKJJLA",
                "AIJJJJJJJJJJJJJJJLA",
                "AIJJJJJJJJJJJJJJJLM",
                "AIJJJKKJJJJJJJJJJLA",
                "CIJJJJJJJJJJJJJJJLC",
                "CIJJJJJJJJJJJJJJJLC",
                "CIJJJJJJJKJJJKJJJLC",
                "CIJJJJJJJNJJJJJJJLC",
                "CIKJJJJJJJJJJJJJJLC",
                "CIJJJJJJJJJJJJKJJLC",
                "CIJJJJJJJJJJJJJJJLC",
                "AIJJJKJJJJJJJJJJJLA",
                "AIJJJJJJJJJKJJJJJLA",
                "AIJJJJJKJJJJJJJJJLA",
                "EIJJJJJJKJJKJJJJJLA",
                "AOPPPPPPPPPPPPPPPQA",
                "AAAAAACCCCCCCAAARRA",
            }
        };

        public static readonly RoomPrefab Room23 = new RoomPrefab
        {
            Name = "Room23",
            Capture = "lh1c",
            CaptureX = 54,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Main Wall",
                "Space|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Cracked Wall",
                "LH Main Tile|LH Broken Pillar",
                "LH Hall Tile|",
                "LH Main Tile Bloody|",
                "LH Gem Tile|",
                "LH Main Tile|LH Halls Eye",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABCCCCDDDDDDDCCCCCC",
                "CEFFFFFFFFFFFFFFFGC",
                "CHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIIIJB",
                "KHIIIIIIIIIIIIIIIJC",
                "CHIILIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIINIIIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIOIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIIIIIIIIIJM",
                "MHIIIIIIIIIIIILIIJM",
                "CHIIINIIIPIIIIIIIJC",
                "QHIIIIIIIIIIIIIIIJC",
                "CHIIIIIIIIIIIIIINJC",
                "CHIIIIIIIIIIIIIIIJC",
                "RSTTTTTTTTTTTTTTTUC",
                "CQCCCCMMMMMMMCCKVCC",
            }
        };

        public static readonly RoomPrefab Room24 = new RoomPrefab
        {
            Name = "Room24",
            Capture = "lh1c",
            CaptureX = 80,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "LH Gem Tile|",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile Bloody|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABBBBBCCCCCCCBBBBDB",
                "BEFFFFFFFFFFFFFFFGB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJK",
                "LHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "NHIIIIIIIOIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "MHIIIIIIIIIIIIIIIJC",
                "BHIIIIIIIIIIIIIIIJB",
                "PHQIIIIIIIIIIIIIIJK",
                "LHIIIIQIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "BRSSSSSSSSSSSSSSSTL",
                "BLBBBBMMMMMMMBLLLBL",
            }
        };

        public static readonly RoomPrefab Room25 = new RoomPrefab
        {
            Name = "Room25",
            Capture = "lh1c",
            CaptureX = 80,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 2",
                "Space|LH Void Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Ice Tile|",
                "Space|",
                "LH Main Tile Bloody|",
                "LH Gem Tile|",
                "Space|LH Water Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBAACADA",
                "EFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJLLLLJJJJJKA",
                "AIJJJJJLLLLLLJJJJKA",
                "AIJJJJLLJLLLLLJJJKA",
                "MIJJJJLJJJJLLLLJJKB",
                "MINJJJJJJJJLLLLJJKB",
                "MIJJJJJJJJJJLLLLJKB",
                "MIJJJJJJJOJJLLLLJKB",
                "MIJJJJJJJJJJLLLJJKB",
                "MIJJJJJJJJJLLLJJJKB",
                "MIJJNJJJJJLLLLJJJKB",
                "AIJJJJJLJLLLLJJJJKA",
                "AINJJJJLLLLLLJJJJKD",
                "EIJJJJJJJLLJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "PQRRRRRRRRRRRRRRRSC",
                "AAADCAMMMMMMMATAAAA",
            }
        };

        public static readonly RoomPrefab Room26 = new RoomPrefab
        {
            Name = "Room26",
            Capture = "lh1c",
            CaptureX = 80,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 2",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Face Wall 1",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile U|LH Remains",
                "LH Main Tile UR|",
                "LH Main Tile L|LH Slime Goop",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile L|",
                "Space|LH Water Wall",
                "LH Main Tile|LH Remains",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "LH Main Tile Bloody|",
                "LH Gem Tile|",
                "LH Main Tile|LH Slime Goop",
                "Space|LH Vine Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABCACCDDDDDDDCCCEFG",
                "CHIIIIJIIIIIIIIIIKC",
                "CLMMMMMMMMMMMMMMMNC",
                "COMMMMMMMMMMMMMMMNC",
                "POMMMMMMQMMMMMMMMNR",
                "COMMMMMMMMMMMMMMMNC",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMTMMMNS",
                "SOMMMMMMMUMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMMMMMMMMMMMMMNS",
                "SOMMMTMMMMMMMMMVMNS",
                "COMMQMMMMMMMMMMMMNC",
                "COMMMMMMMMTMMMMMMNC",
                "COMMMMMMMMMMMMMMMNC",
                "COTTMMMMMVMMMMMMMNW",
                "RXYYYYYYYYYYYYYYYZA",
                "CCWCCCDDDDDDDCCCCCC",
            }
        };

        public static readonly RoomPrefab Pot1 = new RoomPrefab
        {
            Name = "Pot1",
            Capture = "lh1c",
            CaptureX = 80,
            CaptureY = 184,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "Space|LH Cracked Wall",
                "Space|LH Main Wall",
                "Space|LH Water Wall",
                "Space|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile|LH Pot 7",
                "LH Hall Tile|",
                "LH Main Tile|LH Pot 2",
                "LH Main Tile|LH Pot 1",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile L|LH Pot 2",
                "Space|LH Face Wall 1",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "ABCCDCEEEEEEECCCCCC",
                "CFGGGGGGGGGGGGGGGHC",
                "CIJJJJJJJJJJJJJJJKB",
                "CIJJJJJLJJJJJJJJJKM",
                "CIJJJNJJJJJJJJJJJKD",
                "CIJJJJJLJJJJJJJLJKC",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJPJJJKE",
                "OIJJJJJJJJJJJJJJPKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "OIJJJJJJJJJJJJJJJKE",
                "CIJJJJJJJQJJJJJJLKC",
                "CIJJJJJJJJJJJJJJJKC",
                "RIJJPJJJJJJJJJJJJKC",
                "CSJJJJJJJJJJJJJJJKT",
                "CUVVVVVVVVVVVVVVVWB",
                "CDCCCCEEEEEEECDRCCC",
            }
        };

        public static readonly RoomPrefab Pot2 = new RoomPrefab
        {
            Name = "Pot2",
            Capture = "lh1c",
            CaptureX = 106,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Face Wall 1",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile Bloody|",
                "LH Main Tile|",
                "LH Main Tile|LH Pot 1",
                "LH Main Tile R|",
                "LH Main Tile|LH Remains",
                "Space|LH Water Wall",
                "LH Main Tile|LH Pot 2",
                "LH Main Tile L|LH Pot 2",
                "LH Main Tile|LH Pot 5",
                "LH Main Tile R|LH Pot 2",
                "Space|LH Face Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
            },
            Rows = new[]
            {
                "ABBBCBDDDDDDDBCBBBE",
                "BFGGGGGGGGGGGGGGGHB",
                "BIJKKKKKKKKKKLKKKMB",
                "BIKKKKKKKKKKKKKKKMC",
                "EIKKKKKKKKKNKKKKKMO",
                "BIKKKKKKKKKKNKKKKMB",
                "DIKKKKKKKPKKKKKKPMD",
                "DIKKKKKKPKKKKKKKKMD",
                "DQKKKJKKKKKKKKKKKMD",
                "DIKKKKKKKKKKKKKKKMD",
                "DIKKKKKRKKKKKKKKKSD",
                "DIKKKKKKKKKKKKKKKMD",
                "DIKKKKKKJKKKKKKKKMD",
                "BIKKKKKKKKKKKKKKKMB",
                "BIKKKKKKKKKKKKKKPMB",
                "BIKKPKKKKKKKKKKKKMB",
                "BIKKKKKKPKKKKKKKKMC",
                "TUVVVVVVVVVVVVVVVWB",
                "XBBCBBYYYYYYYBBBBBB",
            }
        };

        public static readonly RoomPrefab Room27 = new RoomPrefab
        {
            Name = "Room27",
            Capture = "lh1c",
            CaptureX = 106,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Void Wall",
                "Space|LH Trap Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|LH Wall Trap S",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile|LH Remains",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile BL|",
                "LH Main Tile B|LH Wall Trap N",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
            },
            Rows = new[]
            {
                "ABCDADEEEEEEEDFAGBD",
                "AHIJJJJJJJJJJJJJJKD",
                "DLMMMMMMMMMMMMMMMND",
                "DLOMMMMMMMMMMMMMMNF",
                "DLMMMMMMMMMMMMMMMND",
                "DLMMMMMMMMMMMMMMMND",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMOMMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMMMMMMMQMMMMMMMNP",
                "PLMMRMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "PLMMMMMMMMMMMMMMMNP",
                "DLMOMMMMMOMMMMMMMND",
                "FLMOMMMMMMMMMMMMMND",
                "SLMMMMMMMMMMMMMMMND",
                "DLOMMMMMOMMOMMOMMND",
                "DTUVVVVVVVVVVVVVVWS",
                "DXCDDDEEEEEEEDXFDYD",
            }
        };

        public static readonly RoomPrefab Room28 = new RoomPrefab
        {
            Name = "Room28",
            Capture = "lh1c",
            CaptureX = 106,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Water Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "LH Ice Tile|",
                "Space|LH Unlit Candle Wall",
                "LH Ice Tile|LH Slime Goop",
                "LH Gem Tile|",
                "LH Hall Tile Bloody|",
                "LH Main Tile|LH Slime Goop",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "AAABAACCCCCCCAADEAE",
                "FGHHHHHHHHHHHHHHHIE",
                "AJKKKKKKKKKKKKLKKMA",
                "AJKKKKKLNNKKKKKKKMA",
                "OJKKKKNNNNNNKKKKKMD",
                "AJKKKNNNNNNNNLKKKMA",
                "CJKKNNNNNKKNNNKKKMC",
                "CJLKNNNKKKKKNNLKKMC",
                "CJLNNNKKKKKKKPKKKMC",
                "CJKNNNNKKQKKKKKKKMC",
                "CJKKNNNNKKKKKKKKKMC",
                "CJKKNNNNNKKKKKKKKMR",
                "CJKKLNNNNNNKKNSKKMC",
                "AJKKKKNNNNNNNNKKKMA",
                "TJKKKKKNNNNNNKKKKMA",
                "FJKKKKKKKKNNKKKKKMA",
                "AJKKKKKKKKLKKKKKKMD",
                "AUVVVVVVVVVVVVVVVWE",
                "AAAADAXXXXXXXAYAAAE",
            }
        };

        public static readonly RoomPrefab Room29 = new RoomPrefab
        {
            Name = "Room29",
            Capture = "lh1c",
            CaptureX = 106,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Cracked Wall",
                "Space|LH Void Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile|LH Marble Wall",
                "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBACDCEF",
                "CGHHHHHHHHHHHHHHHIA",
                "AJKKKKKKKKKKKKKKKLF",
                "AJKKKMKKKKKKKMNKKLO",
                "AJKKMKKKKKKKKKMKKLC",
                "AJKMKKKKKKKKKKKMKLA",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKNKKKNNKKKKLP",
                "PJKKKKKQKRKNKKKKKLP",
                "PJKKKKKKKKKKKNKKKLP",
                "PJKKKKKKKKKKKKKKKLP",
                "PJKKKKKKKKKKKKKNKLS",
                "AJKMKKKKKKKKKKKMKLA",
                "AJKKMKKKKKKKKKMKKLO",
                "AJKKKMKKKKKKKMKKKLT",
                "AJKKKKKKKKKKKKKKKLA",
                "CUVVVVVVVVVVVVVVVWA",
                "ACTAAABBBBBBBAAAAAC",
            }
        };

        public static readonly RoomPrefab Treasure3 = new RoomPrefab
        {
            Name = "Treasure3",
            Capture = "lh1c",
            CaptureX = 132,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "Space|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Face Wall 2",
                "LH Main Tile L|",
                "LH Titan Tile|",
                "LH Main Tile R|",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "LH Hall Tile|",
            },
            Rows = new[]
            {
                "AAABAACCCCCCCAAAADE",
                "AFGGGGGGGGGGGGGGGHA",
                "IJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLM",
                "AJKKKKKKKKKKKKKKKLN",
                "AJKKKKKKKKKKKKKKKLA",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "CJKKKKKKKKKKKKKKKLC",
                "AJKKKKKKKKKKKKKKKLA",
                "EJKKKKKKKKKKKKKKKLA",
                "OJKKKKKKKKKKKKKKKLA",
                "AJKKKKKKKKKKKKKKKLA",
                "APQQQQQQQQQQQQQQQRA",
                "EMAAAASSSSSSSAEEAAA",
            }
        };

        public static readonly RoomPrefab Room30 = new RoomPrefab
        {
            Name = "Room30",
            Capture = "lh1c",
            CaptureX = 132,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 1",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Face Wall 2",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Hole Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile|LH Remains",
                "Space|",
                "LH Gem Tile|",
                "LH Main Tile Bloody|LH Remains",
                "Space|LH Void Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "AAAABACCCCCCCAADEFG",
                "GHIIIIIIIIIIIIIIIJG",
                "KLMMMMMMMMMMMMMMMNG",
                "ALMMMMMMOMMMMMMMMNF",
                "ALMMPMMMMMMMMMOMMNF",
                "ALMMMPMMMMMMMMQMMNA",
                "RLMOMMMMOMMMOMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMMMMMMMMMNR",
                "RLMMMMMMMSMMMMMMMNR",
                "RLMOMMMMMMMMMMOMMNR",
                "RLMMMMMMMMMMMPMMMNR",
                "RLMMMMOMMQMMOMMMMNR",
                "ALMMMMMMMMMMMMMMMNA",
                "GLMMTMMMMMOMMOMMMND",
                "DLMOMMMMMMMMMMMMMNB",
                "GLMMMMMMMMMMMMMMMNG",
                "UVWWWWWWWWWWWWWWWXA",
                "DFEAFACCCCCCCAAAYAA",
            }
        };

        public static readonly RoomPrefab Spawn3 = new RoomPrefab
        {
            Name = "Spawn3",
            Capture = "lh1c",
            CaptureX = 132,
            CaptureY = 132,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1",
                "Space|",
                "Space|LH Vine Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
            },
            Rows = new[]
            {
                "AAABCADDDDDDDAAAAAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIIIIIIIIIIIJB",
                "KHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "AHIIIIIIIIIIIIIIIJA",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "DHIIIIIIIIIIIIIIIJL",
                "AHIIIIIIIIIIIIIIIJA",
                "CHIIIIIIIIIIIIIIIJM",
                "AHIIIIIIIIIIIIIIIJA",
                "BHIIIIIIIIIIIIIIIJA",
                "ANOOOOOOOOOOOOOOOPA",
                "QBARAALLLLLLLABAAAB",
            }
        };

        public static readonly RoomPrefab Room31 = new RoomPrefab
        {
            Name = "Room31",
            Capture = "lh1c",
            CaptureX = 132,
            CaptureY = 158,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|",
                "Space|LH Void Wall",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 2",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile|LH Grenade Trap Homing",
                "LH Main Tile R|",
                "LH Main Tile L|LH Remains",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile|LH Remains",
                "LH Main Tile|LH Broken Pillar",
                "Space|LH Lit Candle Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "AAABAACCCCCCCADAAAE",
                "FGHHHHHHHHHHHHHHHIA",
                "AJKKKKKLKKKKKKKKMNA",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "AOKKKKKKKKKKKKKKKNA",
                "PJKKKKKKKKKKKKKKKNP",
                "PJKKKKKKKKLKKKKKKNP",
                "PJKLKKKKKKKKKKKLKNP",
                "PJKKKKKKKQKKKKKKKNP",
                "PJKKKKKKKKKKKKKKKNP",
                "PJKKKKKKKKKLKKKKKNP",
                "PJKKKKKKKKKKKKKKKNP",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKRKKKSNT",
                "AJKKKKKKKKKKKKKKKNA",
                "AJMKKKKKKKKKKKKKLNE",
                "AUVVVVVVVVVVVVVVVWA",
                "AXAYAAPPPPPPPAAZAAA",
            }
        };

        public static readonly RoomPrefab Room32 = new RoomPrefab
        {
            Name = "Room32",
            Capture = "lh2",
            CaptureX = 72,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
                "Space|",
                "Space|LH Void Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Trap Wall",
                "LH Main Tile L|LH Wall Trap E",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile L|",
                "Space|LH Face Wall 1",
                "LH Main Tile Bloody|",
                "LH Hall Tile|",
                "LH Gem Tile|",
                "LH Main Tile|LH Broken Pillar",
                "LH Main Tile R|LH Wall Trap W",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABCAAADDDDDDDAEBBAA",
                "BFGGGGGGGGGGGGGGGHB",
                "IJKKKKKKKKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKLN",
                "CMKKKKKKKKKKKKKKKLA",
                "AMOKKKKKKKKKKKKKKLA",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKOKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKQKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "DMKKKKKKKKKKKKKKKLP",
                "AMKKKKKKKKKKOKKKKLA",
                "AMKKKKKKKKKKKKKKKLB",
                "AMKKKKKKRKKKKKKKKLA",
                "AMKKKKKKKKKKKKKKKSI",
                "ATUUUUUUUUUUUUUUUVA",
                "AAWABAPPPPPPPAACCAA",
            }
        };

        public static readonly RoomPrefab Pot3 = new RoomPrefab
        {
            Name = "Pot3",
            Capture = "lh2",
            CaptureX = 72,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Main Tile UL|LH Slime Goop",
                "LH Main Tile U|",
                "LH Main Tile UR|LH Pot 1",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile|LH Remains",
                "LH Main Tile|LH Pot 4",
                "LH Main Tile|LH Pot 1",
                "LH Main Tile|LH Pot 2",
                "LH Main Tile Bloody|",
                "Space|",
                "LH Main Tile R|LH Pot 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile B|LH Pot 2",
                "LH Main Tile B|LH Pot 1",
                "LH Main Tile BR|",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABCBBBDDDDDDDBBCBBB",
                "CEFFFFFFFFFFFFFFFGB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIKLIIIJB",
                "BHIIIIMIIIIIIINIIJB",
                "BHIOIIIIIIIIIIKIIJB",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIOIIIIIIIIIIJP",
                "PHIIIIIIIKIIIIINIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "PHIIIIIIIIIIIIIIIJP",
                "BHIIIIIIIIIIIIIIIQB",
                "CHIIIIIIIIIIIIIIIJB",
                "BHIIIIIIIIIIIIIIIJB",
                "BHIIOIIIIIIIIIOIIJB",
                "BRSSTUSSSSSSSSSSSVB",
                "BCBWBBPPPPPPPBBABWB",
            }
        };

        public static readonly RoomPrefab Room33 = new RoomPrefab
        {
            Name = "Room33",
            Capture = "lh2",
            CaptureX = 98,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Face Wall 2",
                "Space|LH Cracked Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Vine Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "LH Main Tile|LH Slime Goop",
                "LH Main Tile|LH Remains",
                "LH Gem Tile|",
                "Space|LH Face Wall 1",
                "Space|LH Void Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBACAAAA",
                "DEFFFFFFFFFFFFFFFGD",
                "HIJJJJJJJJJJJJJJJKL",
                "AIJJJJJMJJJJJJJJMKA",
                "NIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKA",
                "OIPJJJJJJJJJQJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJPJJJJJJJJKO",
                "OIJJJJJJJRJJPJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "OIJJJJJJJJJJJJJJJKO",
                "AIJJJJJJJJJJJJJJJKA",
                "DIJJJJJJJJJJJJJJJKS",
                "AIJJJJJJJJJJJJJJJKL",
                "SIJJJJJJJJJJJJJJJKT",
                "AUVVVVVVVVVVVVVVVWX",
                "DAAAAABBBBBBBAAADAH",
            }
        };

        public static readonly RoomPrefab Room34 = new RoomPrefab
        {
            Name = "Room34",
            Capture = "lh2",
            CaptureX = 124,
            CaptureY = 54,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 1",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|",
                "Space|LH Trap Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile U|LH Wall Trap S",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "LH Hall Tile|",
                "LH Main Tile|LH Broken Pillar",
                "LH Gem Tile|",
                "LH Main Tile L|LH Wall Trap E",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "AABCDAEEEEEEEAADFAA",
                "AGHHHHHHHHHHHHHHIJA",
                "DKLLLLLLLLLLLLLLLMA",
                "DKLLNLLLLLLLLLLLLMA",
                "AKLLLLLLLLLLLNLLLMA",
                "AKLLLLLLNLLLLLLLLMA",
                "EKLLLLLNLLLNLLLLLMO",
                "EKLLNLLLLNLPLLLLLMO",
                "EKLLLLLLLLLLLLLLLMO",
                "EKLNLLLLLQLLLLLLLMO",
                "EKLLLLLLLNLLLLLLLMO",
                "EKLLLLLLLNLLLLLLLMO",
                "EKLLLLLLLLLLLLLLLMO",
                "AKLLLLLLLLLLLLLLLMA",
                "BKLLLLLLLLLNLLLLLMC",
                "AKLPLLLLLLLLLLLLLMA",
                "FRLLLLLLLLLLLLLLLMA",
                "DSTTTTTTTTTTTTTTTUA",
                "VABAAAOOOOOOOAAAAAA",
            }
        };

        public static readonly RoomPrefab Spawn4 = new RoomPrefab
        {
            Name = "Spawn4",
            Capture = "lh2",
            CaptureX = 124,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Cracked Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 1",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABBABBCCCCCCCBBBBDB",
                "BEFFFFFFFFFFFFFFFGA",
                "HIJJJJJJJJJJJJJKJLB",
                "BIJJJJJJJKJJJJJJJLB",
                "BIJJJJJJJJJJJJJJJLB",
                "BIJJJJJJJJKJJKJJJLB",
                "CIJJJJJJKJKJJJJJJLM",
                "CIJJJJJKJJJJJJKJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJJJJJJJLM",
                "CIJJJJJJJJJKJKJJJLM",
                "BIJJJJJJJJJJJJJJJLB",
                "BIJJKJKJJJJJJJJJJLB",
                "BIJJJJJJKJJJJJJJJLA",
                "HIJJJJJJJJJJKJJJJLD",
                "BNOOOOOOOOOOOOOOOPB",
                "BABBBBCCCCCCCBBBQBR",
            }
        };

        public static readonly RoomPrefab Room35 = new RoomPrefab
        {
            Name = "Room35",
            Capture = "lh2",
            CaptureX = 124,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "Pure Evil|",
                "LH Main Tile|LH Remains",
                "LH Main Tile R|",
                "LH Main Tile Bloody|",
                "LH Hall Tile Bloody|",
                "LH Gem Tile|",
                "Pure Evil|LH Remains",
                "Space|LH Face Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Face Wall 1",
                "Space|",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "AAABAACCCCCCCADABAA",
                "AEFFFFFFFFFFFFFFFGA",
                "AHIIIIIJIIIIIIKIILA",
                "BHIIJIIIIIIIIIJIILA",
                "BHMIIIIIJIIJIIIIMLA",
                "AHIJIIIIIIIIMIIIILA",
                "CHIIIJIIIIIIIJIIMLC",
                "CHIJMIIIIIJIIIIIJLN",
                "CHIIIIIJIIIIIIIIILC",
                "CHIIJIIIIOIIIIIIILC",
                "CHKIIIIIIIIIIJIIILC",
                "CHJIIJIIIIIIIIIJILC",
                "CHIIIIIIIPIIIIIIILC",
                "AHIIIIJIIIIIIIJIILA",
                "AHIIJIIIIMJIIIIIILQ",
                "AHJIIIIIIIIMIIIJILA",
                "AHIIIIIJIIIIJIIIILD",
                "ARSSSSSSSSSSSSSSSTD",
                "AAUQQAVVVVVVVAQAAQW",
            }
        };

        public static readonly RoomPrefab Pot4 = new RoomPrefab
        {
            Name = "Pot4",
            Capture = "lh2",
            CaptureX = 150,
            CaptureY = 54,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Face Wall 2",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile|LH Pot 2",
                "LH Main Tile Bloody|",
                "LH Main Tile R|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "LH Main Tile|LH Pot 1",
                "LH Main Tile|LH Remains",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile B|LH Pot 5",
                "LH Main Tile BR|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBACDAED",
                "FGHHHHHHHHHHHHHHHID",
                "AJKKKLKLKKKKKKKMKNA",
                "OJKKKKKKKKKKKKKKKNP",
                "AJKKKKKKKKKKLKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKRKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKKKKKKKKKKNB",
                "QJKKKKKKSKKKKKKKKNB",
                "QJKKKKKKKKKKMKKKKNB",
                "AJKKKKKKKKKKKKKKKNA",
                "AJKKKKKKKKKKKKKKKNA",
                "PJKKKKKKKKKKKKLKKNC",
                "AJKKKKRKKKKKKKKKKNA",
                "ATUUUUUUUUUUUVUUUWA",
                "AAXAYABBBBBBBAAAAAA",
            }
        };

        public static readonly RoomPrefab Treasure4 = new RoomPrefab
        {
            Name = "Treasure4",
            Capture = "lh2",
            CaptureX = 150,
            CaptureY = 80,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
                "Space|LH Vine Wall",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Main Tile L|",
                "LH Titan Tile|",
                "LH Main Tile R|",
                "Space|LH Void Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "LH Hall Tile|",
            },
            Rows = new[]
            {
                "AAAAAABBBBBBBAACAAD",
                "EFGGGGGGGGGGGGGGGHA",
                "AIJJJJJJJJJJJJJJJKA",
                "EIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKE",
                "AIJJJJJJJJJJJJJJJKA",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "BIJJJJJJJJJJJJJJJKB",
                "AIJJJJJJJJJJJJJJJKA",
                "AIJJJJJJJJJJJJJJJKL",
                "AIJJJJJJJJJJJJJJJKE",
                "AIJJJJJJJJJJJJJJJKD",
                "AMNNNNNNNNNNNNNNNOE",
                "AAAAAAPPPPPPPAACEAL",
            }
        };

        public static readonly RoomPrefab Room36 = new RoomPrefab
        {
            Name = "Room36",
            Capture = "lh2",
            CaptureX = 150,
            CaptureY = 106,
            SpotX = 9,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 1",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "Space|LH Unlit Candle Wall",
                "LH Main Tile L|",
                "LH Main Tile|",
                "LH Main Tile R|",
                "LH Ice Tile|",
                "Space|",
                "LH Hall Tile Bloody|",
                "LH Main Tile Bloody|",
                "LH Gem Tile|",
                "Space|LH Face Wall 2",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
                "Space|LH Void Wall",
                "Space|LH Lit Candle Wall 2",
            },
            Rows = new[]
            {
                "AABAAACCCCCCCAADAAD",
                "EFGGGGGGGGGGGGGGGHI",
                "AJKKKKKKKKKKKKKKKLB",
                "DJKKKKKKKKKKKKMMKLA",
                "AJKKKKKKKKKKKMMMKLA",
                "AJKKKKKKKKKKKMMMKLA",
                "CJKKKKKKKKKKMMMMKLN",
                "OJKKKPKKPKKKMMMMKLN",
                "CJKKPKKKKKKKMMMKKLN",
                "CJKKKKKKKQKKKMMKKLN",
                "CJKKKKKKKKKKMMMKKLN",
                "CJKKKKPKKKKKMMMKKLN",
                "CJKKKKKKKKKKMMMKKLN",
                "AJKKKKKKKKKMMMKKKLA",
                "AJKKKKKKKKMMMKKKKLR",
                "DJKKKKKKKMMMKKKKKLA",
                "RJKKKKKKKKKKKKKKKLA",
                "ASTTTTTTTTTTTTTTTUA",
                "VIWBAANNNNNNNAAABBA",
            }
        };

        public static readonly RoomPrefab HallNS1 = new RoomPrefab
        {
            Name = "HallNS1",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "ABBBBBBBA",
                "CBBBBBBBD",
                "ABBBBBBBA",
                "EBBBBBBBF",
                "FBBBBBBBA",
                "CBBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS2 = new RoomPrefab
        {
            Name = "HallNS2",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 1",
                "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "CBBBBBBBD",
                "ABBBBBBBA",
                "DBBBBBBBE",
                "ABBBBBBBF",
                "DBBBBBBBD",
                "ABBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS3 = new RoomPrefab
        {
            Name = "HallNS3",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Void Wall",
                "Space|LH Main Wall",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBD",
                "EBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
            }
        };

        public static readonly RoomPrefab HallNS4 = new RoomPrefab
        {
            Name = "HallNS4",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
                "Space|LH Void Wall",
                "Space|LH Face Wall 2",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "CDBBDBBBE",
                "FBBDBBBBG",
                "HBBBBBBBH",
                "CBBBBBBBC",
                "IDBBBBBBC",
                "CBBBBBBBC",
            }
        };

        public static readonly RoomPrefab HallNS5 = new RoomPrefab
        {
            Name = "HallNS5",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "CBBBBBBBA",
                "DBBBBBBBC",
                "CBBBBBBBC",
                "ABBBBBBBE",
                "EBBBBBBBC",
                "CBBBBBBBE",
            }
        };

        public static readonly RoomPrefab HallNS6 = new RoomPrefab
        {
            Name = "HallNS6",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 1",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABCBBCBBD",
                "EBBBBBBBE",
                "FBBBBBBBG",
                "EBBBBBBBE",
                "EBBBBBBBE",
                "HBCBBBCBE",
                "EBBBBBBBE",
            }
        };

        public static readonly RoomPrefab HallNS7 = new RoomPrefab
        {
            Name = "HallNS7",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABBBBBCBD",
                "ABBBBBBCE",
                "FBBBBBBBA",
                "ECBBBBBBE",
                "ABBBCBBBA",
                "ABBBBBBBG",
                "ABBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS8 = new RoomPrefab
        {
            Name = "HallNS8",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "LH Hall Tile Bloody|",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Water Wall",
                "Space|LH Void Wall",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABCCCCCCD",
                "ECCCCCCCF",
                "DCCCCCCCD",
                "DCCCCCCBD",
                "DCCCCCCCD",
                "DCCCCCCCG",
                "HCCCCCCCI",
            }
        };

        public static readonly RoomPrefab HallNS9 = new RoomPrefab
        {
            Name = "HallNS9",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBEBC",
                "CBBBBBBBC",
                "CBBBBBBBC",
                "CBBBBBBBD",
                "CBBEBBBBC",
                "CBBBBBBBC",
            }
        };

        public static readonly RoomPrefab HallNS10 = new RoomPrefab
        {
            Name = "HallNS10",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "ABBBBBBBA",
                "DBEBBBBBA",
                "ABBBBBEBA",
                "FBBBBBBBA",
                "DBBBBBBBA",
                "CBBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS11 = new RoomPrefab
        {
            Name = "HallNS11",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "Space|LH Water Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBCBBA",
                "DBBCBBBBA",
                "ABBBBBBBA",
                "ABBBCBBBA",
                "EBBBBBCBA",
                "DBBBBBBBF",
                "GBBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS12 = new RoomPrefab
        {
            Name = "HallNS12",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "ABBBBBBBA",
                "CBBBBBBBC",
                "DBBBBBBBC",
                "CBBBBBBBE",
                "CBBBBBBBA",
                "CBBBBBBBC",
            }
        };

        public static readonly RoomPrefab HallNS13 = new RoomPrefab
        {
            Name = "HallNS13",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Void Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBD",
                "DBBBBBBBC",
                "DBBBBBBBE",
                "DBBBBBBBE",
                "DBBBBBBBF",
                "DBGBBBBBH",
            }
        };

        public static readonly RoomPrefab HallNS14 = new RoomPrefab
        {
            Name = "HallNS14",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABBBBBBCD",
                "EBBBBBBBE",
                "DBBBBBBBE",
                "FBBBBBBBD",
                "EBBBBBBBE",
                "EBBBBBBBG",
                "EBBBBBBBE",
            }
        };

        public static readonly RoomPrefab HallNS15 = new RoomPrefab
        {
            Name = "HallNS15",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "ABBBBBBBC",
                "DBBBBBBBE",
                "DBBBBBBBC",
                "ABBBFBBFD",
                "ABBBBBFBA",
                "CBBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS16 = new RoomPrefab
        {
            Name = "HallNS16",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBCBBBBD",
                "ABBBBBBCA",
                "ABBBBBBBE",
                "ABBBBBBBF",
                "ABBBBBBBF",
                "ABBBBBBBG",
                "ABBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS17 = new RoomPrefab
        {
            Name = "HallNS17",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBD",
                "EBBBBBBBA",
                "ABBBBBFBA",
                "ABBBBBBBG",
                "EBBBBBBBA",
                "ABBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS18 = new RoomPrefab
        {
            Name = "HallNS18",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "CBBDBBBBA",
                "ABBBBBBBA",
                "CBBBBBBBE",
                "ABBBBBBBF",
                "ABBBBBBBG",
                "ABBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS19 = new RoomPrefab
        {
            Name = "HallNS19",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Main Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABBBBCBBD",
                "EBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "ABBBBBBBD",
                "DBBBBBBBD",
            }
        };

        public static readonly RoomPrefab HallNS20 = new RoomPrefab
        {
            Name = "HallNS20",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Void Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "CBBBBBBBA",
                "ABBBBBBBA",
                "DBBBBBBBC",
                "EBBBBBBBA",
                "ABBBBBBBA",
                "FBBBBBBBA",
            }
        };

        public static readonly RoomPrefab HallNS21 = new RoomPrefab
        {
            Name = "HallNS21",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "Space|LH Void Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBD",
                "DBBBBBBBE",
                "DBBBBBBBD",
                "FBBBBBBBD",
            }
        };

        public static readonly RoomPrefab HallNS22 = new RoomPrefab
        {
            Name = "HallNS22",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
                "Space|LH Water Wall",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABBBBBBBA",
                "ABBBBBBBC",
                "ABBBBBBBA",
                "ABBBBBBBA",
                "DBBBBBBBA",
                "EBBBBBBBA",
                "CBBBBBBBF",
            }
        };

        public static readonly RoomPrefab HallNS23 = new RoomPrefab
        {
            Name = "HallNS23",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Main Wall",
                "Space|LH Face Wall 1",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBD",
                "EBBBBBBBD",
                "FBBBBBBBA",
                "ABBBBBBBD",
                "DBBBBBBBF",
                "DBBBBBBBD",
            }
        };

        public static readonly RoomPrefab HallNS24 = new RoomPrefab
        {
            Name = "HallNS24",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "CBBDBBBBC",
                "CBBBBBBBC",
                "EBBBBBBBC",
                "CBBBBBBBF",
                "CBBBBBBBE",
                "FBDBDBBBC",
            }
        };

        public static readonly RoomPrefab HallNS25 = new RoomPrefab
        {
            Name = "HallNS25",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile Bloody|",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABCCCCCCA",
                "DCCCCCCCA",
                "ECCCCCCCA",
                "ECCCCCCCA",
                "DCCCCCCBE",
                "ACCCCCCCA",
                "ACCCCCCCF",
            }
        };

        public static readonly RoomPrefab HallNS26 = new RoomPrefab
        {
            Name = "HallNS26",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBC",
                "EBBBBBBBE",
                "FBBBBBBBC",
                "FBBBBBBBC",
                "CBBBBBBBG",
                "CBBBBBBBD",
            }
        };

        public static readonly RoomPrefab HallNS27 = new RoomPrefab
        {
            Name = "HallNS27",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 1",
                "Space|LH Vine Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBC",
                "EBBBBBBBD",
                "FGBBBBBBC",
                "DBBBBBBBH",
                "CBBBBBBBC",
                "IBBBBBBBC",
            }
        };

        public static readonly RoomPrefab HallNS28 = new RoomPrefab
        {
            Name = "HallNS28",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 2",
                "Space|LH Unlit Candle Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Hall Tile Bloody|",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBBBBBBBE",
                "ABBBBBBBA",
                "ABBBBBBBA",
                "AFBBBBBBA",
                "GBBBBBBBH",
                "ABBBBBBBH",
            }
        };

        public static readonly RoomPrefab HallNS29 = new RoomPrefab
        {
            Name = "HallNS29",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "Space|LH Water Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "DBEBBBBEF",
                "FBBBBBBBF",
                "FBBBBBBBF",
                "FBBBBBBBF",
                "FBBBBBBBF",
                "GBBBBBBBF",
            }
        };

        public static readonly RoomPrefab HallNS30 = new RoomPrefab
        {
            Name = "HallNS30",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "Space|LH Water Wall",
                "Space|LH Lit Candle Wall 1",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "CBBBBBBBC",
                "CBBBBBBBA",
                "DBBBBBBBE",
                "CBBBBBBFE",
                "CBBBBBBBC",
                "CBBFBBBBC",
            }
        };

        public static readonly RoomPrefab HallNS31 = new RoomPrefab
        {
            Name = "HallNS31",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 4,
            SpotY = 3,
            Cells = new[]
            {
                "|",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Main Wall",
                "LH Hall Tile Bloody|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "ABBBBBBBC",
                "CBBBDDBBC",
                "CBBDBBBBC",
                "CBBBBDBBE",
                "CBBBBBBBC",
                "CDBBBBBBF",
                "CBBDBBBBG",
            }
        };

        public static readonly RoomPrefab HallWE1 = new RoomPrefab
        {
            Name = "HallWE1",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Water Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABACAAA",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "BAEAAFA",
            }
        };

        public static readonly RoomPrefab HallWE2 = new RoomPrefab
        {
            Name = "HallWE2",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Unlit Candle Wall",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABBBCCB",
                "DEDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "BCBBBCF",
            }
        };

        public static readonly RoomPrefab HallWE3 = new RoomPrefab
        {
            Name = "HallWE3",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile Bloody|",
                "LH Hall Tile|",
            },
            Rows = new[]
            {
                "ABBABAA",
                "CDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "AAAABAA",
            }
        };

        public static readonly RoomPrefab HallWE4 = new RoomPrefab
        {
            Name = "HallWE4",
            Capture = "lh1a",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "AAAABCA",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "ABAEAAA",
            }
        };

        public static readonly RoomPrefab HallWE5 = new RoomPrefab
        {
            Name = "HallWE5",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Face Wall 1",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABBCBDB",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEFEEE",
                "EEFEEEE",
                "BDABBBB",
            }
        };

        public static readonly RoomPrefab HallWE6 = new RoomPrefab
        {
            Name = "HallWE6",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 2",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABCCCDE",
                "FFFFFFF",
                "FFFFFFF",
                "FFFFFFF",
                "FFFFGFF",
                "FFGFFFF",
                "FFFFFFF",
                "FFFFFFF",
                "CECDCEC",
            }
        };

        public static readonly RoomPrefab HallWE7 = new RoomPrefab
        {
            Name = "HallWE7",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Lit Candle Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "Space|LH Water Wall",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "AABCDAA",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEFEE",
                "AGHIHGA",
            }
        };

        public static readonly RoomPrefab HallWE8 = new RoomPrefab
        {
            Name = "HallWE8",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
                "Space|LH Unlit Candle Wall",
            },
            Rows = new[]
            {
                "ABBBBBB",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCDC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "EBFBBBB",
            }
        };

        public static readonly RoomPrefab HallWE9 = new RoomPrefab
        {
            Name = "HallWE9",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Water Wall",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "AABAAAA",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCDC",
                "CCCCCCC",
                "AAEAEFA",
            }
        };

        public static readonly RoomPrefab HallWE10 = new RoomPrefab
        {
            Name = "HallWE10",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Cracked Wall",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
            },
            Rows = new[]
            {
                "AABCADA",
                "EEEEEEE",
                "EEEEFEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "AAGAAAA",
            }
        };

        public static readonly RoomPrefab HallWE11 = new RoomPrefab
        {
            Name = "HallWE11",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "AAAABAA",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "ADAAEAA",
            }
        };

        public static readonly RoomPrefab HallWE12 = new RoomPrefab
        {
            Name = "HallWE12",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABACAAD",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEFEEFE",
                "GHAGAAA",
            }
        };

        public static readonly RoomPrefab HallWE13 = new RoomPrefab
        {
            Name = "HallWE13",
            Capture = "lh1b",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1",
                "LH Hall Tile|",
                "Space|LH Void Wall",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "ABACAAD",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "AAFAAAG",
            }
        };

        public static readonly RoomPrefab HallWE14 = new RoomPrefab
        {
            Name = "HallWE14",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Water Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "AABCCDC",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "CFCCCCG",
            }
        };

        public static readonly RoomPrefab HallWE15 = new RoomPrefab
        {
            Name = "HallWE15",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "AAAAAAB",
                "CCCCCCC",
                "CCCCDCC",
                "CCCCCCC",
                "CCCDDCC",
                "CCCCCCC",
                "CCCCCCC",
                "CDCCDCC",
                "AAAAEFG",
            }
        };

        public static readonly RoomPrefab HallWE16 = new RoomPrefab
        {
            Name = "HallWE16",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Face Wall 1",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
            },
            Rows = new[]
            {
                "ABCAAAD",
                "EEEEEEE",
                "FEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EFEEEEF",
                "EEEEEEE",
                "EFEEEEE",
                "ADCAAAA",
            }
        };

        public static readonly RoomPrefab HallWE17 = new RoomPrefab
        {
            Name = "HallWE17",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABACABB",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "BAAAAAE",
            }
        };

        public static readonly RoomPrefab HallWE18 = new RoomPrefab
        {
            Name = "HallWE18",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Face Wall 2",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 1",
            },
            Rows = new[]
            {
                "ABAAAAA",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "DCCCDCC",
                "CCCCCCC",
                "AAEFBAG",
            }
        };

        public static readonly RoomPrefab HallWE19 = new RoomPrefab
        {
            Name = "HallWE19",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Hall Tile Bloody|",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Cracked Wall",
            },
            Rows = new[]
            {
                "AAAAAAA",
                "BCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CBCCCCC",
                "CCCCCCC",
                "AADEAFA",
            }
        };

        public static readonly RoomPrefab HallWE20 = new RoomPrefab
        {
            Name = "HallWE20",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Cracked Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "ABACBCA",
                "DDDDDDD",
                "DDDDDDD",
                "DDEDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "CCFACBC",
            }
        };

        public static readonly RoomPrefab HallWE21 = new RoomPrefab
        {
            Name = "HallWE21",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Void Wall",
                "LH Hall Tile|",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "AAAAAAB",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "AADEDAA",
            }
        };

        public static readonly RoomPrefab HallWE22 = new RoomPrefab
        {
            Name = "HallWE22",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Lit Candle Wall 1",
            },
            Rows = new[]
            {
                "AAABCAA",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDEDD",
                "DDDDDDD",
                "DDEDDDD",
                "DEDDDDE",
                "DDDDDDD",
                "FAAAGAA",
            }
        };

        public static readonly RoomPrefab HallWE23 = new RoomPrefab
        {
            Name = "HallWE23",
            Capture = "lh1c",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Lit Candle Wall 2",
                "Space|LH Face Wall 2",
                "LH Hall Tile|",
                "Space|LH Vine Wall",
                "Space|LH Water Wall",
            },
            Rows = new[]
            {
                "ABACDAA",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "AFGAFFB",
            }
        };

        public static readonly RoomPrefab HallWE24 = new RoomPrefab
        {
            Name = "HallWE24",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABBBCBB",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "DDDDDDD",
                "BEBBABB",
            }
        };

        public static readonly RoomPrefab HallWE25 = new RoomPrefab
        {
            Name = "HallWE25",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Vine Wall",
                "Space|LH Main Wall",
                "LH Hall Tile|",
                "Space|LH Face Wall 1",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABABBBB",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "DBAEBBB",
            }
        };

        public static readonly RoomPrefab HallWE26 = new RoomPrefab
        {
            Name = "HallWE26",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "LH Hall Tile|",
                "Space|LH Lit Candle Wall 1",
                "Space|LH Vine Wall",
                "Space|LH Face Wall 2",
            },
            Rows = new[]
            {
                "ABAAAAA",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "CCCCCCC",
                "AADBEAF",
            }
        };

        public static readonly RoomPrefab HallWE27 = new RoomPrefab
        {
            Name = "HallWE27",
            Capture = "lh2",
            CaptureX = 0,
            CaptureY = 0,
            SpotX = 3,
            SpotY = 4,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "Space|LH Cracked Wall",
                "Space|LH Vine Wall",
                "Space|LH Unlit Candle Wall",
                "LH Hall Tile|",
                "LH Hall Tile Bloody|",
                "Space|LH Void Wall",
            },
            Rows = new[]
            {
                "ABAACCD",
                "EEEFEFE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEEEEE",
                "EEEFEFE",
                "EEEFFEE",
                "EEEEEEE",
                "DAAAGAA",
            }
        };

        public static readonly RoomPrefab BossPiece = new RoomPrefab
        {
            Name = "BossPiece",
            Capture = "lh1c",
            CaptureX = 158,
            CaptureY = 151,
            SpotX = 29,
            SpotY = 16,
            Cells = new[]
            {
                "|",
                "Space|LH Main Wall",
                "LH Main Tile|",
                "LH Main Tile Bloody|",
                "LH Main Tile UL|",
                "LH Main Tile U|",
                "LH Main Tile UR|",
                "LH Gem Tile|",
                "LH Main Tile L|",
                "LH Main Tile R|",
                "LH Hall Tile|",
                "LH Hall Tile|LH Boss Wall",
                "LH Main Tile BL|",
                "LH Main Tile B|",
                "LH Main Tile BR|",
            },
            Rows = new[]
            {
                "..............................AAAAAAAAAAAAAAAAAAAAAAAAA....",
                ".............................AABBBBBBBBBBBBBBBBBBBBBBBAA...",
                "............................AABBBBBBBBBBBBBBBBBBBBBBBBBAA..",
                "...........................AABBBBBBBBBBBBBBBBBBBBBBBBBBCAA.",
                "..........................AABBBBBBBBBBBBBBBBBBCBBBBBBBBCBAA",
                "..........................ABBBBBBBBBBBBBBCBBBBBBBBBBBBBBBBA",
                "..........................ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAAA.......ABBBBBBCBBBBBBBBBBBBBCBBBBBBBBBBA",
                "ADEEEEEEEEEEEEEEEFA.......ABBBBBBBGBBBBBBBBBBBBBBBGBBBBBBBA",
                "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AHBBBBBCBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AHBBCBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AHBBBCBBBBBBBBBBBIAAAAAAAAABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "JHBBBCBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "JHBBBBBBCBBBBBBBBIKJJJJJJJJBBBCBBBBBBBBBCBBBBBBBBBBBBBBBBBA",
                "JHBBCBBBBBBBBBBBBIKJJJJJJJJBBBBBBBBBBBBCBBBBBBBBBBBBBBBBBCA",
                "JHBBBBBBBBBBBBBBBIKJJJJJJJJBCBBBBBBBBBBBBBBCBBBBBBBBCBBBBBA",
                "JHBBBBBBBBBBBBBBBIKJJJJJJJJBBBBBBBCBBBBBBCBBBBBBBBBBBBBCBBA",
                "AHBBBBBBBBBBBBBBBIAAAAAAAAABBBCBBCBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AHBBBBBBBBBBBCBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBCA",
                "AHBBBBBBBBBBBBBBBIA.......ABBBBBBBBBBBBBBBCBBBBBBBBBBBBBCBA",
                "ALMMMMMMMMMMMMMMMNA.......ABBBBBBBGBBBBBBBCBBBBBBBGBBBBBBCA",
                "AAAAAAAAAAAAAAAAAAA.......ABBBBCBBBBBBBBBBBBBBBBBBBBBBBBCBA",
                "..........................ABBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBA",
                "..........................ABBBBBBBBBBBBBBCBBBBBBBBBBBBBBBBA",
                "..........................AABCBBBBBBBBBBBBBBBBBBCBBBBBCBBAA",
                "...........................AABBBBBBBBBBBBBBBBBBBBBBBBBBBAA.",
                "............................AABBBBBBBBBBBBBBBBBBBBBBBBBAA..",
                ".............................AABBBBBBBBBBCBBBBBBBBBBBBAA...",
                "..............................AAAAAAAAAAAAAAAAAAAAAAAAA....",
            }
        };

        public static readonly RoomPrefab[] Spawns = { Spawn1, Spawn2, Spawn3, Spawn4 };
        public static readonly RoomPrefab[] Treasures = { Treasure1, Treasure2, Treasure3, Treasure4 };
        public static readonly RoomPrefab[] PotRooms = { Pot1, Pot2, Pot3, Pot4 };
        public static readonly RoomPrefab[] Rooms = { Room1, Room2, Room3, Room4, Room5, Room6, Room7, Room8, Room9, Room10, Room11, Room12, Room13, Room14, Room15, Room16, Room17, Room18, Room19, Room20, Room21, Room22, Room23, Room24, Room25, Room26, Room27, Room28, Room29, Room30, Room31, Room32, Room33, Room34, Room35, Room36 };
        public static readonly RoomPrefab[] HallsNS = { HallNS1, HallNS2, HallNS3, HallNS4, HallNS5, HallNS6, HallNS7, HallNS8, HallNS9, HallNS10, HallNS11, HallNS12, HallNS13, HallNS14, HallNS15, HallNS16, HallNS17, HallNS18, HallNS19, HallNS20, HallNS21, HallNS22, HallNS23, HallNS24, HallNS25, HallNS26, HallNS27, HallNS28, HallNS29, HallNS30, HallNS31 };
        public static readonly RoomPrefab[] HallsWE = { HallWE1, HallWE2, HallWE3, HallWE4, HallWE5, HallWE6, HallWE7, HallWE8, HallWE9, HallWE10, HallWE11, HallWE12, HallWE13, HallWE14, HallWE15, HallWE16, HallWE17, HallWE18, HallWE19, HallWE20, HallWE21, HallWE22, HallWE23, HallWE24, HallWE25, HallWE26, HallWE27 };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
