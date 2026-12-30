using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private ActivateInfo infoPopup;
        private float infoScroll;

        private bool OpensInfoPopup(int slot)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(ItemAt(slot), out info)) return false;
            var act = info.Activates.FirstOrDefault(a => a.Kind == "ShowInfoPopup");
            if (act == null) return false;
            infoPopup = act;
            infoOpenedFor = null;
            infoScroll = 0f;
            AudioManager.Play("button_click");
            return true;
        }

        private static readonly Dictionary<string, Texture2D> infoImages = new Dictionary<string, Texture2D>(StringComparer.Ordinal);

        private static Texture2D InfoPopupImage(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Texture2D t;
            if (infoImages.TryGetValue(name, out t)) return t;
            string path = "UI/InfoPopupImages/" + name + ".png";
            if (AssetFiles.Exists(path))
            {
                t = new Texture2D(2, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = name };
                t.LoadImage(AssetFiles.ReadBytes(path));
            }
            else Debug.LogWarning("InfoPopup: no picture " + path);
            infoImages[name] = t;
            return t;
        }

        private static string InfoMarkup(string s)
        {
            return s.Replace("\\n", "\n").Replace("{/color}", "</color>").Replace("{color=", "<color=").Replace("}", ">");
        }

        public void DrawInfoPopup()
        {
            if (infoPopup == null) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || e.keyCode == KeyCode.Return)) { infoPopup = null; e.Use(); return; }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            float W = MenuUi.W, H = MenuUi.H;
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 100f / 255f));
            var r = new Rect(W / 2f - 340f, H / 2f - 240f, 680f, 480f);
            var ink = new Color32(0x65, 0x59, 0x51, 255);
            MenuUi.Sliced(new Rect(r.x, r.y + 4f, r.width, r.height), "popup_mask", new Color32(0x46, 0x38, 0x35, 255));
            MenuUi.Sliced(r, "popup_mask", new Color32(0xCC, 0xB9, 0x9B, 255));
            MenuUi.Sliced(r, "popup frame_mask", new Color32(0x6B, 0x56, 0x51, 255));
            float y = r.y + 52f;
            var image = PluginNoteOpen ? notePicture : InfoPopupImage(infoPopup.Text("image"));
            if (image != null)
            {
                var box = MenuUi.Px(new Rect(r.center.x - 300f, y, 600f, 125f));
                float a = image.width / (float)image.height;
                if (box.width / box.height > a) { float w = box.height * a; box = new Rect(box.center.x - w / 2f, box.y, w, box.height); }
                else { float h = box.width / a; box = new Rect(box.x, box.center.y - h / 2f, box.width, h); }
                GuiBatch.DrawTexture(box, image, ScaleMode.StretchToFill);
                y += 125f + 20f;
            }
            MenuUi.Text(new Rect(r.x, y, r.width, 34f), PluginNoteOpen ? infoPopup.Text("title") : InfoMarkup(infoPopup.Text("title")), 32f, ink, TextAnchor.MiddleCenter, false, true);
            y += 42f;
            var area = new Rect(r.x + 44f, y, r.width - 88f, r.yMax - 28f - 32f - 16f - y);
            string text = PluginNoteOpen ? infoPopup.Text("text") : InfoMarkup(infoPopup.Text("text"));
            float tall = MenuUi.TextHeight(text, 20f, area.width, true);
            if (e.type == EventType.ScrollWheel && area.Contains(MenuUi.Mouse)) { infoScroll += e.delta.y * 20f; e.Use(); }
            infoScroll = Mathf.Clamp(infoScroll, 0f, Mathf.Max(0f, tall - area.height));
            float infoMax = Mathf.Max(0f, tall - area.height);
            if (infoMax > 0f)
            {
                var track = new Rect(r.xMax - 27f, area.y + 5f, 5f, area.height - 10f);
                float hl = Mathf.Max(10f, track.height * area.height / tall);
                infoScroll = ScrollDrag.Update("infopopup", track, ScrollDrag.Handle(track, hl, infoScroll, infoMax, true), infoScroll, infoMax, area.height, true, MenuUi.Mouse);
                var grip = ScrollDrag.Handle(track, hl, infoScroll, infoMax, true);
                MenuUi.Fill(grip, ScrollDrag.Tint("infopopup", grip, true, MenuUi.Mouse));
            }
            GUI.BeginGroup(MenuUi.Px(area));
            MenuUi.Text(new Rect(0f, -infoScroll, area.width, tall + 4f), text, 20f, ink, TextAnchor.UpperLeft, true, true);
            GUI.EndGroup();
            if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 28f - 32f, 180f, 32f), "OK", "button_secondary")) infoPopup = null;
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && new Rect(0, 0, W, H).Contains(MenuUi.Mouse)) e.Use();
            GUI.matrix = saved;
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
