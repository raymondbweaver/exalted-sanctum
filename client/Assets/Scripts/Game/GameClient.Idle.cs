using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private float lastActivity;
        private Vector3 lastMouse;
        private int idleWarned;
        internal static float IdleMinuteSeconds = 60f;

        private void CheckIdle()
        {
            if (Input.anyKeyDown || (Input.mousePosition - lastMouse).sqrMagnitude > 0.01f || Input.GetAxisRaw("Mouse ScrollWheel") != 0f)
            {
                lastActivity = Time.time; idleWarned = 0;
            }
            lastMouse = Input.mousePosition;
            if (lastActivity <= 0f) lastActivity = Time.time;
            float minutes = (Time.time - lastActivity) / IdleMinuteSeconds;
            if (minutes >= 20f)
            {
                Fail("You were disconnected for being idle for 20 minutes.");
                lastActivity = 0f; idleWarned = 0;
            }
            else if (minutes >= 15f && idleWarned < 15) { idleWarned = 15; AddChat("*Client*", "You have been idle for 15 minutes, you will disconnected if you are idle for more than 20 minutes."); }
            else if (minutes >= 10f && idleWarned < 10) { idleWarned = 10; AddChat("*Client*", "You have been idle for 10 minutes, you will disconnected if you are idle for more than 20 minutes."); }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
