using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private readonly List<DyeRules.Preset> dyePresets = new List<DyeRules.Preset>();
        private bool presetListOpen, presetAsking;
        private int presetSet = 1;
        private int presetChosen;

        private void OnDyePresets(DyeRules.Preset[] presets)
        {
            dyePresets.Clear();
            if (presets != null) dyePresets.AddRange(presets);
        }

        private DyeRules.Preset SavedSet(int index) { return dyePresets.FirstOrDefault(p => p.Index == index); }

        private void DrawDyePresets(WorldObject me, Rect p, Event e)
        {
            var field = new Rect(p.x + 16f, p.yMax - 85.3f, 121.6f, 32f);
            var save = new Rect(p.x + 143f, p.yMax - 85.3f - 1.3f, 64f, 34.68f);
            MenuUi.Sliced(field, "options_field_02");
            MenuUi.Text(new Rect(field.x + 10f, field.y, field.width - 34f, field.height), "Set " + presetSet, 20f, SavedSet(presetSet) != null ? Color.white : MenuUi.Grey);
            MenuUi.Image(new Rect(field.xMax - 21f - 3f, field.center.y - 5.25f, 6f, 10.5f), "options_arrow", null, false, false, presetListOpen ? 90f : -90f);
            if (MenuUi.Button(save, "Save\nPreset", "button_primary", 13f, dyesListed && !presetAsking)) { presetAsking = true; presetListOpen = false; }
            if (!presetAsking && !presetListOpen && MenuUi.Clicked(field)) { presetListOpen = true; return; }
            if (presetAsking) DrawSaveSetQuestion(me, e);
            else if (presetListOpen) DrawPresetList(field, e);
        }

        private void DrawPresetList(Rect field, Event e)
        {
            const float itemH = 54f, gap = 2f;
            float h = DyeRules.MaxPresets * (itemH + gap) + 6f;
            var list = new Rect(field.x, field.y - h, 182f + 8f, h);
            MenuUi.Sliced(list, "options_field_01");
            for (int i = 1; i <= DyeRules.MaxPresets; i++)
            {
                var it = new Rect(list.x + 4f, list.y + 3f + (i - 1) * (itemH + gap), 182f, itemH - 4f);
                bool over = MenuUi.Over(it);
                MenuUi.Sliced(it, "options_field_02", over ? new Color(0.96f, 0.96f, 0.96f) : new Color(0.8f, 0.8f, 0.8f));
                var set = SavedSet(i);
                MenuUi.Text(new Rect(it.x + 8f, it.y, 80f, it.height), "Set " + i, 22f, i == presetSet ? Color.white : new Color(0.85f, 0.85f, 0.85f));
                if (set == null) MenuUi.Text(new Rect(it.x + 80f, it.y, it.width - 88f, it.height), "empty", 15f, MenuUi.Grey, TextAnchor.MiddleRight);
                else DrawSetIcons(new Rect(it.xMax - 3f * 30f - 6f, it.center.y - 14f, 3f * 30f, 28f), set);
                if (over && e.type == EventType.MouseDown && e.button == 0) { PickPreset(i); presetListOpen = false; e.Use(); return; }
            }
            if (e.type == EventType.MouseDown) { presetListOpen = false; e.Use(); }
        }

        private void DrawSetIcons(Rect r, DyeRules.Preset set)
        {
            ObjectInfo o;
            for (int k = 0; k < 2; k++)
            {
                int type = k == 0 ? set.Cloth : set.Accessory;
                if (type > 0 && data.Objects.TryGetValue(type, out o))
                {
                    var pic = DyePicture(o);
                    if (pic != null) MenuUi.Picture(new Rect(r.x + k * 30f, r.y, 28f, 28f), pic);
                }
            }
            var st = set.Style > 0 ? data.ArcaneStyles.Find(set.Style) : null;
            if (st != null)
            {
                var col = WorldView.StyleColour(st.Pulse ?? st.InnerGlow ?? st.Holo);
                col.a = 1f;
                MenuUi.Fill(new Rect(r.x + 64f, r.y + 6f, 16f, 16f), col);
            }
        }

        private void PickPreset(int index)
        {
            presetSet = index;
            var set = SavedSet(index);
            if (set == null) return;
            dyeCloth = set.Cloth > 0 ? set.Cloth : DyeRules.Plain;
            dyeAccessory = set.Accessory > 0 ? set.Accessory : DyeRules.Plain;
            dyeStyle = set.Style > 0 ? set.Style : DyeRules.Plain;
            dyeClothFame = dyeAccessoryFame = false;
            presetChosen = index;
            dyeScrollToWorn = true;
        }

        private void DrawSaveSetQuestion(WorldObject me, Event e)
        {
            var box = new Rect(MenuUi.W / 2f - 160f, MenuUi.H / 2f - 70f, 320f, 140f);
            MenuUi.Fill(new Rect(0f, 0f, MenuUi.W, MenuUi.H), new Color(0f, 0f, 0f, 0.5f));
            MenuUi.Popup(box, "Save Set", false);
            MenuUi.Text(new Rect(box.x + 16f, box.y + 48f, box.width - 32f, 30f), "Save Selected Set", 18f, MenuUi.Light, TextAnchor.MiddleCenter);
            MenuUi.Text(new Rect(box.x + 16f, box.y + 72f, box.width - 32f, 20f), "Set " + presetSet + (SavedSet(presetSet) != null ? " is saved over" : ""), 14f, MenuUi.Grey, TextAnchor.MiddleCenter);
            bool enter = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
            if (MenuUi.Button(new Rect(box.center.x - 100f - 5f, box.yMax - 44f, 100f, 32f), "Save", "button_primary", 18f) || enter)
            {
                SendCustomize(new CustomizeRequestPacket
                {
                    Mode = DyeRules.SavePreset, PresetIndex = (byte)presetSet,
                    ClothType = PresetSlot(me, true), AccessoryType = PresetSlot(me, false), StyleType = ChosenStyle(me) > 0 ? ChosenStyle(me) : DyeRules.Plain
                });
                presetAsking = false;
                AudioManager.Play("button_click");
                if (enter) e.Use();
            }
            if (MenuUi.Button(new Rect(box.center.x + 5f, box.yMax - 44f, 100f, 32f), "Cancel", "button_secondary", 18f)) presetAsking = false;
        }

        private int PresetSlot(WorldObject me, bool cloth)
        {
            var o = ChosenDye(me, cloth);
            return o != null ? o.Type : DyeRules.Plain;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
