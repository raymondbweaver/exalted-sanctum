using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static float InteractReach(ObjectInfo i)
        {
            return i.Class == "InteractiveInfoObject" && i.InfoDistance > 0f ? i.InfoDistance : InteractDistance;
        }

        private const string InfoObjectButton = "Read";
        private WorldObject infoOpenedFor;

        internal static string InfoLines(string s) { return (s ?? "").Replace("\\n", "\n"); }

        private static ActivateInfo InfoObjectPopup(ObjectInfo info)
        {
            var a = new ActivateInfo { Kind = "ShowInfoPopup" };
            a.Attributes["title"] = InfoObjectTitle(info);
            a.Attributes["text"] = info.InfoText;
            a.Attributes["image"] = info.InfoImage;
            return a;
        }

        private static string InfoObjectTitle(ObjectInfo info)
        {
            return info.InfoTitle.Length > 0 ? info.InfoTitle : !string.IsNullOrEmpty(info.DisplayId) ? info.DisplayId : info.Id;
        }

        private void OpenInfoObjectPopup(WorldObject o)
        {
            if (o.Info.InfoText.Length == 0) return;
            infoOpenedFor = o; infoPopup = InfoObjectPopup(o.Info); infoScroll = 0f;
        }

        private void TrackInfoObjectPopup()
        {
            if (infoOpenedFor == null) return;
            if (infoPopup != null && interactive != infoOpenedFor) infoPopup = null;
            if (infoPopup == null) infoOpenedFor = null;
        }

        private void DrawInfoObjectPanel(float y, GUIStyle text)
        {
            if (InteractionPanel(InfoObjectTitle(interactive.Info), null, Grey, LocalMouse, Event.current, InfoObjectButton) == 0)
                OpenInfoObjectPopup(interactive);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
