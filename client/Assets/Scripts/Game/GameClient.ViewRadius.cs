using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private int viewRadiusSent;
        private float viewRadiusSentAt = -1f;

        private void SyncViewRadius()
        {
            if (con == null || myObjectId < 0) return;
            int need = WorldView.ViewRadiusNeeded();
            if (need == viewRadiusSent) return;
            if (viewRadiusSent != 0 && Time.unscaledTime - viewRadiusSentAt < 0.5f) return;
            con.Send(new ViewRadiusPacket { Radius = (byte)Mathf.Clamp(need, 0, 255) });
            viewRadiusSent = need;
            viewRadiusSentAt = Time.unscaledTime;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
