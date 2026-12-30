using System;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static string WithCaret(string value) { return value + ((int)(Time.time * 2f) % 2 == 0 ? "|" : ""); }

        private string inputTitle, inputText = "", inputError = "";
        private int inputMax;
        private Func<char, bool> inputAllow;
        private Action<string> inputDone;
        private Action inputCancelled;
        private string confirmText, confirmYes, confirmTitle;
        private Action confirmDo;

        private bool ModalOpen { get { return inputDone != null || confirmDo != null || membersOpen || dialogs.Count > 0 || giveOpen || FriendPopupOpen; } }

        public bool WantsKeyboard { get { return ModalOpen || (partyOpen && partyField != 0) || (socialOpen && (friendFilterFocus || noteFor != null)) || (vaultSearching && VaultOpen) || (matSearching && ForgeChestOpen) || GiftSearching || MarketTyping || dyesOpen || EnchantSearching || ShopTyping; } }

        private static void ExaltPopup(Rect p, string title, float size)
        {
            HudArt.Sliced(new Rect(p.x + 2f, p.y + 2f, p.width - 4f, 42f), "popup_back_top");
            HudArt.Sliced(new Rect(p.x, p.y + 43f, p.width, p.height - 43f), "popup_back_bottom");
            HudArt.Text(new Rect(p.x + 10f, p.y + 6f, p.width - 20f, 34f), title, size, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 16f);
        }

        private static void ExaltSliced(Rect r, string sprite, Color tint)
        {
            if (HudArt.Texture(sprite) != null) { HudArt.Sliced(r, sprite, tint); return; }
            var m = GUI.matrix;
            var p = m.MultiplyPoint3x4(new Vector3(r.x, r.y, 0f));
            float k = m.m00, u = 1f / MenuUi.K;
            GUI.matrix = Matrix4x4.identity;
            MenuUi.Sliced(new Rect(p.x * u, p.y * u, r.width * k * u, r.height * k * u), sprite, tint);
            GUI.matrix = m;
        }

        private static void ExaltImage(Rect r, string sprite, Color tint, bool flipX)
        {
            var tex = HudArt.Texture(sprite);
            if (tex == null) return;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(r, tex, flipX ? new Rect(1f, 0f, -1f, 1f) : new Rect(0f, 0f, 1f, 1f));
            GUI.color = old;
        }

        private static bool ExaltButton(Rect r, string label, string sprite, Vector2 mouse, Event e, string coin = null, float size = 18f)
        {
            bool over = r.Contains(mouse);
            ExaltSliced(r, sprite, over ? new Color(0.85f, 0.85f, 0.85f) : Color.white);
            if (coin == null) HudArt.Text(new Rect(r.x, r.y - 1f, r.width, r.height), label, size, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f);
            else
            {
                float tw = HudArt.Width(label, size), x = r.center.x - (tw + 26f) / 2f;
                HudArt.Text(new Rect(x, r.y - 1f, tw + 2f, r.height), label, size, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                HudArt.Draw(new Rect(x + tw + 4f, r.center.y - 11f, 22f, 22f), coin);
            }
            if (TakePanelKey()) { AudioManager.Play("button_click"); return true; }
            if (over && e.type == EventType.MouseDown && e.button == 0) { AudioManager.Play("button_click"); e.Use(); return true; }
            return false;
        }

        private void AskText(string title, int max, Func<char, bool> allow, Action<string> done)
        {
            inputTitle = title; inputMax = max; inputAllow = allow; inputDone = done; inputCancelled = null; inputText = ""; inputError = "";
        }

        private void Confirm(string question, string yes, Action act, string title = "Confirm")
        {
            confirmText = question; confirmYes = yes; confirmDo = act; confirmTitle = title;
        }

        private static float GameCentreX { get { return -(UnityEngine.Screen.width - PixelWidth) / Scale / 2f; } }

        private static Rect Centred(float w, float h) { return new Rect(GameCentreX - w / 2f, 300f - h / 2f, w, h); }

        private void DrawModal(WorldObject me, GUIStyle text, Vector2 mouse, Event e)
        {
            if (e.type == EventType.Repaint) Fill(new Rect(-3000, 0, 3000 + Width, Height), new Color(0f, 0f, 0f, 0.39f));
            bool onTop = inputDone != null || confirmDo != null || dialogs.Count > 0 || FriendPopupOpen;
            if (membersOpen) DrawMembers(me, text, onTop ? new Vector2(-9999f, -9999f) : mouse, onTop ? IdleEvent : e);
            if (giveOpen) DrawGive(text, onTop ? new Vector2(-9999f, -9999f) : mouse, onTop ? IdleEvent : e);
            if (inputDone != null) DrawInput(text, mouse, e);
            else if (confirmDo != null) DrawConfirm(text, mouse, e);
            else if (dialogs.Count > 0) DrawDialog(text, mouse, e);
            else if (FriendPopupOpen) DrawFriendPopup(mouse, e);
        }

        private void DrawInput(GUIStyle text, Vector2 mouse, Event e)
        {
            bool cancel, submit;
            InputPopupBox(inputTitle, inputText, inputError, mouse, e, out cancel, out submit);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { cancel = true; e.Use(); }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { submit = true; e.Use(); }
            else TypeInto(e, ref inputText, inputMax, inputAllow, false);
            if (cancel) { inputDone = null; if (inputCancelled != null) inputCancelled(); inputCancelled = null; }
            else if (submit && inputText.Trim().Length > 0) { inputError = ""; inputDone(inputText.Trim()); }
        }

        private void DrawConfirm(GUIStyle text, Vector2 mouse, Event e)
        {
            bool no, yes;
            ConfirmPopupBox(confirmTitle ?? "Confirm", confirmText, confirmYes, mouse, e, out no, out yes);
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { no = true; e.Use(); }
            if (no) confirmDo = null;
            else if (yes) { var act = confirmDo; confirmDo = null; act(); }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
