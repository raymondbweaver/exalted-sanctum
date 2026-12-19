using System.Globalization;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        internal const float LeaveWait = 5f;

        private float leftAt = -1f;
        private float loadTextHeld;

        private bool Leaving { get { return leftAt >= 0f; } }

        private void LeaveOnSend(ClientPacket packet)
        {
            if (Leaving || screen != Screen.Playing || dead != null) return;
            if (packet is EscapePacket) { if (mapName == "Nexus") return; }
            else if (packet is UsePortalPacket up)
            {
                var o = world.Find(up.ObjectId);
                if (o == null || o.Info == null || !(o.Info.IsPortal || o.Info.Class == "GuildHallPortal") || o.Info.TeleportingPortal) return;
            }
            else return;
            BeginLoading(null);
            loadTextHeld = 1e6f;
            screen = Screen.Connecting;
            leftAt = Time.time;
            lastFrameMs = -1;
            Debug.Log("Loading screen up at the press, before the Reconnect");
        }

        private void ReconnectAnswered(string name)
        {
            if (!Leaving) { BeginLoading(name); return; }
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "Reconnect came {0:0.000} s after the loading screen went up", Time.time - leftAt));
            loadTitle = string.IsNullOrEmpty(name) ? "Exalted Sanctum" : name;
            loadTip = PickTip(loadTitle);
            loadTextHeld = Mathf.Max(0f, LoadElapsed() - LoadTextDelay);
            leftAt = -1f;
            mapLoad.Reset();
        }

        private void CancelLeaving(string why)
        {
            if (!Leaving) return;
            leftAt = -1f;
            if (screen == Screen.Connecting) screen = Screen.Playing;
            Debug.Log("Loading screen down again: " + why);
        }

        private void LeaveRefused(string name, int stars, string text)
        {
            if (Leaving && stars == -1 && (name == "*Error*" || string.IsNullOrEmpty(name))) CancelLeaving("the server said: " + text);
        }

        private void CheckLeaving()
        {
            if (Leaving && Time.time - leftAt > LeaveWait) CancelLeaving("no Reconnect in " + LeaveWait + " s");
        }

    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
