using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const float LoadSpinnerSize = 0.1058f;

        private static void LoadTextRise(float shown, float H, out float titleA, out float titleDy, out float tipA, out float tipDy)
        {
            float a = Mathf.Clamp01(shown / 0.1f), q = Mathf.Clamp01(shown / 0.2f);
            titleA = 1f - (1f - a) * (1f - a);
            titleDy = 40f / 1442f * H * (1f - q) * (1f - q);
            float t = shown - 1f / 30f;
            tipA = Mathf.Clamp01(t / 0.2f);
            float r = Mathf.Clamp01(t / 0.3f);
            tipDy = 15f / 1442f * H * (1f - r) * (1f - r);
        }

        public const float ArrivedSeconds = 3.43f;

        private void DecodeRealmAhead()
        {
            foreach (var info in data.Objects.Values)
            {
                if (!info.InRealm) continue;
                sheets.DecodeAhead(info.Texture.Sheet);
                foreach (var t in info.Textures) sheets.DecodeAhead(t.Sheet);
                foreach (var p in info.Projectiles)
                {
                    ObjectInfo art;
                    if (!string.IsNullOrEmpty(p.ObjectId) && data.ObjectsById.TryGetValue(p.ObjectId, out art)) sheets.DecodeAhead(art.Texture.Sheet);
                }
            }
            foreach (var f in RealmSheetsLearned()) sheets.DecodeFileAhead(f);
            if (sheets.NeededFiles == null) sheets.NeededFiles = new System.Collections.Generic.HashSet<string>();
        }

        private static string RealmSheetsPath { get { return System.IO.Path.Combine(Application.persistentDataPath, "realm-sheets.txt"); } }
        private System.Collections.Generic.HashSet<string> realmSheets;

        private System.Collections.Generic.HashSet<string> RealmSheetsLearned()
        {
            if (realmSheets != null) return realmSheets;
            realmSheets = new System.Collections.Generic.HashSet<string>();
            try { if (System.IO.File.Exists(RealmSheetsPath)) foreach (var l in System.IO.File.ReadAllLines(RealmSheetsPath)) if (l.Trim().Length > 0) realmSheets.Add(l.Trim()); }
            catch (System.Exception e) { Debug.LogWarning("realm-sheets.txt not read: " + e.Message); }
            return realmSheets;
        }

        private void KeepRealmSheets()
        {
            var needed = sheets != null ? sheets.NeededFiles : null;
            if (needed == null) return;
            sheets.NeededFiles = null;
            int was = RealmSheetsLearned().Count;
            realmSheets.UnionWith(needed);
            if (realmSheets.Count == was) return;
            try { System.IO.File.WriteAllLines(RealmSheetsPath, new System.Collections.Generic.List<string>(realmSheets).ToArray()); }
            catch (System.Exception e) { Debug.LogWarning("realm-sheets.txt not written: " + e.Message); }
        }

        private float LoadElapsed()
        {
            return Time.time - loadStarted;
        }

        private void ArrivedNotice()
        {
            if (mapName == "Vault") Notices.Add("Connecting to " + mapName, Notices.Kind.Plain, ArrivedSeconds);
            MenuUi.ReleaseBig();
            ReleaseSplash();
        }

        private string loadTitle = "Exalted Sanctum", loadTip = MapTips["Init Game"][0];
        private float loadStarted;

        private MapLoad mapLoad;

        private void BeginLoading(string title)
        {
            loadTitle = string.IsNullOrEmpty(title) ? "Exalted Sanctum" : title;
            loadTip = PickTip(loadTitle);
            loadStarted = Time.time; loadTextHeld = 0f;
            loadDifficulty = -1;
            mapLoad.Reset();
        }

        private void GotoToMe()
        {
        }

        private void EnterWorld()
        {
            screen = Screen.Playing; status = ""; AudioManager.PlayAfterFrame("other_warp_done", AudioManager.MapEntrySoundDelay);
            LoadTimes.Mark("world shown"); firstWorldFrame = LoadTimes.Running;
            world.Fx.EntranceAtLift(me);
            ArrivedNotice();
        }

        private const float LoadTextDelay = 0.7f;
        private static readonly Vector3[] LoadDiamonds = { new Vector3(773, 88, 93), new Vector3(1737, 858, 94), new Vector3(1380, 1225, 94) };
        private static readonly Vector3[] LoadSquares = { new Vector3(1027, 85, 17), new Vector3(1398, 98, 17), new Vector3(709, 247, 17), new Vector3(1634, 455, 17), new Vector3(755, 690, 17), new Vector3(1879, 714, 17), new Vector3(1880, 1102, 17) };

        private void DrawLoading(float alpha = 1f)
        {
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            float u = H / 1250f, cx0 = W / 2f - 1000f * u;
            var old = GUI.color; var matrix = GUI.matrix;
            var white = Texture2D.whiteTexture;
            GUI.color = new Color(0.016f, 0.016f, 0.016f, alpha); GuiBatch.DrawTexture(new Rect(0, 0, W, H), white);
            GUI.color = new Color(0.07f, 0.07f, 0.07f, alpha);
            foreach (var d in LoadDiamonds)
            {
                float x = cx0 + d.x * u, y = d.y * u, s = d.z * u / 1.4142f;
                GUIUtility.RotateAroundPivot(45f, new Vector2(x, y));
                GuiBatch.DrawTexture(new Rect(x - s, y - s, 2 * s, 2 * s), white);
                GUI.matrix = matrix;
            }
            GUI.color = new Color(0.075f, 0.075f, 0.075f, alpha);
            foreach (var q in LoadSquares) GuiBatch.DrawTexture(new Rect(cx0 + (q.x - q.z) * u, (q.y - q.z) * u, 2 * q.z * u, 2 * q.z * u), white);
            GUI.color = new Color(0.33f, 0.33f, 0.33f, alpha);
            float m = 20f * u, t = Mathf.Max(2f, 3f * u), gap = 70f * u;
            GuiBatch.DrawTexture(new Rect(m + gap, m, W - 2 * (m + gap), t), white); GuiBatch.DrawTexture(new Rect(m + gap, H - m - t, W - 2 * (m + gap), t), white);
            GuiBatch.DrawTexture(new Rect(m, m + gap, t, H - 2 * (m + gap)), white); GuiBatch.DrawTexture(new Rect(W - m - t, m + gap, t, H - 2 * (m + gap)), white);
            float n = 34f * u;
            foreach (var c in new[] { new Vector2(m, m), new Vector2(W - m - n, m), new Vector2(m, H - m - n), new Vector2(W - m - n, H - m - n) })
            {
                GuiBatch.DrawTexture(new Rect(c.x, c.y, n, t), white); GuiBatch.DrawTexture(new Rect(c.x, c.y, t, n), white);
                GuiBatch.DrawTexture(new Rect(c.x, c.y + n - t, n, t), white); GuiBatch.DrawTexture(new Rect(c.x + n - t, c.y, t, n), white);
            }
            GUI.color = new Color(1f, 1f, 1f, alpha);
            float elapsed = LoadElapsed();
            WindowFade.Spinner(new Vector2(W / 2f, H / 2f), LoadSpinnerSize * H, elapsed);
            GUI.color = old;
            float textDelay = LoadTextDelay + loadTextHeld;
            if (elapsed >= textDelay)
            {
                float cu = H / DeathUi.CanvasH, shown = elapsed - textDelay;
                var title = DeathUi.S(Mathf.RoundToInt(48f * cu));
                var tip = DeathUi.S(Mathf.RoundToInt(26f * cu));
                float titleA, titleDy, tipA, tipDy;
                LoadTextRise(shown, H, out titleA, out titleDy, out tipA, out tipDy);
                UiText.Flat(new Rect(0, H * 0.59f - 30f * u + titleDy, W, 60f * u), loadTitle, title, new Color(0xFC / 255f, 0xC2 / 255f, 0f, alpha * titleA));
                float tipY = H * 0.654f - 20f * u;
                if (loadDifficulty > 0)
                {
                    float rowY = H * 0.59f + titleDy + LoadRowBelowTitle * cu;
                    LoadDifficultyRow(new Vector2(W / 2f, rowY), cu, loadDifficulty / 1000f, Time.time - Mathf.Max(loadDifficultyAt, loadStarted + textDelay), alpha);
                    tipY = rowY + LoadTipBelowRow * cu - 20f * u;
                }
                if (Options.Bool(OptionRows.ShowTipsOption, true)) UiText.Flat(new Rect(0, tipY + tipDy, W, 40f * u), loadTip, tip, new Color(0.773f, 0.773f, 0.773f, alpha * tipA));
            }
            if (elapsed > 10f)
                UiText.Flat(new Rect(0, H - 90f * u, W, 40f * u), "Loading the character takes longer than usual...", DeathUi.S(Mathf.RoundToInt(18f * H / DeathUi.CanvasH)), new Color(0.6f, 0.6f, 0.6f, alpha));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
