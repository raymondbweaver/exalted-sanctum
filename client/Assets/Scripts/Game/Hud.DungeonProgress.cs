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
        private static float since, fullAt = -1f;
        private static float[] litAt = new float[0];

        public const float FlashSeconds = 0.3f, FullSeconds = 0.5f;

        public static void OnNotice(TypedNotificationPacket n)
        {
            int was = Value;
            if (n.Flag == Fresh) { Title = n.Text ?? ""; Shown = true; was = 0; }
            else if (!Shown) return;
            Max = Mathf.Max(0, n.A);
            Value = Mathf.Clamp(n.B, 0, Max);
            since = Time.time;
            if (litAt.Length < Max) System.Array.Resize(ref litAt, Max);
            for (int k = was; k < Value; k++) litAt[k] = Time.time;
            fullAt = Max > 0 && Value >= Max ? Time.time : -1f;
        }

        public static void Forget(float enteredAt)
        {
            if (Shown && fullAt >= 0f && Time.time - fullAt >= FullSeconds) { Hide(); return; }
            if (!Shown || since >= enteredAt) return;
            Hide();
        }

        private static void Hide()
        {
            Shown = false;
            Title = "";
            Max = Value = 0;
            fullAt = -1f;
        }

        public static Color StepColour(int k)
        {
            float age = k < litAt.Length ? Time.time - litAt[k] : FlashSeconds;
            return age < FlashSeconds ? Color.Lerp(Color.white, Done, Mathf.Clamp01((age - FlashSeconds * 0.6f) / (FlashSeconds * 0.4f))) : Done;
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
                if (k < Value) HudArt.Sliced(r, "quests_checkbox_done_mask", StepColour(k));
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
// Last modified by raymond at 11:41 AM EST December 8th, 2026
