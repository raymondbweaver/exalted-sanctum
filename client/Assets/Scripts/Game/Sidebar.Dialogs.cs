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
            if (lower.Contains("guild fame")) ShowDialog("Not Enough Guild Fame", "Your guild earns Fame when its members die after having accomplished great things.");
            else if (lower.Contains("fame")) ShowDialog("Not Enough Fame", FameText);
            else if (lower.Contains("gold")) ShowDialog("Not enough Gold", GoldText);
            else if (lower.Contains("key")) ShowDialog("Not Enough Keys", "You gain Keys when you kill Bosses in Dungeons!");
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

        public void OnTextBox(TextBoxPacket p)
        {
            string type = p.Type ?? "";
            ShowDialog(p.Title, p.Message, string.IsNullOrEmpty(p.Button1) ? "OK" : p.Button1, string.IsNullOrEmpty(p.Button2) ? null : p.Button2,
                button => host.Send(new TextBoxButtonPacket { Button = button, Type = type }));
        }

        private void DrawDialog(GUIStyle text, Vector2 mouse, Event e)
        {
            var d = dialogs.Peek();
            float size = d.Item > 0 ? 20f : 16f;
            float bodyH = HudArt.Height(d.Body, size, 280f);
            float iconH = d.Item > 0 ? 76f : 0f;
            var w = Centred(320f, 54f + iconH + bodyH + 66f);
            ExaltPopup(w, d.Title, 26f);
            float y = w.y + 54f;
            if (d.Item > 0) { IconPlain(new Rect(w.center.x - 36f, y, 72f, 72f), d.Item); y += iconH; }
            HudArt.Text(new Rect(w.x + 20, y, 280, bodyH), d.Body, size, d.BodyColor, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);

            int pressed = 0;
            float by = w.yMax - 46f;
            if (d.Button2 == null) { if (ExaltButton(new Rect(w.center.x - 60f, by, 120, 34), d.Button1, "button_primary", mouse, e)) pressed = 1; }
            else
            {
                if (ExaltButton(new Rect(w.x + 15, by, 135, 34), d.Button1, "button_primary", mouse, e)) pressed = 1;
                if (ExaltButton(new Rect(w.xMax - 150, by, 135, 34), d.Button2, "button_secondary", mouse, e)) pressed = 2;
            }
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { pressed = 1; e.Use(); }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { pressed = d.Button2 == null ? 1 : 2; e.Use(); }
            if (pressed == 0) return;
            dialogs.Dequeue();
            if (d.Done != null) d.Done(pressed);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
