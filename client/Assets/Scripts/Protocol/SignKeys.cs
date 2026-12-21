using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public static class SignKeys
    {
        private static readonly Dictionary<string, string> Words = new Dictionary<string, string>
        {
            { "exaltedTutorial.Main_Encouragement", "Doing great!" },
            { "exaltedTutorial.Main_MovementBasic", "Use {0}-{1}-{2}-{3}\nto move." },
            { "exaltedTutorial.Main_Direction", "This way!" },
            { "exaltedTutorial.Main_MovementCentering", "Off-center your\ncharacter with {0} to\nsee further ahead." },
            { "exaltedTutorial.Main_MovementCamera", "Rotate the camera\nwith {0} and {1}." },
            { "exaltedTutorial.Main_CameraEast", "Good job!" },
            { "exaltedTutorial.Main_CameraTest", "Rotate the camera to see the text across the water.\nAdjust the zoom using O and P so that the entire text is visible." },
            { "exaltedTutorial.Main_CameraWest", "Now you can see!" },
            { "exaltedTutorial.Main_Options", "Press ESC for the Menu.\nYou can customise your\nSettings, Hotkeys and more!" },
            { "exaltedTutorial.Main_Health", "The green bar\nshows your\nhealth." },
            { "exaltedTutorial.Main_Death", "If your health hits 0, \nyou die." },
            { "exaltedTutorial.Main_Permadeath", "Death in this game\nis permanent!" },
            { "exaltedTutorial.Main_PermaLoss", "When you die, you lose\nyour character and\neverything on it forever." },
            { "exaltedTutorial.Main_PermaRelief", "But not to worry!" },
            { "exaltedTutorial.Main_NexusEscape", "You can instantly\nescape to the \nNexus at any time!" },
            { "exaltedTutorial.Main_NexusButton", "By pressing {0}\nor the Nexus icon." },
            { "exaltedTutorial.Main_DodgeBalls", "Time to test\nyour movement...\n\nDodge the balls!" },
            { "exaltedTutorial.Main_BallsComplete", "Made it!" },
            { "exaltedTutorial.Main_Shooting", "Click to\nshoot!" },
            { "exaltedTutorial.Main_Aim", "Aim with\nyour mouse." },
            { "exaltedTutorial.Main_Blocks", "Shoot the\nweak blocks." },
            { "exaltedTutorial.Main_KillChickens", "Shoot the\nevil chickens!" },
            { "exaltedTutorial.Main_Awesome", "Awesome!" },
            { "exaltedTutorial.Main_ChickenGod", "Slay the\nEvil Chicken God!" },
            { "exaltedTutorial.Main_Ability", "{0} \nactivates your\nspecial power." },
            { "exaltedTutorial.Main_Equipment", "This is your\nequipment." },
            { "exaltedTutorial.Main_Lootbag", "Stand on the \nloot bag!" },
            { "exaltedTutorial.Main_Ring", "Drag the ring\nto your ring slot!" },
            { "exaltedTutorial.Main_Portal", "Stand on\nthe portal." },
            { "exaltedTutorial.Main_PortalEnter", "Enter the portal!" },
            { "exaltedTutorial.Main_Righteous", "Righteous!" },
            { "exaltedKitchenTutorial.Kitchen_Intro", "It is time to take on\nyour first true minion of Oryx." },
            { "exaltedKitchenTutorial.Kitchen_Quest", "This minion has been\nmarked as your Quest." },
            { "exaltedKitchenTutorial.Kitchen_QuestPortrait", "You can identify\nyour current Quest by\nthe red portrait." },
            { "exaltedKitchenTutorial.Kitchen_Encouragement", "Break through the wall\nand show them what\nyou're made of!" },
            { "exaltedKitchenTutorial.Kitchen_Scroll", "You can scroll\nto zoom the map." },
            { "exaltedKitchenTutorial.Kitchen_Minimap", "Use the minimap\nto navigate." },
            { "exaltedKitchenTutorial.Kitchen_Potions", "Never hesitate to\nuse health and magic potions\nwhen you're in danger!" },
            { "exaltedKitchenTutorial.Kitchen_Success", "You have defeated\nyour first minion of Oryx!" },
            { "exaltedKitchenTutorial.Kitchen_NexusPortal", "This portal leads\nto the Nexus.\nYou are safe there!" },
            { "exaltedKitchenTutorial.Kitchen_NexusFeatures", "The Nexus hub\ncontains many features\nthat help you on your quests." },
            { "exaltedKitchenTutorial.Kitchen_Journal", "These features \nand many more are explained\nin the Journal." },
            { "exaltedKitchenTutorial.Kitchen_JournalAccess", "You can find the journal\nin the options menu.\n\nGood luck!" },
        };

        private static readonly Dictionary<string, string[]> Binds = new Dictionary<string, string[]>
        {
            { "Main_MovementBasic", new[] { "MoveUp", "MoveLeft", "MoveDown", "MoveRight" } },
            { "Main_MovementCentering", new[] { "ToggleCentering" } },
            { "Main_MovementCamera", new[] { "RotateLeft", "RotateRight" } },
            { "Main_NexusButton", new[] { "EscapeNexus" } },
            { "Main_Ability", new[] { "Ability" } },
        };

        public static string Resolve(string name, Func<string, string> keyName)
        {
            if (string.IsNullOrEmpty(name) || name.Length < 3 || name[0] != '{' || name[name.Length - 1] != '}') return null;
            string key = name.Substring(1, name.Length - 2);
            int dot = key.IndexOf('.');
            if (dot <= 0) return null;
            string table = key.Substring(0, dot), entry = key.Substring(dot + 1), words;
            if (!Words.TryGetValue(key, out words))
            {
                if (table != "tutorial_script") return null;
                if (!Words.TryGetValue("exaltedTutorial." + entry, out words) && !Words.TryGetValue("exaltedKitchenTutorial." + entry, out words)) return null;
            }
            string[] binds;
            if (keyName != null && Binds.TryGetValue(entry, out binds))
                for (int i = 0; i < binds.Length; i++) words = words.Replace("{" + i + "}", keyName(binds[i]));
            return words;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
