using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        private AcceleratorsPacket.Entry[] accelerators = new AcceleratorsPacket.Entry[0];
        private float acceleratorsAt;
        private const float AcceleratorCell = 23.4f, AcceleratorGap = 4.7f;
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
                if (e.Seconds - passed <= 0) continue;
                var cell = new Rect(AcceleratorRow.x + shown * (AcceleratorCell + AcceleratorGap), AcceleratorRow.y, AcceleratorCell, AcceleratorCell);
                HudArt.Sliced(cell, "slot_rarity_1");
                HudArt.Draw(new Rect(cell.center.x - 10f, cell.center.y - 10f, 20f, 20f), AcceleratorIcon(e));
                bool over = cell.Contains(mouse);
                if (over) { hover = e; hoverCell = cell; }
                shown++;
            }
            tipEntry = hover; tipAt = new Vector2(hoverCell.x, hoverCell.yMax + 8f); tipPassed = passed;
        }

        private AcceleratorsPacket.Entry tipEntry;
        private Vector2 tipAt;
        private float tipPassed;

        private void DrawAcceleratorTip()
        {
            var hover = tipEntry;
            if (hover == null) return;
            tipEntry = null;
            InfoTip(tipAt, string.IsNullOrEmpty(hover.Display) ? hover.Id : hover.Display, "Time left: " + AcceleratorRules.Left((long)(hover.Seconds - tipPassed)));
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
