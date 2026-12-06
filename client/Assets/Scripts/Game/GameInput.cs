using UnityEngine;

namespace ExaltedSanctum.Game
{
    public interface IGameInput
    {
        Vector2 MoveDirection { get; }
        bool NexusPressed { get; }
        bool UsePortalPressed { get; }
        bool FireHeld { get; }
        float RotateDirection { get; }
        bool ResetViewPressed { get; }
        int ZoomStep { get; }
        bool TryGetAimAngle(Camera cam, Vector2 playerServerPos, out float angle);
    }

    public sealed class KeyboardMouseInput : IGameInput
    {
        public static bool Typing;

        public static bool Confused;

        public static bool Dragging;

        public static bool AutoFire;

        public Vector2 MoveDirection
        {
            get
            {
                if (Typing) return Vector2.zero;
                float dx = 0, dy = 0;
                bool left = Options.Held(Act.MoveLeft) || Input.GetKey(KeyCode.LeftArrow), right = Options.Held(Act.MoveRight) || Input.GetKey(KeyCode.RightArrow);
                bool up = Options.Held(Act.MoveUp) || Input.GetKey(KeyCode.UpArrow), down = Options.Held(Act.MoveDown) || Input.GetKey(KeyCode.DownArrow);
                if (Confused) { bool l = left, r = right, u = up, d = down; left = d; down = l; right = u; up = r; }
                if (left) dx -= 1;
                if (right) dx += 1;
                if (up) dy -= 1;
                if (down) dy += 1;
                return new Vector2(dx, dy);
            }
        }

        public bool NexusPressed { get { return !Typing && Options.Down(Act.EscapeNexus); } }
        public bool UsePortalPressed { get { return !Typing && Options.Down(Act.Interact); } }
        public float RotateDirection { get { return Typing || !Options.Bool("camRotate", true) ? 0f : ((Options.Held(Act.RotateRight) ? 1f : 0f) - (Options.Held(Act.RotateLeft) ? 1f : 0f)) * (Confused ? -1f : 1f); } }
        public int ZoomStep
        {
            get
            {
                if (Typing) return 0;
                return (Options.Down(Act.CamZoomIn) ? 1 : 0) - (Options.Down(Act.CamZoomOut) ? 1 : 0);
            }
        }
        public bool ResetViewPressed { get { return !Typing && Options.Down(Act.ResetCamera); } }

        public bool FireHeld
        {
            get
            {
                bool overSidebar = Input.mousePosition.x > UnityEngine.Screen.width - Sidebar.PixelWidth;
                bool shooting = Shooting(Options.Down(Act.Attack), Options.Held(Act.Attack));
                                return !Typing && !Dragging && !overSidebar && (shooting || AutoFire);
            }
        }

        public static bool WindowOpen;
        private static bool swallowing;

        public static bool Shooting(bool pressed, bool held)
        {
            if (!held) swallowing = false;
            else if (pressed && WindowOpen && !Dragging) swallowing = true;
            return held && !swallowing;
        }

        public static Vector2 MouseOffset()
        {
            float pixelsPerTile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            float dx = (Input.mousePosition.x - (UnityEngine.Screen.width - Sidebar.PixelWidth) / 2f) / pixelsPerTile;
            float dy = (Input.mousePosition.y - WorldView.PlayerScreenY) / pixelsPerTile;
            float r = WorldView.Yaw * Mathf.Deg2Rad;
            float wx = dx * Mathf.Cos(r) - dy * Mathf.Sin(r), wy = dx * Mathf.Sin(r) + dy * Mathf.Cos(r);
            return new Vector2(wx, -wy);
        }

        public bool TryGetAimAngle(Camera cam, Vector2 playerServerPos, out float angle)
        {
            var o = MouseOffset();
            angle = Mathf.Atan2(o.y, o.x);
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
