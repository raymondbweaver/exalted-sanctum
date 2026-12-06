using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class DavyKeys
    {
        public const byte Flag = 34;
        public static readonly string[] Words = { "purple", "green", "red", "yellow" };
        private static readonly string[] Locked = { "keybg1", "keybg3", "keybg2", "keybg4" };
        private static readonly string[] Taken = { "purplekey", "greenkey", "redkey", "yellowkey" };
        public static bool Shown { get; private set; }
        public static readonly bool[] Held = new bool[4];
        private static float since;

        public static bool OnNotice(string text, byte flag)
        {
            if (flag != Flag || text == null) return false;
            if (text == "showKeyUI") { Shown = true; since = Time.time; return true; }
            int k = System.Array.IndexOf(Words, text);
            if (k < 0) return false;
            Shown = true;
            Held[k] = true;
            since = Time.time;
            return true;
        }

        public static void Forget(float enteredAt)
        {
            if (!Shown || since >= enteredAt) return;
            Shown = false;
            for (int k = 0; k < 4; k++) Held[k] = false;
        }

        public const float Height = 32f;

        public static void Draw(float y)
        {
            HudArt.Sliced(new Rect(9f, y, 220f, 28f), "hud_keys_back", new Color(1f, 1f, 1f, 0xbf / 255f));
            for (int k = 0; k < 4; k++)
                HudArt.Draw(KeyRect(y, k), Held[k] ? Taken[k] : Locked[k]);
        }

        public static Rect KeyRect(float y, int k) { return new Rect(4f + 15f + 52f * k, y + 5f, 42f, 16f); }
    }

    public sealed partial class Hud
    {
        public Rect DavyKeysDrawn;

        private float DrawDavyKeys(float y)
        {
            DavyKeys.Forget(EnteredAt);
            DavyKeysDrawn = new Rect(4f, y, 230f, 0f);
            if (!DavyKeys.Shown) return 0f;
            DavyKeys.Draw(y);
            DavyKeysDrawn = new Rect(4f, y, 230f, DavyKeys.Height);
            return DavyKeys.Height;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
