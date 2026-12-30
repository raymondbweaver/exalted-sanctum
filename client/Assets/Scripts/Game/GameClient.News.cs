using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool newsOpen;

        private void DrawNews()
        {
            float pw = 400f, ph = 440f;
            var r = new Rect(MenuUi.W / 2f - pw / 2f, MenuUi.H / 2f - ph / 2f, pw, ph);
            var body = MenuUi.Popup(r, "News");
            var e0 = Event.current;
            if (MenuUi.Button(new Rect(r.center.x - 50f, r.yMax - 35f - 16f, 100f, 32f), "Close", "button_red") || (e0.type == EventType.KeyDown && e0.keyCode == KeyCode.Escape))
            {
                newsOpen = false; if (e0.type == EventType.KeyDown) e0.Use(); return;
            }
            var list = new Rect(r.x + 40f, body.y + 12f, pw - 80f, body.height - 12f - 70f);
            MenuUi.Sliced(list, "side_list_back");
            if (account.News.Count == 0) { MenuUi.Text(new Rect(list.x, list.y + 10f, list.width, 20f), "No news yet.", 16f, MenuUi.Grey, TextAnchor.MiddleCenter); return; }
            const float rowH = 74f;
            float max = Mathf.Max(0f, account.News.Count * (rowH + 5f) + 5f - list.height);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && MenuUi.Over(list)) { newsScroll = Mathf.Clamp(newsScroll + e.delta.y * 20f, 0f, max); e.Use(); }
            newsScroll = Mathf.Clamp(newsScroll, 0f, max);
            GUI.BeginGroup(MenuUi.Px(list));
            for (int i = 0; i < account.News.Count; i++)
            {
                var news = account.News[i];
                var row = new Rect(5f, 5f + i * (rowH + 5f) - newsScroll, list.width - 10f, rowH);
                if (row.yMax < 0f || row.y > list.height) continue;
                var abs = new Rect(list.x + row.x, list.y + row.y, row.width, row.height);
                MenuUi.Sliced(row, "options_volume_slider", GUI.enabled && MenuUi.Over(abs) ? new Color32(0x3B, 0x3B, 0x3B, 255) : new Color32(0x2F, 0x2F, 0x2F, 255));
                MenuUi.Text(new Rect(row.x + 10f, row.y + 6f, row.width - 20f, 20f), news.Title ?? "", 18f, Color.white);
                string text = news.Text ?? "";
                MenuUi.Text(new Rect(row.x + 10f, row.y + 28f, row.width - 20f, 40f), text.Length > 90 ? text.Substring(0, 87) + "..." : text, 14f, MenuUi.Light, TextAnchor.UpperLeft, true);
                if (MenuUi.Clicked(abs)) { selectedNews = news; newsFame = null; status = ""; newsTextScroll = 0f; }
            }
            GUI.EndGroup();
        }

        private float newsTextScroll;
        private const float NewsTextSize = 18f;

        private void DrawNewsText(Rect area, string text)
        {
            float full = NewsTextHeight(text, area.width - 12f);
            float max = Mathf.Max(0f, full - area.height);
            var e = Event.current;
            if (e.type == EventType.ScrollWheel && MenuUi.Over(area)) { newsTextScroll += e.delta.y * 24f; e.Use(); }
            newsTextScroll = Mathf.Clamp(newsTextScroll, 0f, max);
            var textTrack = new Rect(area.xMax - 6f, area.y, 4f, area.height);
            float barH = max > 0f ? Mathf.Max(24f, area.height * area.height / full) : 0f;
            newsTextScroll = ScrollDrag.Update("news.text", textTrack, ScrollDrag.Handle(textTrack, barH, newsTextScroll, max, true), newsTextScroll, max, area.height, true, MenuUi.Mouse);
            GUI.BeginGroup(MenuUi.Px(area));
            MenuUi.Text(new Rect(0f, -newsTextScroll, area.width - (max > 0f ? 12f : 0f), full), text, NewsTextSize, new Color32(0xCC, 0xCC, 0xCC, 255), TextAnchor.UpperCenter, true);
            GUI.EndGroup();
            if (max > 0f)
            {
                MenuUi.Fill(textTrack, new Color32(0x2F, 0x2F, 0x2F, 255));
                MenuUi.Fill(ScrollDrag.Handle(textTrack, barH, newsTextScroll, max, true), new Color32(0x88, 0x88, 0x88, 255));
            }
        }

        private static float NewsTextHeight(string text, float width)
        {
            return Mathf.Max(20f, MenuUi.TextHeight(text, NewsTextSize, width)) + 6f;
        }

        private void DrawNewsDetails()
        {
            float w = 460f, h = 360f;
            var r = new Rect(MenuUi.W / 2f - w / 2f, MenuUi.H / 2f - h / 2f, w, h);
            var body = MenuUi.Popup(r, selectedNews.Title ?? "News");
            float x = r.x + 40f, tw = w - 80f, y = body.y + 14f;
            var date = DateTimeOffset.FromUnixTimeSeconds(selectedNews.Date).UtcDateTime;
            MenuUi.Text(new Rect(x, y, tw, 16f), date.ToString("d MMM yyyy") + " UTC", 14f, MenuUi.Light, TextAnchor.MiddleCenter);
            DrawNewsText(new Rect(x, y + 24f, tw, 150f), selectedNews.Text ?? "");
            DrawNewsAction(selectedNews, new Rect(r.center.x - 95f, r.yMax - 35f - 16f - 42f, 190f, 32f), x, tw);
            var e = Event.current;
            if (MenuUi.Button(new Rect(r.center.x - 50f, r.yMax - 35f - 16f, 100f, 32f), "Close", "button_red") || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape))
            {
                selectedNews = null; if (e.type == EventType.KeyDown) e.Use();
            }
        }

        private void DrawNewsAction(NewsInfo item, Rect action, float x, float tw)
        {
            int charId; Uri url;
            string link = item.Link ?? "";
            if (link.StartsWith("fame:", StringComparison.Ordinal) && int.TryParse(link.Substring(5), out charId))
            {
                if (newsFame != null) MenuUi.Text(new Rect(x, action.y, tw, 32f), "Base fame: " + newsFame.BaseFame + "   Total fame earned: " + newsFame.TotalFame, 16f, MenuUi.FameOrange, TextAnchor.MiddleCenter);
                else if (MenuUi.Button(action, "View fame earned", "button_secondary", 16f, !busy))
                {
                    busy = true; var id = account.AccountId; var hostName = host; var port = apiPort;
                    Offload.Run(() =>
                    {
                        FameDetails details = null; string error = null;
                        try { details = new AccountApi(hostName, port).GetFame(id, charId); } catch (Exception ex) { error = Short(ex); }
                        mainThread.Enqueue(() => { busy = false; newsFame = details; if (error != null) { statusTitle = "News"; status = error; } });
                    });
                }
            }
            else if (Uri.TryCreate(link, UriKind.Absolute, out url) && (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp))
                if (MenuUi.Button(action, "Read more", "button_secondary", 16f)) Application.OpenURL(url.AbsoluteUri);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
