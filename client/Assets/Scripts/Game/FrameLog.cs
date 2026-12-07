using System.Diagnostics;

namespace ExaltedSanctum.Game
{
    public static class FrameLog
    {
        public const int Packets = 0, Combat = 1, WorldTick = 2, Update = 3, Gui = 4, GuiHud = 5, GuiOverlays = 6, GuiChat = 7, GuiNames = 8, GuiSidebar = 9;
        public static readonly string[] PartNames = { "packets", "combat", "tick", "update", "gui", "gui:hud", "gui:overlays", "gui:chat", "gui:names", "gui:sidebar" };

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Begin(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void End(int part)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void SiteStart()
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void TextBegin()
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void TextEnd()
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void GuiEvent(int type)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void GuiSkipped(int type)
        {
        }

        [Conditional("EXALTEDSANCTUM_TEST")]
        public static void Site(string name)
        {
        }

    }

}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
