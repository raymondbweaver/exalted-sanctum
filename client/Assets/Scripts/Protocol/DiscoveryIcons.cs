namespace ExaltedSanctum.Protocol
{
    public static class DiscoveryIcons
    {
        public const int None = 1, Last = 64;
        public const string NoneText = "'None' icon - Choosing this icon means you want to set no icon at all.";

        public static bool Picture(int icon) { return icon > None && icon <= Last; }

        public static string Text(int icon) { return icon == None ? NoneText : Picture(icon) ? Texts[icon - 2] : ""; }

        private static readonly string[] Texts =
        {
            "I am looking to form a party",
            "I am interested in running low difficulty dungeons",
            "I am interested in running mid difficulty dungeons",
            "I am interested in running high difficulty dungeons",
            "I am interested in running anything",
            "I am interested in playing in the realm",
            "I am interested in running this event's content",
            "I am interested in running Fungal Cavern",
            "I am interested in running Crystal Cavern",
            "I am interested in running Lost Halls",
            "I am interested in running Cults",
            "I am interested in running The Void",
            "I am interested in running The Shatters",
            "I am interested in running Kogbold Steamworks",
            "I am interested in running Oryx's Sanctuary",
            "I have Sword Runes",
            "I have Shield Runes",
            "I have Helmet Runes",
            "I have keys I want to use",
            "I am playing a custom challenge",
            "I am interested in leveling up any stat",
            "I am interested in leveling up ATT",
            "I am interested in leveling up DEF",
            "I am interested in leveling up VIT",
            "I am interested in leveling up WIS",
            "I am interested in leveling up SPD",
            "I am interested in leveling up DEX",
            "I am interested in leveling up HP",
            "I am interested in leveling up MP",
            "I am interested in obtaining XP/Fame",
            "I am interested in BXP and/or seasonal missions",
            "I want to trade some items",
            "I want to trade gear",
            "I want to trade Stat Potions",
            "I want to trade eggs",
            "I have presents to gift",
            "I am interested in Feed Power items",
            "I am interested in cosmetics",
            "I want the most powerful items",
            "Hello everyone!",
            "Looking to chat and socialize",
            "Looking for guild",
            "Do not talk to me",
            "Busy",
            "Confused",
            "Need help/guidance",
            "I want to help",
            "I feel sick",
            "I'm lucky",
            "I'm sad",
            "I'm learning the game",
            "I'm progressing slowly",
            "I'm goofing around",
            "AFK/Sleeping",
            "Miscellanea Status (heart)",
            "Miscellanea Status (note)",
            "Miscellanea Status (crab)",
            "Miscellanea Status (big brain)",
            "Miscellanea Status (skull)",
            "Miscellanea Status (chicken)",
            "Miscellanea Status (booze)",
            "Casual play",
            "Serious play",
        };
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
