namespace wServer.realm.worlds
{
    public static class AncientRuinsPrefabs
    {
        public static readonly int[] HallLengths = { 8, 8, 8, 8, 8, 8, 9, 9, 9, 9, 9, 9, 9, 9, 9, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 11, 11, 11, 11, 12 };

        public static readonly RoomPrefab Room1 = new RoomPrefab
        {
            Name = "Room1",
            Capture = "ar1",
            CaptureX = 62,
            CaptureY = 82,
            SpotX = 8,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile|Ancient Ruins Deadcor",
                "Ancient Ruins Tile 2|Ruins Knight",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Quicksand No Sink|Ruins Vulture",
                "Ancient Ruins Quicksand|Ruins Vulture",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABBCDBBBBBDDDDCBA",
                "ABBDDBBBBBDDCDBBA",
                "ABBDDDBBBBDDDDDBA",
                "ABBBDDEBBBBDFDDBA",
                "ABBBDDBBBBBDDDDBA",
                "ABBBDDBBBBBFFDDBA",
                "ABBBDDBBBBGDFFDHA",
                "ABBBDDDBBBBDDFDBA",
                "ABBBDDDBBBBDFFCBA",
                "ABBBDDDHBBBDDFDDA",
                "ABBBDDDBBBBDDDDDA",
                "ABBIBJFBBBBBDDKFA",
                "ABBBBDDBBGBBDDDDA",
                "ABBBBDDBBBBBDDDFA",
                "ABBBBDDBBBBBDDDDA",
                "ABBBBDDDBBBBDDDDA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room2 = new RoomPrefab
        {
            Name = "Room2",
            Capture = "ar1",
            CaptureX = 63,
            CaptureY = 63,
            SpotX = 7,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|Ruins Paladin",
                "Ancient Ruins Quicksand|Ruins Vulture",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAA",
                "ABBCCCCDCBBBCA",
                "ACBBECCFCGBBBA",
                "ACCBBBCCCCHBBA",
                "ACCCCBGCCGICBA",
                "ACDDCCBBBCCCDA",
                "ABCCCCCBBBGGCA",
                "ABBCCCCCEBBCCA",
                "ABBBBCCCCCBJCA",
                "AKBBGLCCCCCJBA",
                "ACBBBBBCCCCCDA",
                "AAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room3 = new RoomPrefab
        {
            Name = "Room3",
            Capture = "ar1",
            CaptureX = 79,
            CaptureY = 54,
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Plate Tile|Ruins Monolith",
                "Ancient Ruins Big Square Tile|Ruins Knight",
                "Ancient Ruins Small Squares Tile|",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Big Square Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Knight",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
            },
            Rows = new[]
            {
                ".....AAAAAAAAAA.....",
                ".....ABCDEEDBBA.....",
                "...AAABBDEEDBBAAA...",
                "..AAEEBBDEEDBBEEAA..",
                "..AEECBBDEEDBBEEEA..",
                "AAAEEAAADEEFAAAEEAAA",
                "AGBBBAHDDIIDDHABBBBA",
                "ABBJBADDIIIIDDABBBBA",
                "ADDDDDDIIIIIIDDDDDDA",
                "AEEEEEKIIIIIIIEEEEEA",
                "AEEEEEIIIIIIIIEEEEEA",
                "ADCDDLDIIIIIIDDDDDDA",
                "ABBBBADDIIIIDDABBBBA",
                "ABBBBAHDDIIDDHABBBBA",
                "AAAEEAAADEEDAAAEEAAA",
                "..AEEEBBDEEDBBEEEA..",
                "..AAEEBBDEEDBBEEAA..",
                "...AAABBDEEDBBAAA...",
                ".....ABBDEEDBBA.....",
                ".....AAAAAAAAAA.....",
            }
        };

        public static readonly RoomPrefab Room4 = new RoomPrefab
        {
            Name = "Room4",
            Capture = "ar1",
            CaptureX = 83,
            CaptureY = 107,
            SpotX = 6,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Small Squares Tile|",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Big Square Tile|Ruins Elemental",
                "Ancient Ruins Brick Tile|Ruins Knight",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABBBCDDDDCBA",
                "AEEBCDDFDCGA",
                "AEEBCDDDDHBA",
                "AEEBCDDDDCBA",
                "ABBBCDDDDCBA",
                "ACCCCDDDDCBA",
                "ADDDDDDDDCBA",
                "AIDDDDDDDCBA",
                "AIDDDDDDDCBA",
                "AFDDDDDDDCGA",
                "ACCCCDDDDCBA",
                "ABBBCDDDDCBA",
                "AEEBCDDDDCBA",
                "AGEBCDDDDCBA",
                "AEEBCDDDGCJA",
                "ABBBCDDDDKBA",
                "AAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room5 = new RoomPrefab
        {
            Name = "Room5",
            Capture = "ar1",
            CaptureX = 85,
            CaptureY = 82,
            SpotX = 6,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Quicksand|Ruins Warrior",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Quicksand|Ruins Paladin",
                "Ancient Ruins Quicksand|Ruins Vulture",
                "Ancient Ruins Tile 2|Ruins Knight",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAA",
                "ABCCCDCECDDCA",
                "AFCCFDDCCCDCA",
                "ABCCGBBCCCBBA",
                "ABCCCCDCCCDDA",
                "ADBCCCDCCCDDA",
                "ABBCHCDCCCDDA",
                "ADBCCCDCCCGIA",
                "ADBCCEJDCFCDA",
                "ABBKCCDLCJCDA",
                "ABDCCCDDCCCDA",
                "ABDCCCDDCCCDA",
                "ABBCCCDDCCCDA",
                "ADBCCCDJCCCDA",
                "ADBCCCFMCCCDA",
                "ADBCCNDDCCCDA",
                "AAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room6 = new RoomPrefab
        {
            Name = "Room6",
            Capture = "ar1",
            CaptureX = 85,
            CaptureY = 134,
            SpotX = 7,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand|Ruins Vulture",
                "Ancient Ruins Quicksand No Sink|Ruins Warrior",
                "Ancient Ruins Quicksand|Ruins Knight",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAA",
                "ABCCDDDDDCBBBA",
                "ADBCDDDDDDBBBA",
                "ADBCEDDDDDBBBA",
                "AFBGCDDDDDDBBA",
                "ADDBHDDEDDDBBA",
                "ADDIBDDJDDDDBA",
                "ADDBBGDDDKDDBA",
                "ADDDBBDDDDLDDA",
                "ADDDBBBDDDMEDA",
                "ADDEDBBDFDDDDA",
                "ADDDDBBBDDDDDA",
                "AFEDMDBBBDDDDA",
                "AIDDDDBBCDDDDA",
                "ABLDDDDBBBDDLA",
                "AAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room7 = new RoomPrefab
        {
            Name = "Room7",
            Capture = "ar1",
            CaptureX = 87,
            CaptureY = 158,
            SpotX = 8,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile 2|Ruins Scorpion",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|Ruins Paladin",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Tile 2|Ruins Knight",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAA",
                "ABBCCBBBBBDDBBBA",
                "ABBCCBBBBBCCBEBA",
                "ABBCCBBBBBCCFBBA",
                "ABBCCGBBBECCBBBA",
                "ABBCCHBBBBCCBBBA",
                "ABBCCBBBBBCHBBIA",
                "ABBDCBBJBBCHBBBA",
                "ABBCCBBBKBCHBBBA",
                "ABBCCBBBBJDCBBBA",
                "ABBBCBBBBHCCBBBA",
                "ABBBCBBBBLCCGBBA",
                "ABBBCBBBBBCCBBBA",
                "ABBBCLBBBBCCBBBA",
                "AAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Boss1 = new RoomPrefab
        {
            Name = "Boss1",
            Capture = "ar1",
            CaptureX = 107,
            CaptureY = 52,
            SpotX = 10,
            SpotY = 11,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Small Squares Tile|",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Pillars",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Small Squares Tile|Ruins Boss Golem",
                "Ancient Ruins Quicksand|Ruins Elemental",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAAAAAA",
                "ABCCCCCCCCCCCCCCCCCCBA",
                "ACCDDDDDDDDDDDDDDDDCCA",
                "ACDDDDDDDDDDDDDDDDDDCA",
                "ACDDDEEEEEEEEEEEEDDDCA",
                "ACDDEEEFFFFFFFFEEEDDCA",
                "ACDDEEGEFFFFFFEGEEDDCA",
                "ACDDEFEEEEEEEEEEFEDDCA",
                "ACDDEFFEEHHHHEEFFEDDCA",
                "ACDDEFFEHHHHHHEFFEDDCA",
                "ACDDEFFEHHBBHHEFFEDDCA",
                "ACDDEFFEHHIBHHEFFEDDCA",
                "ACDDEFFEHHHHHHEFFEDDCA",
                "ACDDEFFEEHHHHEEFFEDDCA",
                "ACDDEFEEEEEEEEEEFEDDCA",
                "ACJDEEGEFFFFFFEGEEDDCA",
                "ACDDEEEFFFFFFFFEEEDDCA",
                "ACDDDEEEEEEEEEEEEDDDCA",
                "ACDDDDDDDDDDDDDDDDDDCA",
                "ACCDDDDDDDDDDDDDDDDCCA",
                "ABCCCCCCCCCCCCCCCCCCBA",
                "AAAAAAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room8 = new RoomPrefab
        {
            Name = "Room8",
            Capture = "ar1",
            CaptureX = 107,
            CaptureY = 83,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Big Square Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Brick Tile|Ruins Paladin",
                "Ancient Ruins Brick Tile|Ruins Antlion",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Scorpion",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABBBBBCBBBBDBBBBA",
                "AEFEEEEEEDEEEEEBA",
                "AEEEEEEEEEEEGEDBA",
                "ADEEEEEEHEHEEEEBA",
                "AEEEEEEEEDEEEEEBA",
                "ABBBBBBBCBBEEEEBA",
                "AIIIIIIIIIBEEEEBA",
                "AAAAAAAAAIBEEEEBA",
                "........AIBEEEEBA",
                "........AIBEEEEBA",
                "........AIBEEEEBA",
                "........AIBEEEEBA",
                "........AIJEEEEBA",
                "........AIBEEEEBA",
                "........AIBEEEEBA",
                "........AAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room9 = new RoomPrefab
        {
            Name = "Room9",
            Capture = "ar1",
            CaptureX = 109,
            CaptureY = 162,
            SpotX = 7,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Tile 2|Ruins Paladin",
                "Ancient Ruins Tile|Ancient Ruins Deadcor",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Tile 2|Ruins Knight",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|Ruins Antlion",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAA",
                "ABBCCCDEBBBBBA",
                "ABFCCCBBBBBBGA",
                "AFBCCCCHEBIBBA",
                "ABBCCCCBBJIBBA",
                "ABBCCCCBBKBBBA",
                "ABBCCCCBBBBBBA",
                "ABBCCCLBBBBBBA",
                "ABBCCCCBBBDBBA",
                "ABBMCCLLBEBBBA",
                "ABBLLLLLBBBBBA",
                "ABBCCCLCBBBBBA",
                "AAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room10 = new RoomPrefab
        {
            Name = "Room10",
            Capture = "ar1",
            CaptureX = 113,
            CaptureY = 108,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Pillars",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|Ruins Elemental",
                "Ancient Ruins Brick Tile|Ruins Warrior",
            },
            Rows = new[]
            {
                ".AAAAAAAAAAAAAA.",
                "AABCDEEEEEEDFBAA",
                "ABABCEEEGEECBABA",
                "ACBABDEEEEDBABCA",
                "ADHBBCEEEECBBCDA",
                "AIEDCDJEEEDCDEEA",
                "AEEEEEIEGEEEEEEA",
                "AEEIEEEEEEEEEEEA",
                "AEEGEEEEEEEEIEEA",
                "AEEEEEEEEEEEEEEA",
                "AEEDCDEEEEDIDEEA",
                "ADCBBCEEEECBBCDA",
                "ACBABDEEEEDBABCA",
                "AIABCEEEEEECBABA",
                "AABCDEKEGEEDCBAA",
                ".AAAAAAAAAAAAAA.",
            }
        };

        public static readonly RoomPrefab Room11 = new RoomPrefab
        {
            Name = "Room11",
            Capture = "ar1",
            CaptureX = 129,
            CaptureY = 165,
            SpotX = 6,
            SpotY = 6,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Tile 2|Ruins Knight",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Tile 2|Ruins Paladin",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand No Sink|Ruins Antlion",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Tile 2|Ruins Warrior",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABBCBBBDBBEA",
                "ABFBBBBBBBGA",
                "AHBBBBBBCGGA",
                "ABBBBBFBBGGA",
                "AIBFBBBBGGGA",
                "AJBBBJBGGEEA",
                "ABBBBBBGGEKA",
                "ALBBBBEEEEBA",
                "AMBBJJEGEGBA",
                "ABBBBGGGKBBA",
                "AAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Spawn1 = new RoomPrefab
        {
            Name = "Spawn1",
            Capture = "ar1",
            CaptureX = 143,
            CaptureY = 187,
            SpotX = 9,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Gold Tile|",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBBBBBBBA",
                "ABBBBBBCCCCBBBBBBA",
                "ABBAABCCCCDDBAABBA",
                "ABEAABDBBBBCBAABBA",
                "ABBBBBBBBBBBBBBBBA",
                "ABBCCBFBDCBFBCCBBA",
                "ABCDBBBCBBCBBBDCBA",
                "ABCCBBDBBBBCBBCCBA",
                "ABCCBBCBBBBCBBDCBA",
                "ABDCBBBCBBDBBBCCBA",
                "ABBCCBFBCCBFBCDBBA",
                "ABBBBBBBBBBBBBBBBA",
                "ABBAABCBBBBCBAABBA",
                "ABBAABCCCDCCBAABBA",
                "ABBBBBBCCCCBBBBBBA",
                "ABBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room12 = new RoomPrefab
        {
            Name = "Room12",
            Capture = "ar1",
            CaptureX = 145,
            CaptureY = 145,
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|Ruins Scorpion",
                "Ancient Ruins Quicksand No Sink|Ruins Warrior",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand|Ruins Knight",
                "Ancient Ruins Sandy Tile|",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAA",
                "ABCBBDDBBBBDDBA",
                "ABBBBDDBBEBFDDA",
                "ABBBBDDBBBBDDDA",
                "ABBBBGDBBBBGCDA",
                "ABBBBGDBBBBDDCA",
                "ABBHBDGBBBBIGCA",
                "ABBBBGDBBBBDDDA",
                "AHBJBDDBBBBGDGA",
                "ABBBBDDBBBBGGGA",
                "AHBBBGDBBBBDHDA",
                "ABBBHGDBBBBBDDA",
                "ABBBEDDBBBBBGDA",
                "ABHBEDDBBBBBGDA",
                "AAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room13 = new RoomPrefab
        {
            Name = "Room13",
            Capture = "ar1",
            CaptureX = 149,
            CaptureY = 167,
            SpotX = 9,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|Ruins Vulture",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand|Ruins Knight",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Quicksand|Ruins Paladin",
                "Ancient Ruins Tile 2|Ruins Monolith",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Tile 2|Ruins Paladin",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAA",
                "ABCCCDCEFECCCCEEEA",
                "AGCHCCCGECICCCGGEA",
                "ACCJCCEEECCCCCEEGA",
                "ACCCCCEEECCCCKGGCA",
                "ACCHCCLGCCMCCCEECA",
                "ACICCGEGCCCCCGEECA",
                "ACCCNGGCCCCCCGEDOA",
                "ACCCGGECCHDCCEGNCA",
                "APCEEGCCCCCCEEECCA",
                "ACGEGCCCCCCEEECCOA",
                "AEEGCCCCCCCNEECCCA",
                "AEECCCCCCCGEEJCCCA",
                "AAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room14 = new RoomPrefab
        {
            Name = "Room14",
            Capture = "ar1",
            CaptureX = 168,
            CaptureY = 142,
            SpotX = 10,
            SpotY = 10,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Small Squares Tile|",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Sand Tile|Ancient Ruins Decor",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Scorpion",
                "Ancient Ruins Plate Tile|Ruins Warrior",
            },
            Rows = new[]
            {
                ".....AAAAAAAAAA.....",
                ".....ABBCDDCBBA.....",
                "...AAABECFDCBBAAA...",
                "..AADDBBCDDCBBDDAA..",
                "..ADDDBBCDDCBBDDDA..",
                "AAADDAAACDDCAAADDAAA",
                "ABBBBAGCCHHCCGABBBBA",
                "ABBBBACCHHHHCCABBBBA",
                "ACCCCCCHHHHHHCCCCCCA",
                "ADDDDDHHHHHHHHDDDDDA",
                "ADDDDDHHHHHHHIDDDDDA",
                "ACCCCCCHHHHHHCCCCCCA",
                "ABBBBACCHHHHCCABBBBA",
                "ABBBBAGCCHHCCGABBBBA",
                "AAADDAAAEDDJAAADDAAA",
                "..ADDDEBCFDCKBDDDA..",
                "..AADDBBCDDCBBDEAA..",
                "...AAABBCDDCBBAAA...",
                ".....ABBCDDLBBA.....",
                ".....AAAAAAAAAA.....",
            }
        };

        public static readonly RoomPrefab Room15 = new RoomPrefab
        {
            Name = "Room15",
            Capture = "ar1",
            CaptureX = 175,
            CaptureY = 163,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Plate Tile|Ruins Cactus",
                "Ancient Ruins Sand Tile|Ruins Elemental",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Pillars",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Brick Tile|Ruins Paladin",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ruins Warrior",
            },
            Rows = new[]
            {
                ".AAAAAAAAAAAAAA.",
                "AABCDEFFFFGDHIAA",
                "AIAIHFFFFEFHIAIA",
                "AEIAIDFJFFDIAIHA",
                "ADHIIEFFFFHIIHDA",
                "AFFDHDFFFFDHDFFA",
                "AFFFFFFFFFFFFFFA",
                "AKFFFFFFFFFFFFFA",
                "AFFFFFFFFFFFFFFA",
                "AFFFFFFFFFFFFFFA",
                "AFFDHDGFFFDHDFFA",
                "ADHIIHFFFFHIEHDA",
                "AHIAIDFFFFDIAIHA",
                "AIAIHFJFFFFHIAIA",
                "AAIHDFJFFFFDHIAA",
                ".AAAAAAAAAAAAAA.",
            }
        };

        public static readonly RoomPrefab Star1 = new RoomPrefab
        {
            Name = "Star1",
            Capture = "ar1",
            CaptureX = 178,
            CaptureY = 187,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile|",
                "Ancient Ruins Tile|Ancient Ruins Deadcor",
                "Ancient Ruins Gold Tile|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Pedestal Tile|Ruins Lamp",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBBCBBBA",
                "ABDBBBBBBBBBBBDBA",
                "ABBEEEBBDBBEEEBBA",
                "ABBFEEEBBBFEEEBBA",
                "ABBEEAABBBAAEEBBA",
                "ABBBEABBBBBAFGBBA",
                "ABBBBBBDBDBBBBBBA",
                "ABBDBBBBHBBBBDBBA",
                "ABBBBBBDBDBBBBBBA",
                "ABBBEABBBBBAEBCBA",
                "ABBFEAABBBAAEEBBA",
                "ABBEEFEBBBEEEEBBA",
                "ABBFEEBBDBBEEEBBA",
                "ABDBBBBBBBBBBBDBA",
                "ABBBBBBBBBBBBBCBA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Spawn2 = new RoomPrefab
        {
            Name = "Spawn2",
            Capture = "ar2",
            CaptureX = 65,
            CaptureY = 66,
            SpotX = 9,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Gold Tile|",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBBBBBBBA",
                "ABBBBBBCCCDBBBBBBA",
                "ABBAABCCCCCCBAABBA",
                "ABBAABCBBBBCBAABBA",
                "ABBBBBBBBBBBBBBBBA",
                "AEBCCBFBCCBFBCCBBA",
                "ABCCBBBCBBCBBBCCBA",
                "ABCDBBCBBBECBBCCBA",
                "ABCCBBDBBBBDBBCCBA",
                "ABCCBBBCBBCBBBCCBA",
                "ABBCCBFBCCBFBCCBBA",
                "ABBBBBBBBBBBBBBBBA",
                "ABBAABCBBBBCBAABBA",
                "ABBAABCDDCCCBAABBA",
                "ABBBBBBDCCCBBBBBBA",
                "ABBBBBBBBEBBBBBBBA",
                "AAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room16 = new RoomPrefab
        {
            Name = "Room16",
            Capture = "ar2",
            CaptureX = 76,
            CaptureY = 93,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Sand Tile|Ruins Paladin",
                "Ancient Ruins Sand Tile|Ruins Elemental",
                "Ancient Ruins Sand Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
                "Ancient Ruins Brick Tile|Ruins Elemental",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABCCCCBDDDDEEFEEA",
                "ABCCCCBDDDEEEEGEA",
                "ABCCCCBDDDEEEEEHA",
                "ABCCCCBDDEEEEEEEA",
                "ABCCCCBDDEEEEEHEA",
                "ABCCCIBDEEEEEEEEA",
                "ABCCCCBAAAEEEEEEA",
                "ABJCCCBA.AEEEEEEA",
                "ABCCCCBAAAEEEEEEA",
                "ABCCCCBBBBBBEEEEA",
                "ABCCCCCCCJCCCCEEA",
                "ABCCCCCCCCCCCCCCA",
                "AKCCCCCCCCCJCCCCA",
                "ABCCCCCCCCCCLCCCA",
                "ABBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room17 = new RoomPrefab
        {
            Name = "Room17",
            Capture = "ar2",
            CaptureX = 95,
            CaptureY = 71,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Pillars",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ruins Monolith",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Scorpion",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|Ruins Elemental",
                "Ancient Ruins Plate Tile|Ruins Scorpion",
            },
            Rows = new[]
            {
                ".AAAAAAAAAAAAAA.",
                "AABCDEFGGGGDCBAA",
                "ABAHCGGGGGGIBABA",
                "ACBABDGGGGDBABCA",
                "ADCBBCGGGGCBBCDA",
                "AGGDCDGGGGDCDGGA",
                "AGGGGGGGGGGGGGGA",
                "AJGGGGGGGGGGGGGA",
                "AGGGGGGGGGGGGGGA",
                "AGGGGGGGGGGGGGGA",
                "AGGDCDJGGGDCDGGA",
                "ADCBBCGKGGCBBCDA",
                "ACBABDGGGGDBABCA",
                "ALABCGGGGGGCBABA",
                "AABCDGGGGGGDCBAA",
                ".AAAAAAAAAAAAAA.",
            }
        };

        public static readonly RoomPrefab Room18 = new RoomPrefab
        {
            Name = "Room18",
            Capture = "ar2",
            CaptureX = 101,
            CaptureY = 94,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile 2|Ruins Paladin",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|Ruins Warrior",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAA",
                "ABBBBBCCCCCBBBBA",
                "ABDBBBBCCCCCBBBA",
                "ABEBBBBBCEFCCCBA",
                "ABBBBBBBBCCCCCCA",
                "ABBBBBBBBBCCCCCA",
                "AGBBBBBBBBBCCFCA",
                "ACDBEEBBBBBBBCCA",
                "ACBBBBBBBBBBBHBA",
                "ACCBBBBIBBBBBJBA",
                "ACCBBBBBBBBBBJBA",
                "ACCCBIBBBBBBBBBA",
                "ACCCCBBBBBBBBBBA",
                "ACCCCBBBBBBBBBBA",
                "ACCCCCBBBBGBBBIA",
                "AAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room19 = new RoomPrefab
        {
            Name = "Room19",
            Capture = "ar2",
            CaptureX = 105,
            CaptureY = 119,
            SpotX = 6,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Decor",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Plate Tile|Ruins Scorpion",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Knight",
                "Ancient Ruins Brick Tile|Ruins Paladin",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABBBCDDDBBBA",
                "ABEBDDDDBEBA",
                "ABBBDDDDBBBA",
                "AFBFDDDDGBHA",
                "AFBFDDDHFBFA",
                "AFBIDDDDFBFA",
                "AFBIDDDDFBFA",
                "AFBFDDDDFJFA",
                "AFBFKDDCGBFA",
                "AFBFDDCDFBCA",
                "AFBFDDDDFBFA",
                "AFBFDDDDFBFA",
                "ABBBDDDLBBBA",
                "ABEBDDDDBEBA",
                "ABBBDDDDBBBA",
                "AAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room20 = new RoomPrefab
        {
            Name = "Room20",
            Capture = "ar2",
            CaptureX = 105,
            CaptureY = 146,
            SpotX = 6,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Plate Tile|Ruins Monolith",
                "Ancient Ruins Plate Tile|Ruins Antlion",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABBBCCCCBBBA",
                "ABDBCCCCBDBA",
                "ABBBCECCBBBA",
                "AFBFECCCFBGA",
                "AFBFCCCCFBFA",
                "AGBFCCCCFBFA",
                "AFBHCCCCFBFA",
                "AFBICCCCFBFA",
                "AFBFCCECFBFA",
                "AFBFCCCJFBFA",
                "AFEFCCECFBFA",
                "AFBFCCCCFBHA",
                "AEBBCCJCBBBA",
                "ABDBCCCCBDBA",
                "ABBBCCCCBBBA",
                "AAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room21 = new RoomPrefab
        {
            Name = "Room21",
            Capture = "ar2",
            CaptureX = 118,
            CaptureY = 72,
            SpotX = 7,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|Ruins Paladin",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Tile 2|Ruins Scorpion",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|Ruins Knight",
                "Ancient Ruins Sandy Tile|",
                "Ancient Ruins Quicksand|Ruins Antlion",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAA",
                "ABCDCEEEFEEEEEA",
                "ACCCCEEEDEEEEEA",
                "ACCCEEEEEEEEEEA",
                "AECEEFEEEEEEEEA",
                "AGEEEEEEEEEEEEA",
                "AEDEEEEEEEHEEEA",
                "AEEEEEEEEEEDECA",
                "AIEEJEEEEEEEEKA",
                "AEEEEEEEEEEELCA",
                "AEEEEEEEEEEECCA",
                "AIEEMEEEEEEICIA",
                "AEEEEEEEEEKNCCA",
                "AAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room22 = new RoomPrefab
        {
            Name = "Room22",
            Capture = "ar2",
            CaptureX = 120,
            CaptureY = 92,
            SpotX = 7,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|Ruins Antlion",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Quicksand No Sink|Ruins Antlion",
                "Ancient Ruins Sandy Tile|Ancient Ruins Deadcor",
                "Ancient Ruins Tile|Ancient Ruins Deadcor",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAA",
                "ABBBBBBCBBBDDA",
                "ABBBBBBBBEDDDA",
                "ABCBBBBBDDFDDA",
                "ABBBBBEDDDDDBA",
                "ABBBDEEEDEEBBA",
                "ACDDDDDEDDBBBA",
                "ADDDDDEEBBBBBA",
                "ADDDEEEBBBGBBA",
                "ADEHEBBBBBBBBA",
                "AEBBBBBBBBBIBA",
                "ABBCCBBBBBBBBA",
                "ABBCBBBBBBBBBA",
                "ABBBBBBBBBBBBA",
                "AJBBBBBBBBBBBA",
                "ABBBBBBBJBBBBA",
                "ABBBBBBBBBBBBA",
                "AAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room23 = new RoomPrefab
        {
            Name = "Room23",
            Capture = "ar2",
            CaptureX = 120,
            CaptureY = 117,
            SpotX = 8,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Quicksand|Ruins Vulture",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|Ruins Warrior",
                "Ancient Ruins Tile 2|Ruins Antlion",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABCBBBBBBBDBBBBBA",
                "ABBBBBBBBBBBBBBBA",
                "ABBBBBBBBBBBBBBBA",
                "ABBBBEBBBDBBBBBBA",
                "ABFGGHCGGBBBBBBBA",
                "AHGGGCGGGGGHCBBBA",
                "AGDGGIGCGDGHGGGBA",
                "ABJBBBBBBBGGGGGGA",
                "ABBBBBBBBBBBBBGGA",
                "ABBBBBBBBBBCBBBBA",
                "ABBBBBBBBBBBBBBBA",
                "ADGGGGGGGDDBBBBBA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room24 = new RoomPrefab
        {
            Name = "Room24",
            Capture = "ar2",
            CaptureX = 139,
            CaptureY = 151,
            SpotX = 8,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|Ruins Knight",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Tile 2|Ruins Monolith",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABBBBCDBBBBBDDBBA",
                "ABEBBCCFBBBBCCBBA",
                "AGBBBCDBBBBFDDBHA",
                "ABIBBCDBBBBDDDBBA",
                "ABBBBJDBJBBDDDBBA",
                "ABBBDCDBBBBDDDBBA",
                "ABBBDCDBBBGDDFBBA",
                "AHBBDCDBBBBDDBJBA",
                "AHBBDCFBBBBDDBBBA",
                "ABKBCCCBBBBDDBBBA",
                "ABBBFDBKBBBDFBBBA",
                "ABBBDDBBBBBDDJBBA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room25 = new RoomPrefab
        {
            Name = "Room25",
            Capture = "ar2",
            CaptureX = 140,
            CaptureY = 63,
            SpotX = 7,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile|Ancient Ruins Deadcor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile 2|Ruins Paladin",
                "Ancient Ruins Quicksand|Ruins Elemental",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Tile 2|Ruins Knight",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Flower Tile|",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAA",
                "ABCCCDCCCBBBBBA",
                "ABBBCCCCCCBBBBA",
                "ABEBBBCCCCCCBBA",
                "ABBFBEBCCGCCCBA",
                "ABBBBBBBBCCCCCA",
                "AEBBBBBBBBBHCCA",
                "ABBBBBIBBBBBCCA",
                "ABBBBBBBBBBBBBA",
                "ABEBBBBBBBBBBBA",
                "ABBBBBBBBBBHBBA",
                "ABBJBBBBDBBBBBA",
                "ABBBBBBBBBBBBBA",
                "ABBBBBBBBBBBKBA",
                "ALBBBBBDBBBBBBA",
                "AAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room26 = new RoomPrefab
        {
            Name = "Room26",
            Capture = "ar2",
            CaptureX = 140,
            CaptureY = 79,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ruins Monolith",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ruins Elemental",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBCBDBBA",
                "AEEEEEFEEEEEEEEBA",
                "AEEEEEEEEEEEEEEBA",
                "AEEEEEEEEEEEEEEBA",
                "AEEEEEEEFEEEEGEBA",
                "ABBBBBBBBCBEEEEBA",
                "AHHHHHHHHHBEEEEBA",
                "AAAAAAAAAHBEEDEBA",
                "........AHBEEEEBA",
                "........AHBGEEEBA",
                "........AHBEEEEBA",
                "........AHBEEFEBA",
                "........AHBEEEEBA",
                "........AHBDEEEBA",
                "........AHBEIEEBA",
                "........AAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room27 = new RoomPrefab
        {
            Name = "Room27",
            Capture = "ar2",
            CaptureX = 145,
            CaptureY = 129,
            SpotX = 9,
            SpotY = 7,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Flower Tile|",
                "Ancient Ruins Tile 2|Ruins Vulture",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile|Ancient Ruins Pillars",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAA",
                "ABBBCDCCCCCCCCBBBA",
                "ACBBBBCCCCCCCCCBEA",
                "ACCCBBBBCCCCFCCCBA",
                "ACCCCBEEBBCCCCCCCA",
                "ACCCCCCBBBBCGCCCCA",
                "ACCCCCCCCHHBCCCICA",
                "ABCCCCCCCCBBBCCCCA",
                "ABBBCCCCCCCHBHCCCA",
                "ACBBBCCCCCCCBBECCA",
                "ACCBBBCGCCCCBEECCA",
                "ACCDBBBCCCCCCEEECA",
                "ACCCBBBCCCDCCEBHCA",
                "ACCCCBBECCCCCCDBCA",
                "AAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room28 = new RoomPrefab
        {
            Name = "Room28",
            Capture = "ar2",
            CaptureX = 147,
            CaptureY = 104,
            SpotX = 6,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
                "Ancient Ruins Big Square Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Brick Tile|Ruins Vulture",
                "Ancient Ruins Big Square Tile|Ruins Paladin",
                "Ancient Ruins Small Squares Tile|Ancient Ruins Decor",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Plate Tile|Ruins Warrior",
                "Ancient Ruins Plate Tile|Ruins Knight",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAA",
                "ABCDEEEFDDDA",
                "AGHDEEEEDHDA",
                "ADDDEEEEDIDA",
                "AJDJEEEEKDJA",
                "AJDJEEIEJDJA",
                "AJDJEEEEJDJA",
                "AJDJEEEEJDJA",
                "AJDJEEEEJDJA",
                "AJDJEEEEJDJA",
                "AJDJEEIEJDJA",
                "AJDJEEEEJDJA",
                "ALDJEFEEJDJA",
                "ADDDEEEEDDIA",
                "ADHDEEMEDHDA",
                "ADDDEEEEDDDA",
                "AAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Boss2 = new RoomPrefab
        {
            Name = "Boss2",
            Capture = "ar2",
            CaptureX = 147,
            CaptureY = 172,
            SpotX = 10,
            SpotY = 11,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Tile|",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Gold Tile|Ancient Ruins Pillars",
                "Ancient Ruins Gold Tile|",
                "Ancient Ruins Tile 2|Ruins Boss Golem",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAAAAAAA",
                "ABBBBBBBBBBBBBBBBBBBBA",
                "ABBCCCCCCCCCCCCCCCCBBA",
                "ABCCCCCCCCCCCCCCCCCCBA",
                "ABCCCDDDDDDDDDDDDCCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCDDEDDDDDDDDEDDCCBA",
                "ABCCDDDDDDFFDDDDDDCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCDDDFDDDDDDFDDDCCBA",
                "ABCCDDDFDDGDDDFDDDCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCDDDDDDFFDDDDDDCCBA",
                "ABCCDDEDDDDDDDDEDDCCBA",
                "ABCCDDDDDDDDDDDDDDCCBA",
                "ABCCCDDDDDDDDDDDDCCCBA",
                "ABCCCCCCCCCCCCCCCCCCBA",
                "ABBCCCCCCCCCCCCCCCCBBA",
                "ABBBBBBBBBBBBBBBBBBBBA",
                "AAAAAAAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room29 = new RoomPrefab
        {
            Name = "Room29",
            Capture = "ar2",
            CaptureX = 163,
            CaptureY = 72,
            SpotX = 8,
            SpotY = 9,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Brick Tile|Ruins Warrior",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Big Square Tile|Ruins Knight",
                "Ancient Ruins Plate Tile|Ruins Knight",
                "Ancient Ruins Sand Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAA",
                "ABBBBBBBBBCCCCCA",
                "ADDDDDDDDDCCCCCA",
                "ADDDDDDDDDCCCCBA",
                "ADEDDDDDDCCCCCBA",
                "ADDDDDDDDCCCCCBA",
                "ABBBBBFDDCCCCGBA",
                "AFGGGFDDCCCCCBHA",
                "ABBBGBDFCCCCCFDA",
                "ABIGGBDCCCCJDDDA",
                "ABGBBBDCCCCCDDDA",
                "ABGGGBCCCCCDDDDA",
                "ABBBGBCCCCBBBBFA",
                "ABGGGCCCCCBGGGBA",
                "ABGBJCCCCDBGBGBA",
                "ABGCCCCCDKBGGGBA",
                "ABCCJCCCDDBBBBBA",
                "AAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room30 = new RoomPrefab
        {
            Name = "Room30",
            Capture = "ar2",
            CaptureX = 169,
            CaptureY = 129,
            SpotX = 6,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Wall",
                "Ancient Ruins Quicksand|",
                "Ancient Ruins Tile 2|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Tile|Ancient Ruins Decor",
                "Ancient Ruins Tile 2|Ruins Antlion",
                "Ancient Ruins Quicksand No Sink|",
                "Ancient Ruins Tile 2|Ruins Warrior",
                "Ancient Ruins Flower Tile|Ancient Ruins Pillars",
                "Ancient Ruins Quicksand|Ruins Knight",
                "Ancient Ruins Quicksand|Ruins Vulture",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAA",
                "ABCCCCCBBCCCA",
                "ABBCCCCDBECFA",
                "AGGCCCCGGDCCA",
                "AGBCCCHGBCCCA",
                "AIBCCCCBJCCCA",
                "ABBCCCCBCCCCA",
                "ABBDDCCBCCCCA",
                "ABBCCCCGCCCGA",
                "ACBCCECKFCCBA",
                "ACGCCCCBCCCBA",
                "ACGCCCBGCCCEA",
                "AEBCCCBGCCCBA",
                "ACGCCCBBCCCBA",
                "ACBBECBBCCDBA",
                "ACBGCCEDCCCBA",
                "AAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab Room31 = new RoomPrefab
        {
            Name = "Room31",
            Capture = "ar2",
            CaptureX = 173,
            CaptureY = 154,
            SpotX = 8,
            SpotY = 8,
            Cells = new[]
            {
                "|",
                "Composite|Ancient Ruins Ornate Wall",
                "Ancient Ruins Big Square Tile|",
                "Ancient Ruins Brick Tile|",
                "Ancient Ruins Plate Tile|",
                "Ancient Ruins Sand Tile|",
                "Ancient Ruins Sand Tile|Ruins Cactus",
                "Ancient Ruins Plate Tile|Ancient Ruins Decor",
                "Ancient Ruins Plate Tile|Ruins Vulture",
                "Ancient Ruins Sand Tile|Ancient Ruins Decor",
                "Ancient Ruins Brick Tile|Ruins Knight",
                "Ancient Ruins Brick Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ancient Ruins Decor",
                "Ancient Ruins Big Square Tile|Ruins Warrior",
            },
            Rows = new[]
            {
                "AAAAAAAAAAAAAAAAA",
                "ABCCCCBDDDDEEEEEA",
                "ABCCCCBDDDEEEEEEA",
                "ABCCCCBDDDEEEEEEA",
                "ABCCCCFDGEEEEEEEA",
                "ABCCCCBDHEEEIEEEA",
                "ABCCCCBDEEFEEEEEA",
                "ABCCCCBAAAEEEEEEA",
                "ABCCCCBA.AEEEEEEA",
                "ABCCCCFAAAEEEEEIA",
                "ABCCCCBBBBBBEEEEA",
                "ABCCCCCCCCCCCCEEA",
                "ABCCCCCCCCCCCCCCA",
                "ABCCCCCCCJKCCCCJA",
                "ALFCCCCCCCCCCCCCA",
                "ABBBBBBFBBBBBMBBA",
                "AAAAAAAAAAAAAAAAA",
            }
        };

        public static readonly RoomPrefab[] Spawns = { Spawn1, Spawn2 };
        public static readonly RoomPrefab[] Bosses = { Boss1, Boss2 };
        public static readonly RoomPrefab[] Treasures = { Star1 };
        public static readonly RoomPrefab[] Rooms = { Room1, Room2, Room3, Room4, Room5, Room6, Room7, Room8, Room9, Room10, Room11, Room12, Room13, Room14, Room15, Room16, Room17, Room18, Room19, Room20, Room21, Room22, Room23, Room24, Room25, Room26, Room27, Room28, Room29, Room30, Room31 };
    
        public static readonly string[] HallGrounds = { "Ancient Ruins Flower Tile", "Ancient Ruins Quicksand", "Ancient Ruins Quicksand No Sink", "Ancient Ruins Sandy Tile", "Ancient Ruins Tile 2" };
        public static readonly string[][] HallStrips =
        {
            new[] { "BBBEEEEEE", "BCCCBEEEE", "CCBCCCEEE", "EBBBBBBBB" },
            new[] { "EEBBEEEB", "EEEBEEEE", "EEECCEEE", "EEEBCEEE" },
            new[] { "EBBBEEEEEE", "EEEBBBEEEE", "EEEEEBBCBE", "CEEEEEEEBB" },
            new[] { "EEEEEEEEEE", "EEEEEEEEEE", "EEEAEEEEEE", "BBCBCBCBBB" },
            new[] { "EEEEEEEEEEE", "EEEEEEEEEEE", "EEEEEEEEEEE", "EEEEEEEEEEE" },
            new[] { "BBEEEEEEEE", "BBBBEEEEEE", "EBBBBBCEEE", "EEECBBCBBC" },
            new[] { "EEECCEEEEEC", "EEECBBEEEEE", "EEEEBBEEEEE", "EAEEBBEEEEE" },
            new[] { "CEEEEBBEEE", "BBEEEBBEEE", "EBEEEECCEE", "EBBEEEEBBE" },
            new[] { "EECCEEED", "EEBBEEEE", "EEBBEEEE", "EEBBEEEE" },
            new[] { "EEEEEEEEEE", "EEEEEEEEEA", "EEEEEEEEEE", "EEEEEEEEEE" },
            new[] { "EEEEEEEE", "EEEEEEEE", "EEEEEEEE", "EEEEEEEE" },
            new[] { "CCEEEEEECB", "CEEEEEEBBB", "EEEEEEEBBE", "EEEEEEBBBE" },
            new[] { "EEEEEEEEE", "EEEEEEEBB", "CCCCBBBBB", "BBBBCBCBB" },
            new[] { "EEECCEEE", "EEBBBEEE", "EBBCEEEE", "CBBEEEEE" },
            new[] { "EEEEBBBEEE", "EEEEBBBEEE", "EEEEBCCEEE", "EEEECBCEEE" },
            new[] { "EEDECBEEEE", "EEEECCEEEE", "EEEECCEEEE", "EEAECBEEEE" },
            new[] { "EEEEBBEEEE", "EEBCBEEEEE", "EBBBEEEEEB", "CCEEEEECCC" },
            new[] { "EEEEEBBCEEE", "EEEEEBBBBEE", "EEEEEEBBCEE", "EEEEEEBBBBE" },
            new[] { "EEEEEEEEBB", "EEEEEEEEEB", "EEEEEEEEEB", "EEEEEEEEEE" },
            new[] { "BBCBBEEEE", "EECBBBEEE", "EEEBBBCEE", "EEEEBBBBE" },
            new[] { "EECCCCCCEEE", "EEEBBBBBEEE", "EEEEBBBBEEE", "EEEEBBBBBEE" },
            new[] { "EEEEBBBEEEEE", "EEEEBBEEEEEE", "EEECBBEEEEEE", "EEECCEEEEEEC" },
            new[] { "EEEEEEEEE", "EEEEEEEEE", "EEEEEEEEE", "EEEEEEEEE" },
            new[] { "EEBCCEEE", "EBBCBEEE", "ECBCEEEE", "BCCCEEEE" },
            new[] { "EEECCCBEE", "EECBBCCEE", "EEBBBCBEE", "EEBBBCBEE" },
            new[] { "EBBBEEEEE", "EBBBEEEEE", "BCBBEEEEE", "CCCCEEEEE" },
            new[] { "CBEEEEEEE", "CEEEAEEEE", "BEEEEEEEE", "EEEEEEEEE" },
            new[] { "EEEEEEEEE", "EEEEEEEEE", "CEEEEEEEE", "BBBCBBBBC" },
            new[] { "EEEEEEEEE", "EEEEEEEEE", "CCCBCCCCC", "BBCCCBCCB" },
            new[] { "CBCCBCCBBB", "CCCBBBCCBB", "BBBBBBCCCC", "BBBBBBBCBE" },
            new[] { "EEEBBCBEEE", "EEEECCBEEE", "EEEEBBBBEE", "EEEEEBBBEE" },
            new[] { "EEEEEEBCCC", "EEEEEEECBC", "EEEEEEEEBB", "EEEEEEEEEB" },
            new[] { "EEBBCEEE", "EEECBEEE", "EEEBBEEE", "EEEBBEEE" },
            new[] { "BBBBCBEEEE", "BBBBBBBCBB", "EEEEEEEEEE", "EEEEEEEEEE" },
        };
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
