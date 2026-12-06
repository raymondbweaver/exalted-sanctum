using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class DungeonProgress
    {
        public const byte Fresh = 0x2a, Step = 0x28;
        public static bool Shown { get; private set; }
        public static string Title = "";
        public static int Max, Value;
        private static float since;

        public static void OnNotice(TypedNotificationPacket n)
        {
            if (n.Flag == Fresh) { Title = n.Text ?? ""; Shown = true; }
            else if (!Shown) return;
            Max = Mathf.Max(0, n.A);
            Value = Mathf.Clamp(n.B, 0, Max);
            since = Time.time;
        }

        public static void Forget(float enteredAt)
        {
            if (!Shown || since >= enteredAt) return;
            Shown = false;
            Title = "";
            Max = Value = 0;
        }

        public const float Height = 48f;
        private static readonly Color Back = new Color(0f, 0.83f, 1f, 0.75f), Done = new Color(0f, 0.83f, 1f, 1f);

        public static void Draw(float y)
        {
            HudArt.Sliced(new Rect(9f, y, 220f, 44f), "hud_keys_back", Back);
            HudArt.Text(new Rect(17f, y + 5f, 204f, 18f), Title, 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers, 10f);
            for (int k = 0; k < Max; k++)
            {
                var r = StepRect(y, k, Max);
                HudArt.Sliced(r, "quests_checkbox");
                if (k < Value) HudArt.Sliced(r, "quests_checkbox_done_mask", Done);
            }
        }

        public static Rect StepRect(float y, int k, int max)
        {
            float w = (204f - 2f * (max - 1)) / max;
            return new Rect(17f + (w + 2f) * k, y + 22f, w, 16f);
        }
    }

    public sealed partial class Hud
    {
        public Rect DungeonProgressDrawn;

        private float DrawDungeonProgress(float y)
        {
            DungeonProgress.Forget(EnteredAt);
            DungeonProgressDrawn = new Rect(4f, y, 230f, 0f);
            if (!DungeonProgress.Shown || DungeonProgress.Max <= 0) return 0f;
            DungeonProgress.Draw(y);
            DungeonProgressDrawn = new Rect(4f, y, 230f, DungeonProgress.Height);
            return DungeonProgress.Height;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
