using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool boardOpen;
        private int boardIndex;

        internal bool InGameNewsUp { get { return boardOpen; } }

        private void OpenGameNews() { boardOpen = true; boardIndex = 0; newsFame = null; newsTextScroll = 0f; }

        private void ChooseBoardItem(int i)
        {
            int n = account.News.Count;
            if (n == 0) return;
            i = ((i % n) + n) % n;
            if (i != boardIndex) { boardIndex = i; newsFame = null; newsTextScroll = 0f; }
        }

        private void DrawGameNews()
        {
            if (!boardOpen) return;
            if (account == null || account.News == null) { boardOpen = false; return; }
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            KeyboardMouseInput.Dragging = true;
            DrawInfoBoard();
            GUI.matrix = saved;
        }

        private void DrawInfoBoard()
        {
            float W = MenuUi.W, H = MenuUi.H;
            MenuUi.Fill(new Rect(0, 0, W, H), new Color32(0x2D, 0x2D, 0x2D, 255));
            MenuUi.Sliced(new Rect(24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco");
            MenuUi.Sliced(new Rect(W - 24f - 16f, 10f, 32f, H - 20f), "fullscreen_deco", null, true);
            MenuUi.Text(new Rect(80f, 41f - 17f, 600f, 34f), "Information Board", 40f, Color.white);
            var e = Event.current;
            if (MenuUi.Button(new Rect(W - 130f - 50f, 41f - 17f, 100f, 34f), "Close", "button_red") || (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape))
            {
                boardOpen = false; if (e.type == EventType.KeyDown) e.Use();
                return;
            }

            const float top = 300f + 24.49f - (600f - 135.86f) / 2f, height = 600f - 135.86f;
            var list = new Rect(80f, top, 0.29f * W - 100f, height);
            var page = new Rect(0.31f * W, top, 0.69f * W - 80f, height);
            var back = new Color32(0x35, 0x35, 0x35, 255);
            MenuUi.Sliced(list, "options_volume_slider", back);
            MenuUi.Sliced(page, "options_volume_slider", back);
            var news = account.News;
            if (news.Count == 0)
            {
                MenuUi.Text(new Rect(page.x, page.y + 20f, page.width, 24f), "No news yet.", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
                return;
            }
            if (boardIndex >= news.Count) boardIndex = 0;

            for (int i = 0; i < news.Count; i++)
            {
                var b = new Rect(list.x + 5f, list.y + 5f + i * 52f, list.width - 10f, 48f);
                if (b.yMax > list.yMax - 5f) break;
                bool chosen = i == boardIndex;
                MenuUi.Sliced(b, "button_secondary");
                if (MenuUi.Over(b)) MenuUi.Sliced(b, "button_hover");
                if (chosen)
                {
                    MenuUi.Sliced(new Rect(b.x + 11.69f - 8.8f, b.center.y - 1.35f - 19.83f, 17.59f, 39.66f), "fullscreen_deco");
                    MenuUi.Sliced(new Rect(b.xMax - 11.66f - 8.8f, b.center.y - 1.35f - 19.83f, 17.59f, 39.66f), "fullscreen_deco", null, true);
                }
                MenuUi.Text(new Rect(b.x + 12f, b.y + 4f, b.width - 24f, b.height - 8f), news[i].Title ?? "", 18f, Color.white, TextAnchor.MiddleCenter, true);
                if (!chosen && MenuUi.Clicked(b)) { AudioManager.Click(); ChooseBoardItem(i); }
            }

            var item = news[boardIndex];
            var slot = new Rect(page.x + 30f, page.y + 16f, page.width - 60f, page.height - 65.89f - 16f);
            MenuUi.Text(new Rect(slot.x, slot.y, slot.width, 30f), item.Title ?? "", 28f, Color.white, TextAnchor.MiddleCenter);
            var date = DateTimeOffset.FromUnixTimeSeconds(item.Date).UtcDateTime;
            MenuUi.Text(new Rect(slot.x, slot.y + 32f, slot.width, 16f), date.ToString("d MMM yyyy") + " UTC", 14f, MenuUi.Light, TextAnchor.MiddleCenter);
            DrawNewsText(new Rect(slot.x, slot.y + 56f, slot.width, slot.height - 56f - 42f), item.Text ?? "");
            DrawNewsAction(item, new Rect(slot.center.x - 95f, slot.yMax - 34f, 190f, 32f), slot.x, slot.width);

            float dotsW = news.Count * 8f + (news.Count - 1) * 2f, cy = page.yMax - 29f;
            float dx = page.center.x - dotsW / 2f;
            for (int i = 0; i < news.Count; i++)
                MenuUi.Image(new Rect(dx + i * 10f, cy - 4f, 8f, 8f), "circle8", new Color(1f, 1f, 1f, i == boardIndex ? 0.749f : 0.349f));
            var left = new Rect(dx - 32f - 18f, cy - 24f, 36f, 48f);
            var right = new Rect(dx + dotsW + 32f - 18f, cy - 24f, 36f, 48f);
            if (ArrowButton(left, true)) ChooseBoardItem(boardIndex - 1);
            if (ArrowButton(right, false)) ChooseBoardItem(boardIndex + 1);
        }

        private static bool ArrowButton(Rect r, bool pointsLeft)
        {
            MenuUi.Sliced(r, "button_secondary");
            if (MenuUi.Over(r)) MenuUi.Sliced(r, "button_hover");
            MenuUi.Image(new Rect(r.center.x - 6f, r.center.y - 10.5f, 12f, 21f), "options_arrow", null, false, !pointsLeft);
            bool hit = MenuUi.Clicked(r);
            if (hit) AudioManager.Click();
            return hit;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
