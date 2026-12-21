using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const int TutorialId = -1;

        private static bool NoLivingCharacter(AccountInfo acc)
        {
            if (acc == null) return false;
            foreach (var c in acc.Characters) if (!c.Dead && c.Id > 0) return false;
            return true;
        }

        private static bool NeverPlayed(AccountInfo acc)
        {
            if (acc == null || acc.Characters.Count > 0) return false;
            foreach (var h in acc.ClassHistory) if (h.BestLevel > 0 || h.BestFame > 0) return false;
            return true;
        }

        private void OpenCreateIfNoCharacter()
        {
            if (!NoLivingCharacter(account)) return;
            creating = true; createClass = -1; createTab = 0;
        }

        private bool CreateHasClose { get { return CreatingInWorld || !NoLivingCharacter(account); } }

        private static readonly Dictionary<string, string[]> MapTips = new Dictionary<string, string[]>
        {
            { "Init Game", new[] { "Do you have what it takes to defeat Oryx?", "Are you ready to face the mysteries of the Realm?", "This is Oryx's territory!" } },
            { "Nexus", new[] { "Return to the Nexus anytime (Default: R)!", "Level your account via enemies, dungeons, and death. Rewards await!",
                "Want a certain dungeon? Get the key from the shop!", "Open the party finder (Default: L) and play with your friends!" } },
            { "Vault", new[] { "Forge powerful gear at the Blacksmith!", "Want a new look? Change yours in the Wardrobe!", "Use the vault chest to save items from death!",
                "Add modifiers to gear to make them more powerful!", "Customize your character's look with different dyes and cloths!",
                "Equip emotes in the Vault and express yourself!", "Enhance your profile with titles next to your name!",
                "Get Marks from dungeon bosses! Use them at the Forge or Tinkerer!", "Check the potion rack to see where you can obtain each potion" } },
            { "Guild Hall", new[] { "Type /g or /guild to chat with your guildmates!" } },
            { "Daily Quest Room", new[] { "Complete Tinkerer quests to earn rewards!", "Get Marks from dungeon bosses! Use them at the Forge or Tinkerer!" } },
            { "Grand Bazaar", new[] { "Want a certain dungeon? Get the key from the shop!" } },
            { "Pet Yard", new[] { "Add a pet to help in battle!", "Feed your pet in the Yard to boost its power!", "Pets survive death, so upgrade and style them as you like!",
                "Fuse your pets to create a new one!" } },
            { "Realm of the Mad God", new[] { "Defeat enemies to gain realm score!", "Click the map Beacons to teleport across the Realm!",
                "Get dust from enemies and dungeons, use it to power up gear!", "Each biome has exclusive gear, can you collect it all?",
                "Enemies may drop dungeon portals with unique rewards!", "Untiered Items drop in certain dungeons and events!",
                "Call allies by Ctrl + Clicking the dungeon portal!", "Speed, Dexterity, and Wisdom pots can drop in Shipwreck Cove!",
                "Dexterity, Vitality, and Wisdom pots can drop in Haunted Hallows!", "Attack, Defense, and Wisdom pots can drop in Dead Church!",
                "Attack, Defense, and Speed pots can drop in Abandoned City!", "Life pots can drop in Sanguine Forest!",
                "Mana pots can drop in the Carboniferous!", "Life pots can drop in Floral Escape!", "Mana pots can drop in Deep Sea Abyss!",
                "Roads lead to beacons. Beacons lead to new biomes...", "Defeat the Guardian to free its Beacon!", "Darker beacons mean harder nearby enemies!",
                "Bosses grant more Realm Score!", "The more you fight in a biome, the higher the chance of an Encounter!",
                "Active beacons periodically heal nearby players", "The Doom Bow's power lies in the Undead Lair",
                "The Dirk of Cronus awaits those who slay the Cube God", "Many enemies in the Realm serve in Oryx's Legion",
                "The Sprite World is a primordial plane inexplicably linked to the Realm", "The Undead Lair holds the souls of fallen warriors who served Oryx",
                "The Forbidden Jungle's traditions may date back to the Primal Era", "Beacon Guardians have a higher chance to drop biome UTs!" } },
            { "Default", new[] { "Type /tell for private chat!", "Click a player on the map to teleport!", "Use the mouse wheel to zoom the minimap!",
                "Death gives fame. Spend it in the shop!", "Get potions to boost your stats!", "Careful! You lose all carried items on death!",
                "The rarer the item, the more enchantments it gets!", "Customize your experience in the options menu!", "Defeat enemies to earn loot!",
                "You must have 10 stars to use keys!", "Keys unlock instant dungeon access!", "Character slots let you have extra characters!",
                "Become stronger by maxing your stats!", "Unlock new classes and try various playstyles!",
                "Maxed characters can earn permanent stat boosts in certain dungeons!",
                "Equip 2 Set Tier pieces for first bonus, full set transforms you!", "The higher the tier, the better the gear!",
                "Upgrade keys with Left Ctrl + Left Click!", "Need a speed boost? Try a Snake Eye Ring!", "Every Rogue needs the Cloak of the Planewalker",
                "True swordsmen seek the Demon Blade", "The Shield of Ogmur drops enemy defense to 0!", "No katana strikes as far as the unbeatable Ray Katana!",
                "Visit the Realm Eye in the Cursed Library to learn more!", "Dreadstump is the king of all pirates!", "Fine clothes are made from Arachna's silk",
                "Megamoths are fierce yet endangered creatures that thrive near druidic energies",
                "Warrior Bees have battled for freedom since the Legion coveted their honey",
                "Using divine powers, the Commander-Lord Carosburg once ruled the whole world", "Something slumbers deep beneath the surface of the Realm",
                "The Divine Beasts were the heralds of approaching disaster",
                "What burden must Esben bear to keep, far away from prying eyes?", "To get by, Craig's been taking side gigs, like snowball mazes",
                "Guill seeks to reignite the spirit of guild adventurers", "The Tinkerer wants to retire, someone must take his place",
                "The Legion Intelligence is always watching" } },
        };

        private static string[] TipsFor(string title)
        {
            string[] tips;
            if (string.IsNullOrEmpty(title) || title == "Exalted Sanctum") return MapTips["Init Game"];
            return MapTips.TryGetValue(title, out tips) ? tips : MapTips["Default"];
        }

        private static string PickTip(string title)
        {
            var tips = TipsFor(title);
            return tips[UnityEngine.Random.Range(0, tips.Length)];
        }

        private int FirstWorld(int createType)
        {
            return createType >= 0 && NeverPlayed(account) ? TutorialId : NexusId;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
