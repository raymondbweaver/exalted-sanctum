using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color CalendarBox = new Color32(0x21, 0x1F, 0x20, 255), CalendarEndRed = new Color32(0xDB, 0x27, 0x00, 255);

        private bool calendarOpen;
        private LoginCalendarPacket calendar;
        private float calendarAt = -100f, calendarScroll;
        private string calendarMessage = "";
        private float calendarMessageAt = -100f;

        private static bool IsLoginSeer(WorldObject o) { return o != null && o.Info != null && o.Info.Class == "DailyLoginRewards"; }

        public void OnLoginCalendar(LoginCalendarPacket p)
        {
            calendar = p;
            calendarAt = Time.unscaledTime;
            if (p.Message != "") { calendarMessage = p.Message; calendarMessageAt = Time.unscaledTime; AudioManager.Play("error"); }
            else if (p.ClaimedNow > 0) AudioManager.Play("button_click");
        }

        private void DrawLoginSeerPanel(float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            if (InteractionPanel("The Login Seer", "Login Calendar", Grey, mouse, e, "Open") == 0) OpenLoginCalendar();
        }

        private void OpenLoginCalendar()
        {
            calendarOpen = true; calendarScroll = 0f; calendarMessage = "";
            host.Send(new LoginCalendarRequestPacket { Action = LoginCalendarRequestPacket.Fetch });
        }

        internal bool LoginCalendarOpen { get { return calendarOpen; } }

        public void DrawLoginCalendar(WorldObject me)
        {
            if (!calendarOpen) return;
            if (me == null || AreaName != "Daily Quest Room") { calendarOpen = false; return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { calendarOpen = false; e.Use(); }
            else
            {
                int hover = DrawCalendarScreen(e);
                if (calendarMessage != "" && Time.unscaledTime - calendarMessageAt < 4f)
                    MenuUi.Text(new Rect(0f, MenuUi.H - 30f, MenuUi.W, 22f), calendarMessage, 16f, new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
                if (hover > 0 && e.type == EventType.Repaint) DrawScreenItemTooltip(hover);
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) && calendarOpen) e.Use();
            GUI.matrix = saved;
        }

        private static Rect CalendarContent()
        {
            float W = MenuUi.W, H = MenuUi.H;
            float cw = W - 160f, ch = 0.8f * H - 48f;
            return new Rect((W - cw) / 2f, H - (0.48f * H + 16f) - ch / 2f, cw, ch);
        }

        private int DrawCalendarScreen(Event e)
        {
            float W = MenuUi.W, H = MenuUi.H;
            int hover = 0;
            MenuUi.Fill(new Rect(0, 0, W, H), PetPanelBack);
            ForgeSliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            ForgeSliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            const string title = "Login Calendar";
            MenuUi.Text(new Rect(80f, 41f - 17f, 500f, 34f), title, 40f, Color.white);
            var info = new Rect(80f + MenuUi.TextWidth(title, 40f) + 22.8f - 15f, 41f - 3.3f - 15f, 30f, 30f);
            ForgeImage(info, "icon_info");
            if (MenuUi.Over(info))
                MenuUi.Text(new Rect(info.xMax + 8f, info.y - 4f, 420f, 40f), "Visit the Login Seer each day to claim your daily rewards. The more you return, the more you earn.", 14f, MenuUi.Light, TextAnchor.UpperLeft, true);
            if (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red")) { calendarOpen = false; return 0; }

            var box = CalendarContent();
            ForgeSliced(box, "gui_bar", CalendarBox);
            MenuUi.Text(new Rect(box.x, box.y - 20f, box.width, 20f), "Server time " + DateTime.UtcNow.ToString("HH:mm") + " UTC" +
                (calendar != null ? "   " + calendar.Month : ""), 16f, MenuUi.Grey, TextAnchor.MiddleLeft);
            if (calendar == null)
            {
                MenuUi.Text(box, "Asking the Login Seer...", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
                return 0;
            }

            var view = new Rect(box.x + 10f, box.y + 10f, box.width - 20f, box.height - 20f);
            const float sw = 80f, sh = 74f, gap = 8f;
            int cols = Mathf.Max(1, Mathf.FloorToInt((view.width + gap) / (sw + gap)));
            int days = calendar.Items.Length, rows = (days + cols - 1) / cols;
            float most = Mathf.Max(0f, rows * (sh + gap) - gap - view.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) calendarScroll = Mathf.Clamp(calendarScroll + e.delta.y * 20f, 0f, most);
            calendarScroll = Mathf.Clamp(calendarScroll, 0f, most);
            bool anyReady = false;
            for (int i = 0; i < days; i++)
            {
                int day = i + 1;
                var r = new Rect(view.x + (i % cols) * (sw + gap), view.y + (i / cols) * (sh + gap) - calendarScroll, sw, sh);
                CutRow cut;
                if (!CutRowBegin(r, view, e, out cut)) continue;
                bool claimed = calendar.IsClaimed(day), ready = calendar.Ready(day);
                anyReady |= ready;
                CalendarSlot(r, ready ? "calendar_frame_claim" : claimed ? "calendar_frame_claimed" : "calendar_frame");
                if (!ready && !claimed && MenuUi.Over(r)) MenuUi.Fill(r, new Color(1f, 1f, 1f, 0.06f));
                MenuUi.Text(new Rect(r.x, r.y, 24f, 26f), day.ToString(), 20f, ready ? Color.white : Color.black, TextAnchor.MiddleCenter);
                int item = calendar.Items[i];
                if (item != 0)
                {
                    Icon(MenuUi.Px(new Rect(r.center.x - 24f, r.center.y - 24f, 48f, 48f)), item);
                    if (calendar.Quantities[i] > 1)
                        MenuUi.Text(new Rect(r.center.x + 24f - 10f - 20f, r.center.y + 24f - 8f - 10f, 40f, 20f), "x" + calendar.Quantities[i], 20f, Color.white, TextAnchor.MiddleCenter);
                    if (MenuUi.Over(r)) hover = item;
                }
                if (claimed) ForgeImage(new Rect(r.xMax - 10f - 8f, r.y + 10f - 8f, 16f, 16f), "calendar_check");
                else if (ready) ForgeImage(new Rect(r.xMax - 10f - 8f, r.y + 10f - 8f, 16f, 16f), "calendar_claim");
                if (ready && MenuUi.Clicked(r))
                    host.Send(new LoginCalendarRequestPacket { Action = LoginCalendarRequestPacket.Claim, Day = day });
                CutRowEnd(cut, e);
            }
            if (most > 0f) calendarScroll = DrawPetScrollbar("logincalendar.calendarScroll.150", new Rect(box.xMax - 4f - 16f + 5f, box.y + 24f, 6f, box.height - 48f), calendarScroll, most, view.height);

            ForgeImage(new Rect(box.x + 16f - 15.3f, box.yMax + 20f - 15.3f, 30.67f, 30.67f), "calendar_claim");
            MenuUi.Text(new Rect(box.x + 36f, box.yMax + 10f, 214f, 20f), "Reward ready to claim", 20f, MenuUi.Grey, TextAnchor.MiddleLeft);
            ForgeImage(new Rect(box.x + 250f + 16f - 15.3f, box.yMax + 20f - 15.3f, 30.67f, 30.67f), "calendar_check");
            MenuUi.Text(new Rect(box.x + 250f + 36f, box.yMax + 10f, 214f, 20f), "Item claimed already", 20f, MenuUi.Grey, TextAnchor.MiddleLeft);

            var claimAll = new Rect(box.xMax - 186.79f, box.yMax + 5.2f, 186.79f, 34f);
            if (anyReady && MenuUi.Button(claimAll, "Click to Claim All"))
                host.Send(new LoginCalendarRequestPacket { Action = LoginCalendarRequestPacket.ClaimAll });
            int left = calendar.SecondsLeft - (int)(Time.unscaledTime - calendarAt);
            if (left < 3 * 86400)
                MenuUi.Text(new Rect(box.xMax - 763.49f, box.yMax + 40f, 640f, 34f), "Calendar will soon end, remember to claim before it ends.", 20f, CalendarEndRed);
            return hover;
        }

        private static void CalendarSlot(Rect r, string name)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) { ForgeSliced(r, name); return; }
            var t = sp.texture;
            var tr = sp.textureRect;
            var b = sp.border;
            var p = MenuUi.Px(r);
            float k = 100f / sp.pixelsPerUnit * MenuUi.K;
            float x0 = Mathf.Round(p.x), x3 = Mathf.Round(p.xMax), y0 = Mathf.Round(p.y), y3 = Mathf.Round(p.yMax);
            float x1 = Mathf.Min(x3, x0 + Mathf.Round(b.x * k)), x2 = Mathf.Max(x1, x3 - Mathf.Round(b.z * k));
            float y1 = Mathf.Min(y3, y0 + Mathf.Round(b.w * k)), y2 = Mathf.Max(y1, y3 - Mathf.Round(b.y * k));
            float[] xs = { x0, x1, x2, x3 }, ys = { y0, y1, y2, y3 };
            float[] us = { tr.x, tr.x + b.x, tr.xMax - b.z, tr.xMax }, vs = { tr.yMax, tr.yMax - b.w, tr.y + b.y, tr.y };
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    if (xs[i + 1] <= xs[i] || ys[j + 1] <= ys[j] || us[i + 1] <= us[i] || vs[j] <= vs[j + 1]) continue;
                    GuiBatch.DrawTextureWithTexCoords(new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]), t,
                        new Rect(us[i] / t.width, vs[j + 1] / t.height, (us[i + 1] - us[i]) / t.width, (vs[j] - vs[j + 1]) / t.height));
                }
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
