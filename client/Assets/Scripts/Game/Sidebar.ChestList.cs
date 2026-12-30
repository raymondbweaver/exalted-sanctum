using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static int LastChestLine(List<VaultLine> lines, float room)
        {
            float below = 0f;
            int last = lines.Count;
            for (int i = lines.Count - 1; i >= 0 && below + VaultLineStep(lines[i]) <= room; i--) { below += VaultLineStep(lines[i]); last = i; }
            return last;
        }

        private static float ChestScroll(string id, Rect list, float scroll, int last, int count, Vector2 mouse)
        {
            var track = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
            float handle = last > 0 ? track.height * (count - last) / count : 0f;
            return Mathf.Round(ScrollDrag.Update(id, track, ScrollDrag.Handle(track, handle, Mathf.Floor(scroll), last, true), scroll, last, count - last, true, mouse));
        }

        private static bool ChestLineWords(VaultLine line, float x, float y, float width)
        {
            if (line.Header != null)
            {
                HudArt.Sliced(new Rect(x, y, width, 16f), "divider");
                HudArt.Text(new Rect(x, y - 1f, width, 16f), line.Header, 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                return true;
            }
            if (line.Note == null) return false;
            HudArt.Text(new Rect(x, y - 2f, width, 32f), line.Note, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            return true;
        }

        private static void LockedSlot(Rect slot)
        {
            HudArt.Sliced(slot, "slot_off", new Color(1f, 1f, 1f, 0.2f));
            HudArt.Draw(new Rect(slot.center.x - 12f, slot.center.y - 12f, 24f, 24f), "icon_lock", new Color32(0x66, 0x66, 0x66, 255));
        }

        private static void ChestListEnd(Rect list, int first, int last, int count, bool bar)
        {
            HudArt.Draw(new Rect(list.x + 1f, list.yMax - 17f, list.width - 2f, 16f), "scrollView_gradient_bottom");
            if (last <= 0 || !bar) return;
            float track = list.height - 12f, handle = track * (count - last) / count;
            Fill(new Rect(list.xMax - 10f, list.y + 6f + (track - handle) * first / last, 5f, handle), new Color32(0x7B, 0x7B, 0x7B, 255));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
