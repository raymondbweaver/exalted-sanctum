using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal sealed class GoldShop
    {
        public const string NotForSale = "Gold is not for sale on this server.";
        public bool Open;
        public bool Refused;
        private Vector2? click;

        private struct Offer { public string Title, Price, Extra; public int Gold; public bool Legendary; }

        private static readonly Offer[] Offers =
        {
            new Offer { Title = "Gold Pouch", Gold = 500, Price = "$4.99" },
            new Offer { Title = "Gold Purse", Gold = 1000, Price = "$9.99" },
            new Offer { Title = "Gold Chest", Gold = 2100, Price = "$19.99", Extra = "Most Popular" },
            new Offer { Title = "Gold Casket", Gold = 5500, Price = "$49.99" },
            new Offer { Title = "Gold Hoard", Gold = 11500, Price = "$99.99", Extra = "Best Value", Legendary = true },
        };
        public static int OfferCount { get { return Offers.Length; } }

        private const float SlotW = 198.93f, SlotH = 240f, Gap = 8f, Top = 55f, Side = 20f;

        private static int Across { get { return Mathf.Max(1, Mathf.FloorToInt((MenuUi.W - 2f * Side + Gap) / (SlotW + Gap))); } }
        private static int Rows { get { return (Offers.Length + Across - 1) / Across; } }

        public static Rect Slot(int i)
        {
            int across = Across, row = i / across, inRow = Mathf.Min(across, Offers.Length - row * across);
            float left = (MenuUi.W - (inRow * SlotW + (inRow - 1) * Gap)) / 2f;
            return new Rect(left + (i % across) * (SlotW + Gap), Top + row * (SlotH + Gap), SlotW, SlotH);
        }

        public static Rect BuyButton(int i) { var r = Slot(i); return new Rect(r.center.x - 60f, r.yMax - 28f - 16f, 120f, 32f); }

        private static Rect CloseButton { get { return new Rect(MenuUi.W - 9.2f - 27.33f, 7.7f, 27.33f, 30f); } }
        private static Rect RefusedBox { get { return new Rect(MenuUi.W / 2f - 180f, 300f - 85f, 360f, 170f); } }
        private static Rect OkButton { get { var b = RefusedBox; return new Rect(b.center.x - 60f, b.yMax - 50f, 120f, 34f); } }

        public void Show() { Open = true; Refused = false; click = null; }

        public void TakeInput()
        {
            if (!Open) return;
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Escape || ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && Refused)))
            {
                if (Refused) Refused = false; else Open = false;
                e.Use();
                return;
            }
            if (e.type == EventType.MouseDown && e.button == 0) click = MenuUi.Mouse;
            if (e.isMouse || e.isKey || e.type == EventType.ScrollWheel) e.Use();
        }

        internal void Click(Vector2 at) { click = at; }

        public void Draw()
        {
            if (!Open) return;
            KeyboardMouseInput.Dragging = true; KeyboardMouseInput.Typing = true;
            var at = click; click = null;
            var mouse = MenuUi.Mouse;
            float w = MenuUi.W;
            MenuUi.Fill(new Rect(0, 0, w, MenuUi.H), new Color(0f, 0f, 0f, 100f / 255f));
            var band = new Rect(0, 0, w, 310f + (Rows - 1) * (SlotH + Gap));
            MenuUi.Sliced(band, "side_back");
            MenuUi.Text(new Rect(w / 2f - 120f, 8f, 240f, 36f), "Purchase Gold", 28f, Color.white, TextAnchor.MiddleCenter);

            bool inSlot = false;
            for (int i = 0; i < Offers.Length; i++)
            {
                var o = Offers[i];
                var r = Slot(i);
                MenuUi.Sliced(new Rect(r.x, r.y + 12f, r.width, r.height - 12f), "shop_competition_back");
                MenuUi.Text(new Rect(r.x + 10f, r.y + 44f - 16f, r.width - 20f, 32f), o.Title, 28f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleCenter);
                MenuUi.Image(new Rect(r.center.x - 28f, r.y + 104f - 28f, 56f, 56f), "gold_icon");
                MenuUi.Text(new Rect(r.x + 8f, r.yMax - 84f - 14f, r.width - 16f, 28f), o.Gold.ToString(), 28f, Color.white, TextAnchor.MiddleCenter);
                MenuUi.Text(new Rect(r.x + 10f, r.yMax - 60.3f - 9f, r.width - 20f, 18f), "Gold", 18f, new Color32(0xAD, 0xAD, 0xAD, 255), TextAnchor.MiddleCenter);
                var buy = BuyButton(i);
                MenuUi.Sliced(buy, "button_buy");
                if (!Refused && buy.Contains(mouse)) MenuUi.Sliced(buy, "button_hover");
                MenuUi.Text(new Rect(buy.x, buy.y - 1f, buy.width, buy.height), o.Price, 18f, Color.white, TextAnchor.MiddleCenter);
                if (o.Extra != null)
                {
                    var bar = new Rect(r.x - 3f, r.y - 4f, r.width + 6f, 32f);
                    MenuUi.Sliced(bar, o.Legendary ? "shop_rewardBox_legendary" : "shop_rewardBox_rare");
                    MenuUi.Text(new Rect(bar.x + 13f, bar.y + 15f - 9f, bar.width - 26f, 18f), o.Extra, 18f, Color.white, TextAnchor.MiddleCenter);
                }
                if (at.HasValue && r.Contains(at.Value)) inSlot = true;
                if (!Refused && at.HasValue && buy.Contains(at.Value)) { Refused = true; at = null; }
            }

            var x = CloseButton;
            MenuUi.Sliced(x, "button_red");
            if (!Refused && x.Contains(mouse)) MenuUi.Sliced(x, "button_hover");
            MenuUi.Text(new Rect(x.x + 0.5f, x.y - 1f, x.width, x.height), "X", 18f, Color.white, TextAnchor.MiddleCenter);

            if (Refused)
            {
                var box = MenuUi.Popup(RefusedBox, "Purchase Gold", false);
                MenuUi.Text(new Rect(box.x + 20f, box.y + 10f, box.width - 40f, 60f), NotForSale, 18f, Color.white, TextAnchor.MiddleCenter, true);
                var ok = OkButton;
                MenuUi.Sliced(ok, "button_primary");
                if (ok.Contains(mouse)) MenuUi.Sliced(ok, "button_hover");
                MenuUi.Text(new Rect(ok.x, ok.y - 1f, ok.width, ok.height), "OK", 18f, Color.white, TextAnchor.MiddleCenter);
                if (at.HasValue) Refused = false;
                return;
            }
            if (!at.HasValue) return;
            if (x.Contains(at.Value) || (!band.Contains(at.Value) && !inSlot)) Open = false;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
