using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color32 NameParty = new Color32(0xE6, 0xCD, 0xFF, 255),
            NameGuild = new Color32(0x66, 0xCC, 0x00, 255), NameGuildLocked = new Color32(0x80, 0xFF, 0x00, 255),
            NameSeasonal = new Color32(0x2C, 0xD8, 0x9C, 255),
            NamePlain = new Color32(0xCC, 0xCC, 0xCC, 255), NamePlainLocked = new Color32(0xFF, 0xFF, 0xFF, 255),
            NameChosen = new Color32(0xC9, 0xB2, 0x00, 255), NameChosenLocked = new Color32(0xFC, 0xDF, 0x00, 255);
        internal const float UnlockedListAlpha = 0.5f;

        internal static Color PlayerNameColor(WorldObject me, WorldObject o, bool isLocked)
        {
            int myParty = me != null ? Stat(me, ExaltedSanctum.Protocol.StatsType.Party) : 0;
            if (myParty > 0 && Stat(o, ExaltedSanctum.Protocol.StatsType.Party) == myParty) return NameParty;
            if (me != null && !string.IsNullOrEmpty(me.Guild) && o.Guild == me.Guild) return isLocked ? NameGuildLocked : NameGuild;
            if (IsSeasonal(o)) return NameSeasonal;
            if (Stat(o, ExaltedSanctum.Protocol.StatsType.NameChosen) == 0) return isLocked ? NamePlainLocked : NamePlain;
            return isLocked ? NameChosenLocked : NameChosen;
        }

        internal bool IsLocked(WorldObject o) { return o != null && locked.Contains(Stat(o, ExaltedSanctum.Protocol.StatsType.AccountId)); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
