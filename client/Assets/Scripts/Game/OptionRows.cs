using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public enum RowKind { Header, Key, Toggle, Slider, Choice, Cursors }

    public sealed class OptionRow
    {
        public RowKind Kind; public string Label, Name; public Act Act;
        public string[] Choices; public float Min, Max, Def, Step = 1f; public string Suffix = "";
        public int[] Values;
        public bool Invert;
        public bool Green;
        public Func<bool> Greyed, Hidden;

        public int IndexOf(int stored)
        {
            if (Values == null) return Mathf.Clamp(stored, 0, Choices.Length - 1);
            int i = Array.IndexOf(Values, stored);
            return i >= 0 ? i : Mathf.Clamp(Array.IndexOf(Values, (int)Def), 0, Choices.Length - 1);
        }

        public int StoredFor(int i) { return Values == null ? i : Values[Mathf.Clamp(i, 0, Values.Length - 1)]; }
    }

    public static class OptionRows
    {
        public static readonly string[] Resolutions = { "2560 x 1600", "1920 x 1200", "1920 x 1080", "1600 x 1000", "1280 x 800", "1280 x 720" };
        public static readonly string[] HpBars = { "Off", "All", "Enemy", "Self And Enemy", "Self", "Ally" };
        public static readonly int[] HpBarsStored = { 3, 4, 2, 0, 1, 5 };
        public static readonly string[] CameraAngles = { "0°", "45°" };
        public const int CursorCount = 12;

        public const string ShowTipsOption = "showTips", BuffIconsOption = "showBuffIcons", BossBarsOption = "showQuestBars",
            FameGainOption = "showFameGain", TierLevelOption = "showTierLevel", ExpandLogOption = "expandRealmQuests",
            HpColorsPlayerOption = "hpColorsPlayer", HpColorsBossOption = "hpColorsQuest", HpColorsGuiOption = "dynamicHpGui",
            SmallIconsOption = "toggleConditionSize", ChatSizeOption = "chatSize", NoAoeOption = "noAoeParticles",
            NoAllyNotificationsOption = "noAllyNotifications", NoAllyDamageOption = "noAllyDamage", BarTextOption = "barText";
        public static readonly string[] ChatSizes = { "Tiny (9px)", "Small (11px)", "Default (12px)", "Large (14px)", "Big (16px)" };
        private static readonly int[] ChatPx = { 9, 11, 12, 14, 16 };
        public const int ChatSizeDefault = 2;
        public static readonly string[] BarTexts = { "Off", "All", "Fame", "Hp and Mp" };

        public static float ChatFontSize { get { return ChatPx[Mathf.Clamp(Options.Int(ChatSizeOption, ChatSizeDefault), 0, ChatPx.Length - 1)]; } }

        public static bool BarTextShown(bool fameBar)
        {
            int mode = Options.Int(BarTextOption, 1);
            return mode == 1 || (fameBar ? mode == 2 : mode == 3);
        }

        private static readonly Func<bool> NotHere = () => true;

        private static OptionRow H(string label) { return new OptionRow { Kind = RowKind.Header, Label = label }; }
        private static OptionRow K(string label, Act a) { return new OptionRow { Kind = RowKind.Key, Label = label, Act = a }; }
        private static OptionRow T(string label, string name, bool def) { return new OptionRow { Kind = RowKind.Toggle, Label = label, Name = name, Def = def ? 1 : 0 }; }
        private static OptionRow S(string label, string name, float min, float max, float def) { return new OptionRow { Kind = RowKind.Slider, Label = label, Name = name, Min = min, Max = max, Def = def }; }
        private static OptionRow C(string label, string name, string[] choices, int def = 0) { return new OptionRow { Kind = RowKind.Choice, Label = label, Name = name, Choices = choices, Def = def }; }
        private static OptionRow TI(string label, string name) { return new OptionRow { Kind = RowKind.Toggle, Label = label, Name = name, Def = 0, Invert = true }; }
        private static OptionRow Volume(string label, string name, float def) { return new OptionRow { Kind = RowKind.Slider, Label = label, Name = name, Min = 0, Max = 100, Def = def, Green = true }; }
        private static OptionRow Lacking(OptionRow r) { r.Greyed = NotHere; return r; }
        private static OptionRow Opacity(string label, string name) { var r = S(label, name, 10, 100, 100); r.Step = 10f; r.Suffix = "%"; return Lacking(r); }

        public static List<OptionRow>[] Build(Func<bool> canGiveItems)
        {
            var tabs = new List<OptionRow>[4];
            for (int i = 0; i < tabs.Length; i++) tabs[i] = new List<OptionRow>();
            Func<bool> noRotation = () => !Options.Bool("camRotate", true);

            var c = tabs[0];
            c.Add(H("Movement"));
            c.Add(K("Move Up", Act.MoveUp)); c.Add(K("Move Down", Act.MoveDown)); c.Add(K("Move Left", Act.MoveLeft)); c.Add(K("Move Right", Act.MoveRight));
            var rotate = K("Rotate Left", Act.RotateLeft); rotate.Greyed = noRotation; c.Add(rotate);
            rotate = K("Rotate Right", Act.RotateRight); rotate.Greyed = noRotation; c.Add(rotate);
            c.Add(K("Toggle Centering of Player", Act.ToggleCentering)); c.Add(K("Reset To Default Camera Angle", Act.ResetCamera));
            c.Add(H("General"));
            c.Add(K("Autofire Toggle", Act.Autofire)); c.Add(K("Attack", Act.Attack)); c.Add(K("Use Special Ability", Act.Ability));
            c.Add(K("Control Summons", Act.ControlSummons));
            c.Add(K("Interact/Buy", Act.Interact));
            c.Add(Lacking(K("Contextual Interaction", Act.ContextualInteraction)));
            c.Add(K("Escape To Nexus", Act.EscapeNexus));
            c.Add(K("Switch Tabs", Act.SwitchTabs));
            c.Add(K("Toggle HP Bars", Act.ToggleHpBars)); c.Add(K("Toggle Log Display", Act.ToggleLog));
            c.Add(K("Use Quick Slot 1", Act.QuickSlot1)); c.Add(K("Use Quick Slot 2", Act.QuickSlot2)); c.Add(K("Use Quick Slot 3", Act.QuickSlot3));
            c.Add(K("Mini-Map Zoom In", Act.MiniZoomIn)); c.Add(K("Mini-Map Zoom Out", Act.MiniZoomOut));
            c.Add(K("Camera Zoom In", Act.CamZoomIn)); c.Add(K("Camera Zoom Out", Act.CamZoomOut));
            c.Add(K("Switching Abilities", Act.SwitchAbility));
            c.Add(K("Summon Auto Control", Act.SummonAutoControl));
            c.Add(H("Menus"));
            c.Add(K("Show Options", Act.OptionsMenu));
            c.Add(Lacking(K("Show Servers", Act.ShowServers)));
            c.Add(K("Show Legends", Act.ShowLegends));
            c.Add(H("Hot Keys"));
            for (int i = 0; i < 8; i++) c.Add(K("Use Inventory Slot " + (i + 1), Act.Slot1 + i));
            for (int i = 0; i < 8; i++) c.Add(K("Use Backpack Slot " + (i + 1), Act.BackpackSlot1 + i));
            c.Add(K("Show Equipped Pet Info", Act.ShowPetInfo));
            c.Add(H("Social"));
            c.Add(K("Activate Chat", Act.Chat));
            c.Add(K("Start Chat Command", Act.ChatCommand)); c.Add(K("Begin Tell", Act.Tell));
            c.Add(K("Begin Guild Chat", Act.GuildChat));
            c.Add(K("Show Social Panel", Act.ShowFriendList));
            c.Add(K("Scroll Chat Up", Act.ScrollChatUp)); c.Add(K("Scroll Chat Down", Act.ScrollChatDown));
            c.Add(K("Emote Wheel", Act.EmoteWheel));
            c.Add(Lacking(K("Peek Current Missions", Act.PeekMissions)));
            c.Add(K("Party Finder Popup", Act.PartyFinder));
            c.Add(K("Begin Party Chat", Act.PartyChat));
            c.Add(Lacking(C("Minimized Chat Height", "chatViewportSize", new[] { "Min", "Default", "Max" }, 1)));
            c.Add(H("Interface"));
            c.Add(Lacking(K("Journey Log", Act.JourneyLog)));
            c.Add(H("Realm of this server"));
            c.Add(K("Marketplace", Act.Market));
            var give = K("Give Item", Act.GiveItem); give.Hidden = () => canGiveItems == null || !canGiveItems(); c.Add(give);

            var g = tabs[1];
            g.Add(C("User Interface", "uiStyle", new[] { "Classic" }));
            g.Add(T("Allow Camera Rotation", "camRotate", true));
            g.Add(Lacking(T("Allow mini map rotation", "miniMapRotationMode", false)));
            g.Add(T("Switch item to/from backpack", "switchBackpack", false));
            g.Add(Lacking(T("Pause Autofire during Sneak", "sneakAutofirePause", false)));
            g.Add(T("Show item set-based skins", WorldView.SetSkinsOption, true));
            g.Add(Lacking(T("Always Show Items in Loot Bags", "showLootBagItems", false)));
            var shift = S("Additional Shift when Camera is Off-Center", "additionalCameraOffset", -6, 6, 0); shift.Suffix = "x"; g.Add(Lacking(shift));
            g.Add(Lacking(T("Show MP bar on player", "displayManaBar", false)));
            g.Add(H("Opacity"));
            g.Add(Opacity("Players", "transparencyOtherPlayers")); g.Add(Opacity("Party members", "transparencyAffectPartyMembers"));
            g.Add(Opacity("Guild members", "transparencyAffectGuildMembers")); g.Add(Opacity("Locked players", "transparencyAffectLockedPlayers"));
            g.Add(Opacity("Pets", "transparencyAffectOtherPets")); g.Add(Opacity("Summons/Minions", "transparencyAffectOtherSummons"));
            g.Add(Opacity("Decoys", "transparencyAffectOtherDecoys")); g.Add(Opacity("Projectiles", "transparencyAffectOtherProjectiles"));
            g.Add(T("Player on top", WorldView.PlayerOnTopOption, true));
            g.Add(Lacking(C("Projectile Visibility", "lockedPlayersOnly", new[] { "All", "Locked Players Only", "Hide All" })));
            g.Add(H("Accessibility"));
            g.Add(C("Chat Font Size", ChatSizeOption, ChatSizes, ChatSizeDefault));
            g.Add(T("Dynamic HP Colors on GUI", HpColorsGuiOption, true));
            g.Add(T("Dynamic HP Colors on Player", HpColorsPlayerOption, true));
            g.Add(T("Dynamic HP Colors on Boss", HpColorsBossOption, true));
            g.Add(T("Small Condition Icons", SmallIconsOption, false));
            g.Add(T("Show Informational Panels", "protips", true));
            g.Add(H("Social"));
            g.Add(C("Star Requirement", "chatStars", Options.ChatStarNames, Options.ChatStarDefault));
            g.Add(T("Filter Offensive Language", "filterLanguage", true));
            g.Add(T("Show Chat Window", "showChat", true));
            g.Add(T("Player Chat", "chatAll", true));
            g.Add(T("Whisper Chat", "chatWhisper", true));
            g.Add(T("Guild Chat", "chatGuild", true));
            g.Add(T("Trade Requests", "tradePopup", true));
            g.Add(T("Trade Requests From Friends Only", Sidebar.TradeFriendsOption, false));
            g.Add(T("Friends Whisper Only", Sidebar.WhisperFriendsOption, false));
            g.Add(T("Show Player Titles", Sidebar.TitlesOption, true));
            g.Add(T("Show Emote Wheel", Options.EmoteWheelOption, true));
            g.Add(T("Show emotes during dungeon combat", GameClient.EmotesBeforeFinishOption, true));
            g.Add(T("Hide Chat Emotes", GameClient.HideChatEmotesOption, false));

            var v = tabs[2];
            v.Add(H("Cursor"));
            v.Add(new OptionRow { Kind = RowKind.Cursors, Label = "" });
            v.Add(S("Cursor size", "cursorSize", 2, 12, 8));
            v.Add(H("Display"));
            v.Add(C("Window Mode", VideoSettings.WindowOption, VideoSettings.WindowModes));
            v.Add(C("Resolution", "res", Resolutions));
            var cap = C("Frame Rate Cap", VideoSettings.FrameCapOption, VideoSettings.FrameCapNames, VideoSettings.FrameCapDefault); cap.Greyed = () => VideoSettings.VSync; v.Add(cap);
            v.Add(C("VSync", VideoSettings.VSyncOption, VideoSettings.VSyncNames, VideoSettings.VSyncDefault ? 1 : 0));
            if (Application.platform == RuntimePlatform.WebGLPlayer) v.Add(C("Render Scale", VideoSettings.RenderScaleOption, VideoSettings.RenderScaleNames));
            v.Add(C("Default Camera Angle", "camPreset", CameraAngles));
            v.Add(H("Interface"));
            v.Add(T("Show Ally Buff Icons", BuffIconsOption, true));
            v.Add(T("Show Boss HP Bars", BossBarsOption, true));
            v.Add(T("Show Quest Portraits", "questPortraits", true));
            v.Add(T("Show Tips", ShowTipsOption, true));
            v.Add(Lacking(T("Show Trade Request Panel", "showTradeRequestPanel", true)));
            v.Add(T("Show Guild Invite Panel", "guildPopup", true));
            v.Add(T("Show Tier level", TierLevelOption, true));
            v.Add(T("Expand Log", ExpandLogOption, true));
            v.Add(T("Show Fame Gain", FameGainOption, true));
            v.Add(Lacking(T("Toggle Stat Points To Max Text", "toggleToMaxText", false)));
            v.Add(Lacking(C("Always Show EXP", "showExp", new[] { "Off", "On", "Self" })));
            var barText = C("Toggle Fame and HP/MP Text", BarTextOption, BarTexts, 1); barText.Values = new[] { 0, 1, 2, 3 }; v.Add(barText);
            var bars = C("HP Bars", "hpBars", HpBars); bars.Values = HpBarsStored; v.Add(bars);
            v.Add(Lacking(C("Draw Player HP Bar on top", "drawPlayerHpOnTop", new[] { "Never" })));
            v.Add(T("Performance Readout", GameClient.PerfReadoutOption, GameClient.PerfReadoutDefault));
            v.Add(H("Quality"));
            v.Add(C("Graphics Quality", GraphicsPreset.Option, GraphicsPreset.Names, GraphicsPreset.Default));
            v.Add(Lacking(T("Show Equipment Glow", "enableGlowSlotAnimation", false)));
            v.Add(Lacking(T("Summons Outline", "enableOutlineSummons", false)));
            v.Add(Lacking(C("Decoy Expiration Effect", "toggleDecoyMode", new[] { "All", "Personal", "None" }, 2)));
            v.Add(T("Extended Field of View", WorldView.WideViewOption, true));
            v.Add(TI("Particles Master", "noParticles"));
            v.Add(C("Particle Effect", Particles.QualityOption, Particles.QualityNames, Particles.QualityDefault));
            v.Add(Lacking(C("Draw Gameview Shadows", "spriteBlurQuality", new[] { "Low", "Medium", "High" }, 2)));
            v.Add(Lacking(C("Draw GUI Shadows", "drawGUIShadows", new[] { "Low", "Medium", "High" }, 2)));
            v.Add(TI("Enemy Particles", CombatSystem.NoEnemyParticlesOption));
            v.Add(TI("Players Hit Particles", CombatSystem.NoPlayerHitParticlesOption));
            v.Add(TI("AOE Particles", NoAoeOption));
            v.Add(T("Draw Text Bubbles", "bubbles", true));
            v.Add(TI("Ally Notifications", NoAllyNotificationsOption));
            v.Add(TI("Enemy Damage Text", "onlyMyDamage"));
            v.Add(TI("Ally Damage Text", NoAllyDamageOption));
            v.Add(Lacking(T("Curse Indication", "curseIndication", false)));
            v.Add(TI("Ally Shoot", "noAllyShots"));
            v.Add(Lacking(T("Ally Summons", "toggleAllySummon", true)));

            var s = tabs[3];
            s.Add(Volume("Master Volume", "master", AudioManager.DefaultMaster));
            s.Add(Volume("Music Volume", "music", AudioManager.DefaultMusic));
            s.Add(Volume("Sound Effects Volume", "sfx", AudioManager.DefaultSfx));
            s.Add(T("Play Weapon Sounds", "weaponSounds", true));
            return tabs;
        }

        public static void Apply(string name)
        {
            if (name == "master") AudioListener.volume = Options.Float("master", AudioManager.DefaultMaster) / 100f;
            else if (name == VideoSettings.WindowOption || name == "res" || name == VideoSettings.FrameCapOption || name == VideoSettings.VSyncOption || name == VideoSettings.RenderScaleOption) VideoSettings.OptionChanged(name);
            else if (name == "camPreset") WorldView.Yaw = Options.DefaultYaw;
            else if (name == "lowQuality" || name == GraphicsPreset.Option) GameMenu.ApplyQuality();
            else if (name == WorldView.SetSkinsOption && WorldView.Current != null) WorldView.Current.RefreshLooks();
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
