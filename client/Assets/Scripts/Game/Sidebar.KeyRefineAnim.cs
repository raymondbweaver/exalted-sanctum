using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal const float RefineOpenSeconds = 2f / 15f, RefineConfirmOpenSeconds = 3f / 15f, RefineHoldSeconds = 0.6f, RefineOutlineSeconds = 0.5f,
            RefineFlashAfter = 1.6f, RefineFlashFrameSeconds = 1f / 15f, RefineLockSeconds = 0.41666666f, RefineLockAlpha = 0.21568628f;
        private static readonly float[] RefineFlashAlpha = { 0.67f, 1f, 0.5f };
        internal const float RefineRaysSeconds = 2.5f, RefineShinePeriod = 6.6f, RefineShineFirst = 0.37f, RefineShineSeconds = 2.2f;
        private const float RefineShineSpeed = 1.2f, RefineShineAlpha = 0.85f;
        private static float RefineFlashEnd { get { return RefineFlashAfter + RefineFlashAlpha.Length * RefineFlashFrameSeconds; } }

        private float refineOpenedAt = -100f, refineConfirmAt = -100f, refineAnswerAt = -100f;
        private byte refineSentAction;
        private bool refineFlashSounded = true;
        private DungeonModList refineOldList;
        private readonly float[] refineLockAt = new float[8];

        private float refineTestNow = -1f;
        private float RefineNow { get { return refineTestNow >= 0f ? refineTestNow : Time.realtimeSinceStartup; } }
        private float RefineSince(float at) { return RefineNow - at; }

        private bool RefineBusy { get { return refineSending || RefineSince(refineAnswerAt) < RefineFlashAfter + RefineFlashAlpha.Length * RefineFlashFrameSeconds; } }

        private DungeonModList RefineShownList()
        {
            if (refineOldList != null && (refineSending || RefineSince(refineAnswerAt) < RefineFlashAfter)) return refineOldList;
            return RefineList();
        }

        private void RefineAnimTick()
        {
            if (!refineFlashSounded && RefineSince(refineAnswerAt) >= RefineFlashAfter)
            {
                refineFlashSounded = true;
                refineOldList = null;
                AudioManager.Play(refineSentAction == KeyRefine.Reroll ? "KeyMod_Reroll" : "KeyMod_Upgrade");
            }
        }

        private void RefineAnimStart()
        {
            refineAnswerAt = Time.realtimeSinceStartup;
            refineFlashSounded = false;
        }

        private void DrawRefineFlash(Rect r)
        {
            int frame = Mathf.FloorToInt((RefineSince(refineAnswerAt) - RefineFlashAfter) / RefineFlashFrameSeconds);
            Color hi;
            if (frame < 0 || frame >= RefineFlashAlpha.Length || !GradeHighlight(RefineList().Grade, out hi)) return;
            MenuUi.Fill(r, new Color(hi.r, hi.g, hi.b, RefineFlashAlpha[frame]));
        }

        private void DrawRefineOutline(Rect star)
        {
            float t = RefineSince(refineAnswerAt) - RefineHoldSeconds;
            Color hi;
            if (refineSending || t < 0f || t >= RefineFlashAfter - RefineHoldSeconds || !GradeHighlight(RefineList().Grade, out hi)) return;
            float turned = Mathf.Clamp01(t / RefineOutlineSeconds);
            AtlasDrawTurned(star, "16x16 Dungeon Modifier Star Border UI Large outlines 2", hi, turned);
            AtlasDrawTurned(star, "16x16 Dungeon Modifier Star Border UI Large outlines", hi, turned);
        }

        private static void AtlasDrawTurned(Rect r, string name, Color tint, float turned)
        {
            if (turned >= 1f) { AtlasDraw(r, name, tint, false); return; }
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null || turned <= 0f) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            var px = MenuUi.Px(r);
            var old = GUI.color; GUI.color = old * tint;
            const int n = 48;
            for (int row = 0; row < n; row++)
            {
                int from = -1;
                for (int col = 0; col <= n; col++)
                {
                    bool lit = col < n && RefineTurnOf((col + 0.5f) / n, (row + 0.5f) / n) <= turned;
                    if (lit && from < 0) from = col;
                    if (lit || from < 0) continue;
                    float u0 = from / (float)n, u1 = col / (float)n, v0 = row / (float)n, v1 = (row + 1) / (float)n;
                    GuiBatch.DrawTextureWithTexCoords(new Rect(px.x + u0 * px.width, px.y + v0 * px.height, (u1 - u0) * px.width, px.height / n), t,
                        new Rect((tr.x + u0 * tr.width) / t.width, (tr.yMax - v1 * tr.height) / t.height, (u1 - u0) * tr.width / t.width, tr.height / n / t.height));
                    from = -1;
                }
            }
            GUI.color = old;
        }

        internal static float RefineTurnOf(float x, float y)
        {
            float a = Mathf.Atan2(x - 0.5f, 0.5f - y) / (2f * Mathf.PI);
            return a < 0f ? a + 1f : a;
        }

        private float RefineRaysAlpha()
        {
            float t = RefineSince(refineAnswerAt) - RefineFlashEnd;
            if (refineSending || refineSentAction != KeyRefine.Upgrade || t < 0f || t >= RefineRaysSeconds) return 0f;
            return 1f - t / RefineRaysSeconds;
        }

        private void DrawRefineRays(float cx, float cy)
        {
            float a = RefineRaysAlpha();
            Color hi;
            if (a <= 0f || !GradeHighlight(RefineList().Grade, out hi)) return;
            hi.a = a;
            AtlasDraw(new Rect(cx - 90f, cy - 90f, 180f, 180f), "animation_spiral", hi, false);
        }

        private float RefineShineTime()
        {
            if (RefineBusy) return -1f;
            float since = refineAnswerAt > refineOpenedAt ? RefineSince(refineAnswerAt) - RefineFlashEnd : RefineSince(refineOpenedAt);
            since -= RefineShineFirst;
            if (since < 0f) return -1f;
            float t = since % RefineShinePeriod;
            return t < RefineShineSeconds ? t : -1f;
        }

        private Sprite shineSource;
        private Color[] shinePixels;
        private Color32[] shineOut;
        private Texture2D shineTex;

        private void DrawRefineShine(Rect icon, string grade)
        {
            float t = RefineShineTime();
            Color hi;
            if (t < 0f || Event.current.type != EventType.Repaint || !GradeHighlight(grade, out hi)) return;
            ObjectInfo info;
            if (!data.Objects.TryGetValue(refineItem, out info)) return;
            var sp = sheets.Picture(info);
            if (sp == null) return;
            int w = sp.texture.width, h = sp.texture.height;
            const int fine = 8;
            if (sp != shineSource || shineTex == null)
            {
                shineSource = sp;
                shinePixels = sp.texture.GetPixels();
                shineOut = new Color32[w * fine * h * fine];
                if (shineTex != null) Object.Destroy(shineTex);
                shineTex = new Texture2D(w * fine, h * fine, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            }
            float most = Mathf.Max(hi.r, Mathf.Max(hi.g, hi.b));
            Color32 c = Color.Lerp(new Color(hi.r / most, hi.g / most, hi.b / most), Color.white, 0.2f);
            c.a = (byte)(255f * RefineShineAlpha);
            var clear = new Color32(c.r, c.g, c.b, 0);
            float lead = -1f + RefineShineSpeed * t;
            for (int y = 0; y < h * fine; y++)
                for (int x = 0; x < w * fine; x++)
                {
                    float u = (x + 0.5f) / (w * fine) - (1f - (y + 0.5f) / (h * fine));
                    float back = lead - u;
                    bool on = shinePixels[y / fine * w + x / fine].a > 0.001f && ((back >= 0f && back < 0.26f) || (back >= 0.355f && back < 0.62f));
                    shineOut[y * w * fine + x] = on ? c : clear;
                }
            shineTex.SetPixels32(shineOut);
            shineTex.Apply(false, false);
            var pic = new Rect(icon.x + 3f, icon.y + 3f, icon.width - 6f, icon.height - 6f);
            GuiBatch.DrawTexture(pic, shineTex, ScaleMode.ScaleToFit);
        }

        private float RefineLockAlphaOf(int i, bool locked)
        {
            float p = i < refineLockAt.Length ? Mathf.Clamp01(RefineSince(refineLockAt[i]) / RefineLockSeconds) : 1f;
            return RefineLockAlpha * (locked ? p : 1f - p);
        }

        private void RefineToggleLock(int i)
        {
            refineLocks ^= 1 << i;
            if (i < refineLockAt.Length) refineLockAt[i] = Time.realtimeSinceStartup;
            AudioManager.Play(((refineLocks >> i) & 1) != 0 ? "KeySlot_Lock" : "KeySlot_Unlock");
        }

        private bool refineNoGold;

        private void DrawRefineNoGold()
        {
            var box = new Rect(MenuUi.W / 2f - 160f, MenuUi.H / 2f - 90f, 320f, 180f);
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0x33 / 255f));
            MenuUi.Popup(box, "Not Enough Gold", false);
            MenuUi.Text(new Rect(box.x + 20f, box.y + 56f, box.width - 40f, 56f), "You do not have enough Gold for this item.", 16f, Color.white, TextAnchor.MiddleCenter, true);
            if (MenuUi.Button(RefineNoGoldOk(box), "OK", "button_primary", 18f)) refineNoGold = false;
        }

        private static Rect RefineNoGoldOk(Rect box) { return new Rect(box.center.x - 60f, box.yMax - 50f, 120f, 34f); }

        private static void RefineFrame(Rect r, Color c, float w)
        {
            MenuUi.Fill(new Rect(r.x, r.y, r.width, w), c);
            MenuUi.Fill(new Rect(r.x, r.yMax - w, r.width, w), c);
            MenuUi.Fill(new Rect(r.x, r.y + w, w, r.height - 2f * w), c);
            MenuUi.Fill(new Rect(r.xMax - w, r.y + w, w, r.height - 2f * w), c);
        }

        internal static bool GradeHighlight(string grade, out Color hi)
        {
            string a = null;
            switch (grade)
            {
                case "D": a = "#5AC45A"; break;
                case "C": a = "#677EFF"; break;
                case "B": a = "#AC5EE5"; break;
                case "A": a = "#FBCF3E"; break;
                case "S": a = "#E6227A"; break;
            }
            hi = Color.white;
            return a != null && ColorUtility.TryParseHtmlString(a, out hi);
        }

        private float RefineOpenProgress { get { return Mathf.Clamp01(RefineSince(refineOpenedAt) / RefineOpenSeconds); } }

        private void RefineConfirmOpen(out float scale, out float alpha)
        {
            float p = Mathf.Clamp01(RefineSince(refineConfirmAt) / RefineConfirmOpenSeconds);
            scale = Mathf.Lerp(1.15f, 1f, p);
            alpha = p;
        }

    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
