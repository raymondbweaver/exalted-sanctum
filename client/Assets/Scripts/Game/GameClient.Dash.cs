using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private Particles.Dash dash;
        private int dashState, dashCoolMs;

        private Vector2 dashFrom, dashTo;
        private float dashAt = -1f, dashFlight, dashSafeUntil, dashTrailAt = -1f;
        private int dashPostMs;
        private Color dashColor;
        void ICombatHost.StartDash(Vector2 to, float tilesPerMs, int postCondMs, Color color)
        {
            dashFrom = myPos; dashTo = to; dashAt = Time.time; dashPostMs = postCondMs; dashColor = color;
            dashFlight = Vector2.Distance(myPos, to) / Mathf.Max(0.0001f, tilesPerMs) / 1000f;
            dashTrailAt = Time.time + 0.4f * dashFlight;
        }
        bool ICombatHost.Dashing { get { return dashAt >= 0f; } }
        bool ICombatHost.DashUnhittable { get { return dashAt >= 0f || Time.time < dashSafeUntil; } }

        private void DashStep()
        {
            float t = dashFlight > 0f ? (Time.time - dashAt) / dashFlight : 1f;
            myPos = world.MovePlayer(myPos, Vector2.Lerp(dashFrom, dashTo, Mathf.Min(1f, t)));
            if (t >= 1f || Vector2.Distance(myPos, dashTo) < 0.01f || Time.time - dashAt > dashFlight + 0.4f) EndDash();
        }

        private void EndDash()
        {
            if (dashAt < 0f) return;
            dashAt = -1f;
            dashSafeUntil = Time.time + dashPostMs / 1000f;
            ((ICombatHost)this).SendNow(new DashEndPacket { Time = NowMs });
            sidebar.DashEnded();
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
