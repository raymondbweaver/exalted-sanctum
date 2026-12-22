using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private sealed class DialogBox
        {
            public string Title, Body, Button1, Button2;
            public int Item;
            public Color BodyColor = Grey;
            public Action<int> Done;
            public bool Resources;
        }

        private void ShowResourcesDialog(string title, string body)
        {
            dialogs.Enqueue(new DialogBox { Title = title, Body = body, Button1 = "OK", Resources = true });
        }

        private readonly Queue<DialogBox> dialogs = new Queue<DialogBox>();

        private static readonly Event IdleEvent = new Event { type = EventType.Layout };

        public void ShowDialog(string title, string body, string button1 = "OK", string button2 = null, Action<int> done = null)
        {
            dialogs.Enqueue(new DialogBox { Title = title, Body = body, Button1 = button1, Button2 = button2, Done = done });
        }

        internal const string FameText = "You do not have enough Fame for this item. You gain Fame when your character dies after having accomplished great things.";
        internal const string GoldText = "You do not have enough Gold for this item. Would you like to buy Gold?";

        public void OnBuyRefused(BuyResultPacket p)
        {
            string message = p.Message ?? "";
            string lower = message.ToLowerInvariant();
            if (lower.Contains("guild fame")) ShowResourcesDialog("Not Enough Guild Fame", "Your guild earns Fame when its members die after having accomplished great things.");
            else if (lower.Contains("fame")) ShowResourcesDialog("Not Enough Fame", FameText);
            else if (lower.Contains("gold")) ShowResourcesDialog("Not enough Gold", GoldText);
            else if (lower.Contains("key")) ShowResourcesDialog("Not Enough Keys", "You gain Keys when you kill Bosses in Dungeons!");
            else ShowDialog("Could Not Buy", message.Length > 0 ? message : "The shop refused the sale.");
        }

        public void OnItemResult(ItemResultPacket p)
        {
            ObjectInfo info;
            data.Objects.TryGetValue(p.ItemId, out info);
            var custom = ItemDataInfo.Parse(p.Data);
            string name = info == null ? "An item" : !string.IsNullOrEmpty(info.DisplayId) ? info.DisplayId : info.Id;
            if (custom != null && !string.IsNullOrEmpty(custom.Name)) name = custom.Name;
            var box = new DialogBox { Title = "You acquired", Body = name, Button1 = "OK", Item = p.ItemId, BodyColor = Color.white };
            dialogs.Enqueue(box);
        }

        public void OnGetTextInput(GetTextInputPacket p)
        {
            string action = p.Action;
            AskText(p.Name, 128, null, text => { inputDone = null; host.Send(new TextInputResultPacket { Success = true, Action = action, Input = text }); });
            inputCancelled = () => host.Send(new TextInputResultPacket { Success = false, Action = action, Input = "" });
        }

        private const float InfoPopupW = 400f, InfoPopupH = 220f, PopupHeaderH = 43f, InfoDescH = 125f;

        private static void PopupBase(Rect r, string title)
        {
            var m = GUI.matrix;
            var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0f));
            float k = m.m00, u = 1f / MenuUi.K;
            GUI.matrix = Matrix4x4.identity;
            MenuUi.Popup(new Rect(p.x * u, p.y * u, r.width * k * u, r.height * k * u), title ?? "", false);
            GUI.matrix = m;
        }

        private static void ConfirmPopupBox(string title, string question, string proceed, Vector2 mouse, Event e, out bool cancel, out bool ok)
        {
            float size = 23f;
            while (size > 19f && HudArt.Height(question, size, 364f) > 106.42f) size -= 1f;
            float bodyH = HudArt.Height(question, size, 364f);
            var w = Centred(InfoPopupW, Mathf.Max(InfoPopupH, InfoPopupH + bodyH - 106.42f));
            PopupBase(w, title);
            HudArt.Text(new Rect(w.x + 18f, w.y + 51.79f, 364f, Mathf.Max(106.42f, bodyH)), question, size, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            float by = w.yMax - 35f - 16f;
            cancel = ExaltButton(new Rect(w.center.x - 100f - 45f, by, 90f, 32f), "Cancel", "button_secondary", mouse, e);
            ok = ExaltButton(new Rect(w.center.x + 50f - 95f, by, 190f, 32f), proceed, "button_primary", mouse, e);
        }

        private const string NamePromptTitle = "Choose your name";

        private static void InputPopupBox(string title, string typed, string error, Vector2 mouse, Event e, out bool cancel, out bool ok)
        {
            bool name = title == NamePromptTitle;
            var w = Centred(InfoPopupW, InfoPopupH);
            PopupBase(w, title);
            var field = new Rect(w.x + 20f, w.y + 72f - 20f, 360f, 40f);
            HudArt.Sliced(field, "attributes_stats_list");
            var area = new Rect(field.x + 10f, field.y + 6f, field.width - 20f, field.height - 13f);
            if (name && string.IsNullOrEmpty(typed)) HudArt.Text(area, "Name", 18f, new Color(1f, 1f, 1f, 0.5f), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(area, WithCaret(typed), 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            float ly = w.center.y + 16f - 26.5f;
            HudArt.Text(new Rect(w.center.x - 145f, ly, 290f, 16f), error, 16f, new Color32(0xFC, 0x86, 0x42, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            if (name)
            {
                HudArt.Text(new Rect(w.center.x - 130f, ly + 18f, 260f, 16f), "No numbers, spaces or punctuation", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(w.center.x - 130f, ly + 36f, 260f, 16f), "Racism or profanity gets you banned", 16f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            }
            float by = w.yMax - 35f - 16f;
            cancel = ExaltButton(new Rect(w.center.x - 100f - 45f, by, 90f, 32f), "Cancel", "button_secondary", mouse, e);
            ok = ExaltButton(new Rect(w.center.x + 50f - 95f, by, 190f, 32f), name ? "Choose" : "OK", "button_primary", mouse, e);
        }

        private void DrawDialog(GUIStyle text, Vector2 mouse, Event e)
        {
            var d = dialogs.Peek();
            float popupW = d.Resources ? 320f : InfoPopupW, popupH = d.Resources ? 200f : InfoPopupH, textW = popupW - 40f;
            float boxH = d.Resources ? 105f : InfoDescH, okW = d.Resources ? 120f : 180f;
            float size = d.Item > 0 ? 20f : 18f;
            float bodyH = HudArt.Height(d.Body, size, textW);
            float iconH = d.Item > 0 ? 76f : 0f;
            float descH = Mathf.Max(boxH, iconH + bodyH + 8f);
            var w = Centred(popupW, popupH - boxH + descH);
            PopupBase(w, d.Title);
            float y = w.y + PopupHeaderH + (descH - iconH - bodyH) / 2f;
            if (d.Item > 0) { IconPlain(new Rect(w.center.x - 36f, y, 72f, 72f), d.Item); y += iconH; }
            var bodyColor = d.BodyColor == Grey ? (Color)new Color32(0xCC, 0xCC, 0xCC, 255) : d.BodyColor;
            HudArt.Text(new Rect(w.x + 20, y, textW, bodyH), d.Body, size, bodyColor, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);

            int pressed = 0;
            float by = w.yMax - 35f - 16f;
            if (d.Button2 == null) { if (ExaltButton(new Rect(w.center.x - okW / 2f, by, okW, 32), d.Button1, "button_secondary", mouse, e)) pressed = 1; }
            else
            {
                if (ExaltButton(new Rect(w.center.x + 50f - 95f, by, 190, 32), d.Button1, "button_primary", mouse, e)) pressed = 1;
                if (ExaltButton(new Rect(w.center.x - 100f - 45f, by, 90, 32), d.Button2, "button_secondary", mouse, e)) pressed = 2;
            }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { pressed = 1; e.Use(); }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { pressed = d.Button2 == null ? 1 : 2; e.Use(); }
            if (pressed == 0) return;
            dialogs.Dequeue();
            if (d.Done != null) d.Done(pressed);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
