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
        public bool Invert;
        public bool Green;
        public Func<bool> Greyed, Hidden;
    }

    public static class OptionRows
    {
        public static readonly string[] Resolutions = { "2560 x 1600", "1920 x 1200", "1920 x 1080", "1600 x 1000", "1280 x 800", "1280 x 720" };
        public static readonly string[] HpBars = { "Self And Enemy", "Self", "Enemy", "None" };
        public static readonly string[] CameraAngles = { "0°", "45°" };
        public const int CursorCount = 12;

        private static OptionRow H(string label) { return new OptionRow { Kind = RowKind.Header, Label = label }; }
        private static OptionRow K(string label, Act a) { return new OptionRow { Kind = RowKind.Key, Label = label, Act = a }; }
        private static OptionRow T(string label, string name, bool def) { return new OptionRow { Kind = RowKind.Toggle, Label = label, Name = name, Def = def ? 1 : 0 }; }
        private static OptionRow S(string label, string name, float min, float max, float def) { return new OptionRow { Kind = RowKind.Slider, Label = label, Name = name, Min = min, Max = max, Def = def }; }
        private static OptionRow C(string label, string name, string[] choices, int def = 0) { return new OptionRow { Kind = RowKind.Choice, Label = label, Name = name, Choices = choices, Def = def }; }
        private static OptionRow TI(string label, string name) { return new OptionRow { Kind = RowKind.Toggle, Label = label, Name = name, Def = 0, Invert = true }; }
        private static OptionRow Volume(string label, string name, float def) { return new OptionRow { Kind = RowKind.Slider, Label = label, Name = name, Min = 0, Max = 100, Def = def, Green = true }; }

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
            c.Add(K("Interact/Buy", Act.Interact)); c.Add(K("Escape To Nexus", Act.EscapeNexus));
            c.Add(K("Switch Tabs", Act.SwitchTabs));
            c.Add(K("Use Quick Slot 1", Act.QuickSlot1)); c.Add(K("Use Quick Slot 2", Act.QuickSlot2)); c.Add(K("Use Quick Slot 3", Act.QuickSlot3));
            c.Add(K("Mini-Map Zoom In", Act.MiniZoomIn)); c.Add(K("Mini-Map Zoom Out", Act.MiniZoomOut));
            c.Add(K("Camera Zoom In", Act.CamZoomIn)); c.Add(K("Camera Zoom Out", Act.CamZoomOut));
            c.Add(K("Switching Abilities", Act.SwitchAbility));
            c.Add(K("Summon Auto Control", Act.SummonAutoControl));
            c.Add(H("Menus"));
            c.Add(K("Show Options", Act.OptionsMenu));
            c.Add(H("Hot Keys"));
            for (int i = 0; i < 8; i++) c.Add(K("Use Inventory Slot " + (i + 1), Act.Slot1 + i));
            for (int i = 0; i < 8; i++) c.Add(K("Use Backpack Slot " + (i + 1), Act.BackpackSlot1 + i));
            c.Add(H("Social"));
            c.Add(K("Activate Chat", Act.Chat));
            c.Add(K("Start Chat Command", Act.ChatCommand)); c.Add(K("Begin Tell", Act.Tell));
            c.Add(K("Begin Guild Chat", Act.GuildChat));
            c.Add(K("Show Social Panel", Act.ShowFriendList));
            c.Add(K("Scroll Chat Up", Act.ScrollChatUp)); c.Add(K("Scroll Chat Down", Act.ScrollChatDown));
            c.Add(K("Emote Wheel", Act.EmoteWheel)); c.Add(K("Begin Party Chat", Act.PartyChat));
            c.Add(H("Realm of this server"));
            c.Add(K("Marketplace", Act.Market));
            var give = K("Give Item", Act.GiveItem); give.Hidden = () => canGiveItems == null || !canGiveItems(); c.Add(give);

            var g = tabs[1];
            g.Add(C("User Interface", "uiStyle", new[] { "Classic" }));
            g.Add(T("Allow Camera Rotation", "camRotate", true));
            g.Add(T("Switch item to/from backpack", "switchBackpack", false));
            g.Add(T("Show item set-based skins", WorldView.SetSkinsOption, true));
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
            v.Add(T("Toggle HP/MP Text", "barText", true));
            v.Add(C("HP Bars", "hpBars", HpBars));
            v.Add(T("Performance Readout", GameClient.PerfReadoutOption, GameClient.PerfReadoutDefault));
            v.Add(H("Quality"));
            v.Add(C("Graphics Quality", GraphicsPreset.Option, GraphicsPreset.Names, GraphicsPreset.Default));
            v.Add(T("Extended Field of View", WorldView.WideViewOption, true));
            v.Add(TI("Particles Master", "noParticles"));
            v.Add(C("Particle Effect", Particles.QualityOption, Particles.QualityNames, Particles.QualityDefault));
            v.Add(TI("Enemy Particles", CombatSystem.NoEnemyParticlesOption));
            v.Add(TI("Players Hit Particles", CombatSystem.NoPlayerHitParticlesOption));
            v.Add(T("Draw Text Bubbles", "bubbles", true));
            v.Add(TI("Enemy Damage Text", "onlyMyDamage"));
            v.Add(TI("Ally Shoot", "noAllyShots"));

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
// Last modified by raymond at 7:11 PM EST December 10th, 2026
