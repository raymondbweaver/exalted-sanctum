using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const string EventTipHead = "Active Dungeon Event";
        private const string EventTipBody = "This dungeon has an active event. This mod cannot be unlocked, it is permanent for the duration of the event.";
        private static readonly Color32 EventBorder = new Color32(0xB0, 0xB1, 0xB6, 255), EventBonusText = new Color32(0xD9, 0xD9, 0xD9, 255),
            EventBonusBox = new Color32(0x45, 0x45, 0x47, 255);
        private const float EventTipW = 203f, EventTipGap = 10f;

        private List<DungeonEvent> dungeonEvents = new List<DungeonEvent>();
        private bool refineEventTip;

        public void SetDungeonEvents(string text) { dungeonEvents = DungeonEvents.Read(text); }

        private static long UnixNow { get { return System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(); } }

        private DungeonEvent KeyEventOf(int type)
        {
            if (dungeonEvents.Count == 0) return null;
            var portal = KeyPortal(type);
            return portal == null ? null : DungeonEvents.Active(dungeonEvents, portal.DungeonName, UnixNow);
        }

        private static List<DungeonMods.Row> EventRows(DungeonEvent ev)
        {
            var rows = new List<DungeonMods.Row>();
            if (ev == null) return rows;
            foreach (var m in DungeonModList.Parse(ev.Mods).Mods)
            {
                var row = DungeonMods.RowFor(m);
                row.Category = 0;
                rows.Add(row);
            }
            return rows;
        }

        private static float RefineEventSlotsEnd(Rect r, DungeonEvent ev)
        {
            float y = r.y + 83f;
            foreach (var row in EventRows(ev)) y += ModSlotHeight(row, 256f) + 6f;
            return y;
        }

        private void DrawRefineEventSlots(Rect r, DungeonEvent ev, List<DungeonMods.Row> rows)
        {
            float y = r.y + 83f;
            foreach (var row in EventRows(ev))
            {
                rows.Add(row);
                var slot = new Rect(r.x + 328f, y, 280f, ModSlotHeight(row, 256f));
                InCanvas(() => { DrawModSlot(slot, row); ModAtlas(slot, "attributes_stats_list_mask_border", EventBorder, true); });
                var toggle = RefineLockRect(slot);
                ForgeImage(toggle, "icon_lock_with_bg_dungeonmods");
                RefineFrame(toggle, RefineLockBorder, 2f);
                if (MenuUi.Over(toggle)) refineEventTip = true;
                y = slot.yMax + 6f;
            }
        }

        private static void EventInfoTip(Vector2 m)
        {
            const float w = 253f, headH = 34f;
            float bodyH = MenuUi.TextHeight(EventTipBody, 14f, w - 32f) + 16f;
            var r = new Rect(Mathf.Clamp(m.x - 8f - w, 4f, MenuUi.W - w - 4f), Mathf.Clamp(m.y + 9f, 4f, MenuUi.H - headH - bodyH - 4f), w, headH + bodyH);
            MenuUi.Fill(r, PetPanelBack);
            MenuUi.Fill(new Rect(r.x, r.y, w, headH), PetHead);
            ForgeSliced(new Rect(r.x - 4f, r.y - 4f, r.width + 8f, r.height + 8f), "tooltip_normal");
            MenuUi.Text(new Rect(r.x + 16f, r.y, w - 32f, headH), EventTipHead, 16f, Color.white);
            MenuUi.Text(new Rect(r.x + 16f, r.y + headH + 8f, w - 32f, bodyH - 16f), EventTipBody, 14f, MenuUi.Grey, TextAnchor.UpperLeft, true);
        }

        private static void DrawRefineEventBonus(Rect r)
        {
            float cx = r.x + 179f;
            MenuUi.Text(new Rect(cx - 112f, r.y + 49f, 224f, 18f), "Dungeon Event", 16f, Color.white, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(cx - 50f, r.y + 66f, 100f, 16f), "BONUS", 14f, EventBonusText, TextAnchor.MiddleCenter);
            var box = new Rect(cx - 20f, r.y + 81.5f, 40f, 17f);
            MenuUi.Fill(box, EventBonusBox);
            ForgeImage(new Rect(cx - 8f, box.center.y - 8f, 16f, 16f), "icon_chest");
        }

        private static void TipSprite(Rect r, string name)
        {
            var t = MenuUi.Tex(name);
            if (t != null) { GuiBatch.DrawTexture(r, t, ScaleMode.ScaleToFit); return; }
            if (HudArt.Texture(name) != null) { HudArt.Draw(r, name, Color.white); return; }
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var tr = sp.textureRect;
            GuiBatch.DrawTextureWithTexCoords(r, sp.texture, new Rect(tr.x / sp.texture.width, tr.y / sp.texture.height, tr.width / sp.texture.width, tr.height / sp.texture.height));
        }

        private void DrawKeyEventTip(int itemType, float tipX, float tipBottom)
        {
            var ev = KeyEventOf(itemType);
            if (ev == null) return;
            var rows = EventRows(ev);
            const float pad = 8f, w = 270f, k = EventTipW / w;
            float inner = w - pad * 2f, h = 79f;
            foreach (var row in rows) h += ModSlotHeight(row, inner - 24f) + 4f;
            h += 4f;
            var at = new Vector2(tipX - EventTipGap - EventTipW, tipBottom - h * k);
            var old = GUI.matrix;
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(at.x, at.y, 0f), Quaternion.identity, new Vector3(k, k, 1f));
            try
            {
                var box = new Rect(0f, 0f, w, h);
                Fill(box, FrameGrey);
                Fill(new Rect(2f, 2f, w - 4f, h - 4f), Body);
                HudArt.Text(new Rect(0f, 7f, w, 24f), EventTipHead, 20.2f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(0f, 37f, w, 16f), "BONUS", 14f, EventBonusText, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                var bonus = new Rect(w / 2f - 18f, 55f, 36f, 14f);
                Fill(bonus, EventBonusBox);
                TipSprite(new Rect(w / 2f - 7f, bonus.center.y - 7f, 14f, 14f), "icon_chest");
                float y = 79f;
                foreach (var row in rows)
                {
                    var slot = new Rect(pad, y, inner, ModSlotHeight(row, inner - 24f));
                    DrawModSlot(slot, row);
                    ModAtlas(slot, "attributes_stats_list_mask_border", EventBorder, true);
                    y = slot.yMax + 4f;
                }
            }
            finally { GUI.matrix = old; }
        }

    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
