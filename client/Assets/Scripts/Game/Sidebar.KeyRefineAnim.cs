using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        internal const float RefineOpenSeconds = 2f / 15f, RefineConfirmOpenSeconds = 3f / 15f, RefineHoldSeconds = 0.6f, RefineOutlineSeconds = 0.5f,
            RefineFlashAfter = 1.6f, RefineFlashFrameSeconds = 1f / 15f, RefineLockSeconds = 0.41666666f, RefineLockAlpha = 0.21568628f;
        private static readonly float[] RefineFlashAlpha = { 0.67f, 1f, 0.5f };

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
            hi.a = Mathf.Clamp01(t / RefineOutlineSeconds);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Large outlines 2", hi, false);
            AtlasDraw(star, "16x16 Dungeon Modifier Star Border UI Large outlines", hi, false);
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
// Last modified by raymond at 7:59 PM EST December 14th, 2026
