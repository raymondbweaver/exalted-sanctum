using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        private AcceleratorsPacket.Entry[] accelerators = new AcceleratorsPacket.Entry[0];
        private float acceleratorsAt;
        private const float AcceleratorCell = 24f, AcceleratorGap = 4f;
        private static readonly Rect AcceleratorRow = new Rect(104.7f, 58f - AcceleratorCell / 2f, 0f, AcceleratorCell);

        public void OnAccelerators(AcceleratorsPacket p)
        {
            accelerators = p.Entries;
            acceleratorsAt = Time.realtimeSinceStartup;
        }

        private static string AcceleratorIcon(AcceleratorsPacket.Entry e)
        {
            switch (e.Id)
            {
                case AcceleratorRules.DustVolume: return "icon_dust_drop_volume_accl";
                case AcceleratorRules.ItemSlot: return "icon_ench_drop_chance_accl";
                case AcceleratorRules.Bxp: return "icon_bxp";
                case AcceleratorRules.TierLoot: return "icon_tier_loot_accl";
                default: return "icon_drop_loot_accl";
            }
        }

        private void DrawAccelerators(Vector2 mouse)
        {
            tipEntry = null;
            if (accelerators.Length == 0) return;
            float passed = Time.realtimeSinceStartup - acceleratorsAt;
            int shown = 0;
            AcceleratorsPacket.Entry hover = null;
            Rect hoverCell = default(Rect);
            foreach (var e in accelerators)
            {
                if (e.Seconds >= 0 && e.Seconds - passed <= 0) continue;
                var cell = new Rect(AcceleratorRow.x + shown * (AcceleratorCell + AcceleratorGap), AcceleratorRow.y, AcceleratorCell, AcceleratorCell);
                HudArt.Sliced(cell, "slot_rarity_1");
                HudArt.Draw(new Rect(cell.center.x - 10f, cell.center.y - 10f, 20f, 20f), AcceleratorIcon(e));
                bool over = cell.Contains(mouse);
                if (over) { hover = e; hoverCell = cell; }
                shown++;
            }
            tipEntry = hover; tipAt = new Vector2(mouse.x + 2f, mouse.y + 5f); tipPassed = passed;
        }

        private AcceleratorsPacket.Entry tipEntry;
        private Vector2 tipAt;
        private float tipPassed;

        private const float AccTipWidth = 320f, AccTipLeft = 3f, AccTipPad = 8f, AccTipRow = 24f, AccTipGap = 4f;
        private static readonly Color32 AccTipBack = new Color32(0x22, 0x22, 0x24, 255), AccTipTime = new Color32(0xBC, 0xBC, 0xBC, 255);

        private void DrawAcceleratorTip()
        {
            if (tipEntry == null) return;
            var tipShown = tipEntry;
            tipEntry = null;
            var rows = new List<AcceleratorsPacket.Entry>();
            if (tipShown.Seconds < 0 || tipShown.Seconds - tipPassed > 0) rows.Add(tipShown);
            if (rows.Count == 0) return;
            float contentH = AccTipPad * 2f + rows.Count * AccTipRow + (rows.Count - 1) * AccTipGap;
            var all = new Rect(tipAt.x, tipAt.y, AccTipWidth, contentH);
            HudArt.Sliced(new Rect(all.x - 5f, all.y - 5f, all.width + 13f, all.height + 16f), "tooltip_shadow");
            var content = new Rect(all.x + AccTipLeft, all.y, all.width - AccTipLeft, contentH);
            GuiBatch.DrawTexture(content, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, AccTipBack, 0f, 0f);
            for (int i = 0; i < rows.Count; i++)
            {
                var e = rows[i];
                var row = new Rect(content.x + AccTipPad, content.y + AccTipPad + i * (AccTipRow + AccTipGap), content.width - AccTipPad * 2f, AccTipRow);
                HudArt.Sliced(row, "quests_checkbox_small");
                HudArt.Text(new Rect(row.x + 8f, row.y + 1f, 233f, row.height), string.IsNullOrEmpty(e.Display) ? e.Id : e.Display, 17f, Color.white,
                    TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
                string time = AcceleratorRules.Left(e.Seconds < 0 ? SeasonView.SeasonLeft : (long)(e.Seconds - tipPassed));
                if (string.IsNullOrEmpty(time)) continue;
                float timeW = row.width - 215.61f;
                HudArt.Text(new Rect(row.xMax - 20f - timeW, row.y + 2f, timeW, row.height - 2f), time, 18f, AccTipTime, TextAnchor.MiddleRight, HudArt.Look.Plain, 11f);
                HudArt.Draw(new Rect(row.xMax - 12f - 7f, row.center.y - 7f, 14f, 14f), "clock_icon");
            }
            HudArt.Sliced(new Rect(all.x - 2f, all.y - 5f, all.width + 6f, all.height + 10f), "tooltip_booster");
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
