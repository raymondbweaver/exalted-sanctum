using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const string UnlockPopupKey = "accountUnlockPopup";
        private int unlockSeenLevel = -1;
        private int unlockSeenAccount = -1;

        private static string UnlockKey(int account) { return UnlockPopupKey + TestPrefs.Scope + "_" + account; }

        private struct UnlockPopup
        {
            public string Title, Text, Sprite; public int[] Icons; public float Size;
        }

        private static UnlockPopup UnlockFor(string feature)
        {
            switch (feature)
            {
                case "forge": return new UnlockPopup { Title = "Blacksmith Unlocked", Text = "The Blacksmith has been unlocked!\nGo check it out in the Vault.", Icons = new[] { 0x708, 0xb900 }, Sprite = "fireforge-points", Size = 48f };
                case "enchantments": return new UnlockPopup { Title = "Enchanter Unlocked", Text = "The Enchanter has been unlocked!\nGo check it out in the Vault.", Icons = new[] { 0, 0xA207 }, Sprite = "enchant", Size = 48f };
                case "pets": return new UnlockPopup { Title = "Pet Yard Unlocked", Text = "The Pet Yard has been unlocked!\nGo check it out through the related portal in the Nexus or the Vault.", Icons = new[] { 0x8001, 0x0753, 0xc85 }, Size = 48f };
                case "crucible": return new UnlockPopup { Title = "The Crucible Unlocked", Text = "The Crucible has been unlocked!\nGo check it out near the center of the Nexus.", Icons = new[] { 0x44CD }, Size = 62f };
            }
            return default(UnlockPopup);
        }

        internal static System.Collections.Generic.List<string> UnlockedBetween(int from, int to)
        {
            var got = new System.Collections.Generic.List<string>();
            for (int l = from + 1; l <= to; l++) { string f = UnlockedAt(l); if (f != null) got.Add(f); }
            return got;
        }

        internal static string UnlockedAt(int level)
        {
            if (level == AccountLevels.Forge) return "forge";
            if (level == AccountLevels.PetYard) return "pets";
            if (level == AccountLevels.Enchanter) return "enchantments";
            if (level == AccountLevels.Crucible) return "crucible";
            return null;
        }

        public void DrawAccountUnlockPopup(WorldObject me)
        {
            if (me == null) return;
            int level = AccountLevelOf(me), account = Stat(me, StatsType.AccountId);
            if (account != unlockSeenAccount) { unlockSeenAccount = account; unlockSeenLevel = -1; PlayerPrefs.DeleteKey(UnlockPopupKey); }
            string key = UnlockKey(account);
            if (unlockSeenLevel >= 0 && level > unlockSeenLevel)
            {
                var got = UnlockedBetween(unlockSeenLevel, level);
                if (got.Count > 0)
                {
                    string queued = PlayerPrefs.GetString(key, "");
                    foreach (var f in got) if (System.Array.IndexOf(queued.Split(','), f) < 0) queued = queued.Length == 0 ? f : queued + "," + f;
                    PlayerPrefs.SetString(key, queued); PlayerPrefs.Save();
                }
            }
            unlockSeenLevel = level;
            string all = PlayerPrefs.GetString(key, "");
            if (all.Length == 0) return;
            int comma = all.IndexOf(',');
            string feature = comma < 0 ? all : all.Substring(0, comma), rest = comma < 0 ? "" : all.Substring(comma + 1);
            var p = UnlockFor(feature);
            if (p.Title == null) { SetUnlockQueue(key, rest); return; }

            var e = Event.current;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            float W = MenuUi.W, H = MenuUi.H;
            var r = new Rect(W / 2f - 250f, H / 2f - 140f, 500f, 280f);
            MenuUi.Popup(r, p.Title);
            MenuUi.Text(new Rect(r.x + 20f, r.y + 95f - 43.5f, 460f, 87f), p.Text, 24f, Color.white, TextAnchor.MiddleCenter, true);
            DrawUnlockIcons(r, p);
            if (MenuUi.Button(new Rect(r.center.x - 60f, r.center.y + 112f - 16f, 120f, 32f), "Got It!"))
            {
                SetUnlockQueue(key, rest);
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

        private static void SetUnlockQueue(string key, string queued)
        {
            if (queued.Length == 0) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, queued);
            PlayerPrefs.Save();
        }

        private void DrawUnlockIcons(Rect r, UnlockPopup p)
        {
            float cy = r.y + 179f, left = r.center.x + 0.46f - 230.46f, right = r.center.x + 0.46f + 230.46f;
            float[] xs = p.Icons.Length == 1 ? new[] { r.center.x + 0.46f } : new[] { left + 82.46f, r.center.x + 0.46f, right - 82.54f };
            for (int i = 0; i < xs.Length; i++)
            {
                int type = i < p.Icons.Length ? p.Icons[i] : 0;
                var box = new Rect(xs[i] - p.Size / 2f, cy - p.Size / 2f, p.Size, p.Size);
                if (type > 0) UnlockPicture(box, type);
                else if (p.Sprite == "fireforge-points") ForgeImage(new Rect(xs[i] - 31f, cy - 31f, 62f, 62f), p.Sprite);
                else if (p.Sprite == "enchant") ForgeImage(box, i == 0 ? "greenDust" : "redDust");
            }
        }

        private void UnlockPicture(Rect box, int type)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(type, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            if (sp == null) return;
            GuiBatch.DrawTexture(MenuUi.Px(box), sp.texture, ScaleMode.ScaleToFit);
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
