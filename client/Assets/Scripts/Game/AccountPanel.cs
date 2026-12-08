using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class AccountPanel
    {
        private readonly Action<Action> enqueue;
        private readonly Action back;
        private readonly Action<string> finished;
        public Action LeaveWorld;
        public bool InWorld;
        private AccountClient client;
        private bool signedIn, busy, verified, loaded, error;
        private int generation;
        private float retryAt;
        private Vector2 scroll;
        private string page = "overview", username = "", email = "", registeredEmail = "", pendingEmail = "";
        private string current = "", next = "", confirm = "", status = "";
        private const int RecoveryRetrySeconds = 600;
        private int RetrySeconds { get { return Mathf.Max(0, Mathf.CeilToInt(retryAt - Time.realtimeSinceStartup)); } }

        public AccountPanel(Action<Action> enqueue, Action back, Action<string> finished)
        {
            this.enqueue = enqueue; this.back = back; this.finished = finished;
        }

        public void Open(string host, int platformPort, string username, PlatformSession session)
        {
            generation++; ClearSecrets(); busy = false; status = ""; error = false; loaded = false;
            page = "overview"; retryAt = 0;
            this.username = username ?? ""; email = registeredEmail = pendingEmail = ""; verified = false;
            signedIn = session != null;
            client = null;
            if (signedIn) { client = new AccountClient(session); Refresh(); return; }
            busy = true; var ticket = generation;
            Offload.Run(() =>
            {
                AccountClient created = null;
                try { created = new AccountClient(host, platformPort); } catch { }
                enqueue(() =>
                {
                    if (ticket != generation) return;
                    busy = false; client = created;
                    if (created == null) Error("The account service address is unavailable. Return to sign in and check the server.");
                });
            });
        }

        private void ClearSecrets() { current = next = confirm = ""; }
        private void Error(string text) { status = text; error = true; }
        private void Navigate(string destination) { ClearSecrets(); status = ""; error = false; page = destination; GUI.FocusControl(null); }
        private void Back()
        {
            if (signedIn && page != "overview") { Navigate("overview"); Refresh(); return; }
            generation++; ClearSecrets(); back();
        }

        private void Work(Action<AccountClient> action, Action done, bool requiresSession = false)
        {
            if (busy) return;
            if (client == null) { Error("The account service is unavailable. Please return to sign in."); return; }
            busy = true; status = ""; error = false;
            var request = client; var ticket = generation;
            Offload.Run(() =>
            {
                string failure = null; bool expired = false;
                try { action(request); }
                catch (AuthenticationRequiredException) { failure = "The current password is incorrect."; expired = requiresSession; }
                catch (Exception ex) { failure = ex.Message; }
                enqueue(() =>
                {
                    if (ticket != generation) return;
                    busy = false;
                    if (expired) { ClearSecrets(); finished("Please sign in to continue. If you confirmed your email, your account is now updated."); }
                    else if (failure != null) Error(failure);
                    else done();
                });
            });
        }

        private void Apply(AccountProfile profile)
        {
            username = profile.Username; registeredEmail = profile.Email; verified = profile.EmailVerified;
            pendingEmail = profile.PendingEmail ?? "";
            retryAt = Time.realtimeSinceStartup + profile.VerificationRetryAfterSeconds;
            loaded = true;
            if (page == "sent" && pendingEmail.Length == 0) { page = "overview"; status = verified ? "Your email is verified." : "This request is no longer active. Please send a new link."; }
        }

        private void Refresh()
        {
            AccountProfile profile = null;
            Work(api => profile = api.Profile(), () => Apply(profile), true);
        }

        public void ReturnedToGame() { if (signedIn && !busy) Refresh(); }

        private void SendVerification()
        {
            if (RetrySeconds > 0) { Error("Please wait " + RetrySeconds + " seconds before sending another confirmation link."); return; }
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@")) { Error("Enter a valid email address."); return; }
            bool changing = !string.Equals(email, registeredEmail, StringComparison.OrdinalIgnoreCase);
            if (changing && current.Length == 0) { Error("Enter your current password to change your email."); return; }
            if (!changing && verified) { Error("This email is already verified. Enter a different address to change it."); return; }
            var address = email.Trim(); var password = current;
            AccountProfile profile = null;
            Work(api => { api.RequestVerification(address, password); profile = api.Profile(); }, () =>
            {
                ClearSecrets(); Apply(profile); email = pendingEmail; page = "sent";
            }, true);
        }

        private void SendRecovery()
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
            { Error("Enter your account name and verified email address."); return; }
            var name = username; var address = email.Trim();
            Work(api => api.RequestRecovery(name, address), () => { page = "sent"; retryAt = Time.realtimeSinceStartup + RecoveryRetrySeconds; });
        }

        private static readonly Color ErrorRed = new Color32(0xFF, 0x50, 0x50, 255);

        public Func<AccountInfo> Info;
        public Func<int, Texture> Icon;

        private bool Link(Rect r, string text, float size, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            bool hot = MenuUi.Over(r) && GUI.enabled;
            MenuUi.Text(r, text, size, hot ? new Color(0.96f, 0.96f, 0.96f) : Color.white, anchor);
            return MenuUi.Clicked(r);
        }

        private static bool EnterPressed()
        {
            var e = Event.current;
            return e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && GUI.GetNameOfFocusedControl().Length > 0;
        }

        private static string FieldAt(Rect r, float centreY, string title, string value, string control, int maximum, bool secret = false)
        {
            float cx = r.center.x;
            MenuUi.Text(new Rect(cx - 145f, r.y + centreY - 28f - 7f, 290f, 14f), title, 18f, Color.white);
            return MenuUi.Field(new Rect(cx - 145f, r.y + centreY - 20f, 290f, 40f), value, title, control, secret, maximum);
        }

        private void Status(Rect r, float y)
        {
            string text = busy ? "Please wait..." : status;
            if (!string.IsNullOrEmpty(text)) MenuUi.Text(new Rect(r.x + 20f, y, r.width - 40f, 36f), text, 15f, busy ? Color.white : error ? ErrorRed : MenuUi.Grey, TextAnchor.MiddleCenter, true);
        }

        public void Draw()
        {
            float W = MenuUi.W, H = MenuUi.H;
            bool enabled = GUI.enabled; GUI.enabled = enabled && !busy;
            var e = Event.current;
            bool escape = !busy && e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape;
            if (page == "sent") DrawSent(W, H);
            else if (!signedIn) DrawRecovery(W, H);
            else if (!loaded) DrawLoading(W, H);
            else if (page == "email") DrawEmail(W, H);
            else if (page == "password") DrawPassword(W, H);
            else DrawOverview(W, H);
            GUI.enabled = enabled;
            if (escape) { Back(); e.Use(); }
        }

        private static Rect Centred(float W, float H, float h) { return new Rect(W / 2f - 160f, H / 2f - h / 2f, 320f, h); }

        private void DrawLoading(float W, float H)
        {
            var r = Centred(W, H, 200f);
            MenuUi.Popup(r, "Current account");
            MenuUi.Loader(new Rect(r.center.x - 16f, r.y + 110f - 16f, 32f, 32f));
            if (!busy && !string.IsNullOrEmpty(status)) { Status(r, r.y + 130f); if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "Continue")) Back(); }
        }

        private void DrawOverview(float W, float H)
        {
            var r = Centred(W, H, 360f);
            MenuUi.Popup(r, "Current account");
            float left = r.x + 25f, right = r.xMax - 25f;
            var info = Info != null ? Info() : null;
            int alive = 0; if (info != null) foreach (var c in info.Characters) if (!c.Dead) alive++;
            MenuUi.Text(new Rect(left, r.y + 64f - 9f, 200f, 18f), "Email", 18f, MenuUi.Grey);
            MenuUi.Text(new Rect(left, r.y + 84f - 12f, 270f, 24f), registeredEmail, 24f, Color.white);
            if (pendingEmail.Length > 0) { if (Link(new Rect(left, r.y + 102f - 9f, 270f, 18f), "Confirmation pending. Click here to view it.", 14f, TextAnchor.MiddleLeft)) { email = pendingEmail; Navigate("sent"); } }
            else if (!verified) { if (Link(new Rect(left, r.y + 102f - 9f, 270f, 18f), "Email not verified.  Click here to resend email.", 14f, TextAnchor.MiddleLeft)) { email = registeredEmail; SendVerification(); } }
            MenuUi.Text(new Rect(left, r.y + 120f - 9f, 135f, 18f), "Characters", 18f, MenuUi.Grey);
            MenuUi.Text(new Rect(left, r.y + 140f - 12f, 135f, 24f), alive.ToString(), 24f, Color.white);
            MenuUi.Text(new Rect(right - 135f, r.y + 120f - 9f, 135f, 18f), "Fame", 18f, MenuUi.Grey, TextAnchor.MiddleRight);
            MenuUi.Text(new Rect(right - 135f - 28f, r.y + 140f - 12f, 135f, 24f), info != null ? info.Fame.ToString() : "0", 24f, Color.white, TextAnchor.MiddleRight);
            MenuUi.Text(new Rect(right - 135f, r.y + 160f - 9f, 135f, 18f), "Gold", 18f, MenuUi.Grey, TextAnchor.MiddleRight);
            MenuUi.Text(new Rect(right - 135f - 28f, r.y + 180f - 12f, 135f, 24f), info != null ? info.Credits.ToString() : "0", 24f, Color.white, TextAnchor.MiddleRight);
            var fame = Icon != null ? Icon(0xE0) : null; var gold = Icon != null ? Icon(0xE1) : null;
            if (fame != null) MenuUi.Picture(new Rect(right - 24f, r.y + 140f - 12f, 24f, 24f), fame);
            if (gold != null) MenuUi.Picture(new Rect(right - 24f, r.y + 180f - 12f, 24f, 24f), gold);
            Status(r, r.y + 198f);
            if (Link(new Rect(r.center.x - 135f, r.y + 238f - 12f, 270f, 24f), "Click here to change password", 18f)) Navigate("password");
            if (Link(new Rect(r.center.x - 135f, r.y + 262f - 12f, 270f, 24f), "Click here to change email", 18f)) { email = ""; Navigate("email"); }
            if (!InWorld && Link(new Rect(r.center.x - 135f, r.y + 286f - 13.5f, 270f, 27f), "Not you?  Click here", 18f)) { generation++; ClearSecrets(); finished(""); }
            if (InWorld && Link(new Rect(r.center.x - 135f, r.y + 286f - 13.5f, 270f, 27f), "Leave the world for character selection", 18f)) { generation++; ClearSecrets(); LeaveWorld?.Invoke(); }
            if (MenuUi.Button(new Rect(r.center.x - 90f, r.yMax - 35f - 16f, 180f, 32f), "Continue")) Back();
        }

        private void DrawRecovery(float W, float H)
        {
            var r = Centred(W, H, 300f);
            MenuUi.Popup(r, "Forgot Password?");
            username = FieldAt(r, 95.1f, "Account name", username, "acc-name", 21);
            email = FieldAt(r, 95.1f + 60f, "Email Address", email, "acc-email", 128);
            Status(r, r.y + 95.1f + 60f + 26f);
            DrawButtons(r, "Submit", SendRecovery);
        }

        private void DrawButtons(Rect r, string submit, Action action)
        {
            float by = r.yMax - 40f - 16f, cx = r.center.x;
            if (MenuUi.Button(new Rect(cx - 80f - 45f, by, 90f, 32f), "Cancel", "button_secondary")) Back();
            if (MenuUi.Button(new Rect(cx + 54f - 80f, by, 160f, 32f), submit) || EnterPressed()) { if (Event.current.type == EventType.KeyDown) Event.current.Use(); action(); }
        }

        private void DrawEmail(float W, float H)
        {
            var r = Centred(W, H, 340f);
            MenuUi.Popup(r, "Change email");
            email = FieldAt(r, 95.1f, "New email address", email, "acc-new-email", 128);
            current = FieldAt(r, 95.1f + 60f, "Current password", current, "acc-current", 256, true);
            MenuUi.Text(new Rect(r.x + 20f, r.y + 95.1f + 60f + 26f, r.width - 40f, 36f), "Your current email stays active until you confirm the link sent to the new address.", 14f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            Status(r, r.y + 95.1f + 60f + 66f);
            DrawButtons(r, "Send link", SendVerification);
        }

        private void DrawPassword(float W, float H)
        {
            var r = Centred(W, H, 400f);
            MenuUi.Popup(r, "Change password");
            current = FieldAt(r, 95.1f, "Current password", current, "acc-current", 256, true);
            next = FieldAt(r, 95.1f + 60f, "New password", next, "acc-next", 128, true);
            confirm = FieldAt(r, 95.1f + 120f, "Retype Password", confirm, "acc-confirm", 128, true);
            Status(r, r.y + 95.1f + 120f + 26f);
            DrawButtons(r, "Submit", ChangePassword);
        }

        private void ChangePassword()
        {
            if (current.Length == 0) { Error("Enter your current password."); return; }
            if (next.Length < 8 || next.Length > 128) { Error("Use a new password with 8 to 128 characters."); return; }
            if (next != confirm) { Error("Password does not match"); return; }
            var name = username; var old = current; var password = next;
            Work(api => api.ChangePassword(name, old, password), () => { ClearSecrets(); finished("Password changed. Sign in with your new password."); });
        }

        private void DrawSent(float W, float H)
        {
            string line = signedIn ? pendingEmail : "If these details match an account with a verified email, you will receive a reset link.";
            string more = signedIn ? "Open the confirmation link, then return to sign in. Your current email stays active until confirmed." : "Open the link to choose a new password. No mail? Check your spam folder; you can ask again in 10 minutes.";
            var r = Centred(W, H, 300f);
            MenuUi.Popup(r, "Check your email");
            MenuUi.Text(new Rect(r.x + 30f, r.y + 60f, r.width - 60f, 60f), line, 18f, Color.white, TextAnchor.UpperCenter, true);
            MenuUi.Text(new Rect(r.x + 30f, r.y + 125f, r.width - 60f, 70f), more, 16f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            Status(r, r.y + 198f);
            int seconds = RetrySeconds;
            float by = r.yMax - 40f - 16f, cx = r.center.x;
            bool enabled = GUI.enabled;
            if (MenuUi.Button(new Rect(cx - 80f - 45f, by, 90f, 32f), signedIn ? "Back" : "Edit", "button_secondary")) { if (signedIn) Back(); else Navigate("overview"); }
            GUI.enabled = enabled && seconds == 0;
            string wait = seconds >= 60 ? (seconds + 59) / 60 + " min" : seconds + "s";
            if (MenuUi.Button(new Rect(cx + 54f - 80f, by, 160f, 32f), seconds > 0 ? "Resend in " + wait : "Resend link"))
            {
                if (!signedIn) SendRecovery();
                else if (!string.Equals(pendingEmail, registeredEmail, StringComparison.OrdinalIgnoreCase)) { email = pendingEmail; Navigate("email"); status = "Confirm your current password to resend to this address."; }
                else { email = pendingEmail; SendVerification(); }
            }
            GUI.enabled = enabled;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
