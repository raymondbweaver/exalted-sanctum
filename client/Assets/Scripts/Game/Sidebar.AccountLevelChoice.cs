using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color AlChoiceName = new Color32(0xFF, 0xFF, 0x8F, 255), AlChoiceBand = new Color32(0x19, 0x19, 0x1B, 255),
            AlChoiceRow = new Color32(0x26, 0x26, 0x26, 255);
        private const float AlChoiceSlot = 72f, AlChoicePitch = 78f;

        private int alChoosing;
        private int alChosen;
        private float alChoiceScroll;

        private void StopAccountChoice() { alChoosing = 0; alClaimTo = 0; }

        private Rect AlChoiceRect { get { return new Rect(MenuUi.W / 2f - 248.9f, MenuUi.H / 2f - 165.2f, 497.8f, 330.35f); } }

        private int DrawAccountChoicePopup(Event e)
        {
            var tier = AccountTrack.Get(alChoosing);
            if (tier == null || !tier.Choose) { StopAccountChoice(); return 0; }
            var r = AlChoiceRect;
            MenuUi.Popup(r, "Choose mission rewards");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red")) { StopAccountChoice(); return 0; }
            var band = new Rect(r.x + 20f, r.y + 82.3f - 26.9f, r.width - 40f, 53.8f);
            MenuUi.Fill(band, AlChoiceBand);
            MenuUi.Text(band, tier.Level + ": " + tier.Name, 22f, AlChoiceName, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(r.x, r.y + 137f - 10f, r.width, 20f), "Choose rewards", 16f, Color.white, TextAnchor.MiddleCenter);

            var row = new Rect(r.x + 11f, r.y + 202f - 44f, r.width - 22f, 88f);
            MenuUi.Fill(row, AlChoiceRow);
            int n = tier.Rewards.Length, hover = 0;
            float wide = n * AlChoicePitch - (AlChoicePitch - AlChoiceSlot), spare = Mathf.Max(0f, wide - (row.width - 16f));
            if (e.type == EventType.ScrollWheel && row.Contains(MenuUi.Mouse)) alChoiceScroll += e.delta.y * 26f;
            alChoiceScroll = Mathf.Clamp(alChoiceScroll, 0f, spare);
            float left = spare > 0f ? row.x + 8f - alChoiceScroll : row.center.x - wide / 2f;
            bool clip = e.type == EventType.Repaint;
            if (clip) BeginViewport(row);
            for (int i = 0; i < n; i++)
            {
                var slot = new Rect(left + i * AlChoicePitch, row.center.y - AlChoiceSlot / 2f, AlChoiceSlot, AlChoiceSlot);
                if (slot.xMax < row.x || slot.x > row.xMax) continue;
                int item = DrawAlReward(slot, tier.Rewards[i], host.Me);
                if (i == alChosen) MenuUi.Fill(slot, new Color(1f, 1f, 1f, 0.5f));
                if (!row.Contains(MenuUi.Mouse) || !slot.Contains(MenuUi.Mouse)) continue;
                hover = item;
                if (AlClicked(slot, MenuUi.Mouse, e)) alChosen = i;
            }
            if (clip) GUI.EndClip();
            if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "OK"))
            {
                int level = alChoosing;
                alChoosing = 0;
                SendAccountClaim(level, alChosen);
            }
            return hover;
        }

        private static void DrawAlTenth(Rect card, bool done)
        {
            Color c = done ? (Color)new Color32(0x40, 0x40, 0x40, 255) : new Color32(0x6E, 0x6E, 0x6E, 255);
            foreach (float x in new[] { card.x - 5f, card.xMax + 5f - 29f })
            {
                AlFill(new Rect(x, card.y - 5.4f, 29f, 29f), c);
                AlFill(new Rect(x, card.yMax + 5.4f - 29f, 29f, 29f), c);
            }
        }

        private static int AlUnlockPicture(int level)
        {
            switch (level)
            {
                case AccountLevels.PetYard: return 0x0753;

                case AccountLevels.Forge: return 0x7e94;
                case AccountLevels.Crucible: return 0x44CD;
                default: return 0;
            }
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
