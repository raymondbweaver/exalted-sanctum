using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private static void DrawConnecting(string message)
        {
            float W = MenuUi.W, H = MenuUi.H;
            MenuUi.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 32f / 255f));
            MenuUi.Loader(new Rect(W / 2f - 16f, H / 2f + 84f - 16f, 32f, 32f));
            MenuUi.Text(new Rect(W / 2f - 200f, H / 2f + 110f - 8f, 400f, 16f), message, 18f, Color.white, TextAnchor.MiddleCenter);
        }

        private bool DrawStatusPopup()
        {
            if (busy || string.IsNullOrEmpty(status)) return false;
            GUI.enabled = true;
            float w = 400f, text = MenuUi.TextHeight(status, 18f, 360f), h = Mathf.Max(200f, 41f + 30f + text + 70f);
            var r = new Rect(MenuUi.W / 2f - w / 2f, MenuUi.H / 2f - h / 2f, w, h);
            var body = MenuUi.Popup(r, statusTitle);
            MenuUi.Text(new Rect(r.x + 20f, body.y + 15f, w - 40f, body.height - 70f), status, 18f, Color.white, TextAnchor.MiddleCenter, true);
            var ok = new Rect(r.center.x - 60f, r.yMax - 35f - 16f, 120f, 32f);
            if (statusLink != null)
            {
                var site = new Rect(r.center.x - 130f, ok.y, 120f, 32f);
                ok.x = r.center.x + 10f;
                if (MenuUi.Button(site, "Website", "button_primary")) Application.OpenURL(statusLink);
            }
            var e = Event.current;
            if (MenuUi.Button(ok, "OK") || (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter || e.keyCode == KeyCode.Escape)))
            {
                status = ""; statusLink = null; if (e.type == EventType.KeyDown) e.Use();
            }
            return true;
        }

        private static int FieldKey(Event e)
        {
            if (e.type != EventType.KeyDown) return 0;
            if (e.keyCode == KeyCode.Tab) { e.Use(); return 1; }
            if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { e.Use(); return 2; }
            if (e.keyCode == KeyCode.Escape) { e.Use(); return 3; }
            if (e.character == '\t' || e.character == '\n' || e.character == '\r') e.Use();
            return 0;
        }

        private void DrawLogin()
        {
            float W = MenuUi.W, H = MenuUi.H;
            DrawLandingBackground();
            MenuUi.Image(new Rect(W / 2f - 200f, H / 2f - 120f - 154f, 400f, 308f), "Logo", null, true);
            bool popup = registerOpen || (!busy && !string.IsNullOrEmpty(status));
            if (busy) { DrawConnecting("Connecting"); return; }
            GUI.enabled = !popup;
            if (MenuUi.Button(new Rect(20f, 20f, 180f, 32f), "Register", "button_secondary")) OpenRegister();
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (MenuUi.Button(new Rect(W - 20f - 180f, H - 20f - 32f, 180f, 32f), "Quit", "button_secondary")) Application.Quit();
#endif
            MenuUi.Text(new Rect(20f, H - 20f - 32f, 180f, 32f), "v" + Application.version, 14f, Color.white, TextAnchor.MiddleLeft);

            float cx = W / 2f, bottom = H / 2f + 150f + 75f;
            bool ready = !string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass);
            if (!popup)
            {
                int key = FieldKey(Event.current);
                if (key == 1) GUI.FocusControl(GUI.GetNameOfFocusedControl() == "login-user" ? "login-pass" : "login-user");
                else if (key == 2 && ready) { statusTitle = "Sign in"; Login(); }
            }
            user = MenuUi.Field(new Rect(cx - 120f, bottom - 140f - 18f, 240f, 36f), user, "Email or account name", "login-user", false, 100);
            pass = MenuUi.Field(new Rect(cx - 120f, bottom - 100f - 18f, 240f, 36f), pass, "Password", "login-pass", true, 128);
            remember = MenuUi.Toggle(new Rect(cx - 20.85f - 100f, bottom - 75f + 7.65f - 10.65f, 200f, 21.3f), remember, "Remember me");
            ready = !string.IsNullOrEmpty(user) && !string.IsNullOrEmpty(pass);
            if (MenuUi.Button(new Rect(cx - 120f, bottom - 20f - 32f, 240f, 32f), "Sign in", "button_primary", 18f, ready)) { statusTitle = "Sign in"; Login(); }
            var forgot = new Rect(cx - 89f, bottom - 7f - 7f, 178f, 14f);
            MenuUi.Text(forgot, "Forgot your password? Click here!", 14f, MenuUi.Over(forgot) && GUI.enabled ? new Color(0.96f, 0.96f, 0.96f) : Color.white, TextAnchor.MiddleCenter);
            if (MenuUi.Clicked(forgot)) OpenAccount();
            GUI.enabled = true;
            if (registerOpen) DrawRegister();
            else DrawStatusPopup();
        }

        private void OpenRegister()
        {
            registerOpen = true; regName = user; regEmail = email; regPass = ""; regPass2 = ""; regError = "";
            GUI.FocusControl(null);
        }

        private void DrawRegister()
        {
            float w = 320f, h = 380f;
            var r = new Rect(MenuUi.W / 2f - w / 2f, MenuUi.H / 2f - h / 2f, w, h);
            MenuUi.Popup(r, "Create new Account");
            float cx = r.center.x;
            string[] titles = { "Account name", "Email", "Password", "Retype Password" };
            string[] names = { "reg-name", "reg-email", "reg-pass", "reg-pass2" };
            bool shift = Event.current.shift;
            int key = FieldKey(Event.current), submit = 0;
            if (key == 1)
            {
                int at = System.Array.IndexOf(names, GUI.GetNameOfFocusedControl());
                GUI.FocusControl(names[at < 0 ? 0 : (at + (shift ? 3 : 1)) % 4]);
            }
            else if (key == 2) submit = 1;
            else if (key == 3) { registerOpen = false; return; }
            for (int i = 0; i < 4; i++)
            {
                float y = r.y + 94.7f + i * 60f;
                MenuUi.Text(new Rect(cx - 145f, y - 28f - 7f, 290f, 14f), titles[i], 18f, Color.white);
                var field = new Rect(cx - 145f, y - 20f, 290f, 40f);
                if (i == 0) regName = MenuUi.Field(field, regName, "Account name", "reg-name", false, 21);
                else if (i == 1) regEmail = MenuUi.Field(field, regEmail, "Email", "reg-email", false, 128);
                else if (i == 2) regPass = MenuUi.Field(field, regPass, "Password", "reg-pass", true, 128);
                else regPass2 = MenuUi.Field(field, regPass2, "Retype Password", "reg-pass2", true, 128);
            }
            if (!string.IsNullOrEmpty(regError))
                MenuUi.Text(new Rect(r.x + 20f, r.y + 94.7f + 3 * 60f + 26f, w - 40f, 36f), regError, 15f, new Color32(0xFF, 0x50, 0x50, 255), TextAnchor.MiddleCenter, true);
            float by = r.yMax - 35f - 16f;
            if (MenuUi.Button(new Rect(cx - 90f - 45f, by, 90f, 32f), "Cancel", "button_secondary")) { registerOpen = false; return; }
            if (MenuUi.Button(new Rect(cx + 50f - 85f, by, 170f, 32f), "Register") || submit == 1)
            {
                if (regPass != regPass2) regError = "Password does not match";
                else if (regEmail.IndexOf('@') < 1) regError = "Not a valid email address";
                else
                {
                    regError = ""; user = regName; pass = regPass; email = regEmail; registerOpen = false; statusTitle = "Create new Account";
                    Register();
                }
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
