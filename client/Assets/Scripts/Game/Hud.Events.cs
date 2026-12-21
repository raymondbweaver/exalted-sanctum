using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public enum EventButton { None, AccountLevel, Customize, Shop, Calendar, Gift, Leaderboards }

        private const float EventPitch = 44f;
        private const int EventsPerRow = 6;
        public const string NotHereText = "Not on this server";
        public const string AccountLevelTitle = "Account Levels", CustomizeTitle = "Customize Character", CalendarTitle = "Events Calendar",
            LeaderboardsTitle = "Leaderboards", ClickToOpen = "Click to open!";
        private readonly List<EventButton> eventRow = new List<EventButton>(EventsPerRow + 1);

        public static bool EventsShownIn(string map) { return ShowsResources(map); }

        public static bool LeaderboardActive { get { return false; } }

        public static Rect EventCell(int i)
        {
            return new Rect(GiftButton.x + EventPitch * (i % EventsPerRow), GiftButton.y + EventPitch * (i / EventsPerRow), 40f, 40f);
        }

        private void BuildEventRow(WorldObject me, string map)
        {
            eventRow.Clear();
            if (me == null || !EventsShownIn(map)) return;
            bool nexus = map == "Nexus";
            if (nexus) eventRow.Add(EventButton.AccountLevel);
            eventRow.Add(EventButton.Customize);
            if (nexus) eventRow.Add(EventButton.Shop);
            eventRow.Add(EventButton.Calendar);
            if (Stat(me, StatsType.GiftsWaiting) > 0) eventRow.Add(EventButton.Gift);
            if (LeaderboardActive) eventRow.Add(EventButton.Leaderboards);
        }

        public EventButton DrawEvents(WorldObject me, string map, bool live)
        {
            eventsMe = me;
            BuildEventRow(me, map);
            if (eventRow.Count == 0) return EventButton.None;
            var vm = new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / Sidebar.Scale;
            var e = Event.current;
            EventButton hovered = EventButton.None, clicked = EventButton.None;
            Rect hoverRect = new Rect();
            for (int i = 0; i < eventRow.Count; i++)
            {
                var b = eventRow[i];
                var r = EventCell(i);
                bool over = live && r.Contains(vm);
                if (over) { hovered = b; hoverRect = r; KeyboardMouseInput.Dragging = true; }
                HudArt.Sliced(r, "hud_events");
                if (over) HudArt.Sliced(r, "button_hover");
                DrawEventIcon(b, r, me);
                bool press = live && e.type == EventType.MouseDown && e.button == 0 && r.Contains(vm);
                if (press)
                {
                    if (e.type != EventType.Repaint) e.Use();
                    if (EventOpens(b)) { AudioManager.Click(); clicked = b; }
                }
            }
            if (hovered != EventButton.None)
            {
                string title, text;
                EventTip(hovered, out title, out text);
                InfoTip(new Vector2(hoverRect.x, hoverRect.yMax + 8f), title, text);
            }
            return clicked;
        }

        private static bool EventOpens(EventButton b) { return b == EventButton.Customize || b == EventButton.Shop || b == EventButton.AccountLevel; }
        private WorldObject eventsMe;

        private void EventTip(EventButton b, out string title, out string text)
        {
            switch (b)
            {
                case EventButton.AccountLevel: AccountLevelTip(eventsMe, out title, out text); break;
                case EventButton.Customize: title = CustomizeTitle; text = ClickToOpen; break;
                case EventButton.Shop: title = ShopTitle; text = ShopText; break;
                case EventButton.Calendar: title = CalendarTitle; text = NotHereText; break;
                case EventButton.Gift: title = GiftTitle; text = GiftText; break;
                default: title = LeaderboardsTitle; text = NotHereText; break;
            }
        }

        private void DrawEventIcon(EventButton b, Rect r, WorldObject me)
        {
            switch (b)
            {
                case EventButton.AccountLevel: AtlasIcon(new Rect(r.center.x - 14f, r.center.y - 14f, 28f, 28f), "8x8 Account Level icon stars yellow"); DrawAccountBadge(r, me); break;
                case EventButton.Customize: AtlasIcon(Icon32(r), "icon_customise"); break;
                case EventButton.Shop: DrawShopIcon(r); break;
                case EventButton.Calendar: AtlasIcon(Icon32(r), "icon_calendar"); break;
                case EventButton.Gift: DrawGiftIcon(r); break;
                case EventButton.Leaderboards: AtlasIcon(Icon32(r), "icon_leaderboards"); break;
            }
        }

        private static Rect Icon32(Rect r) { return new Rect(r.center.x - 16f, r.center.y - 16f, 32f, 32f); }

        private static void AtlasIcon(Rect r, string name)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture;
            var tr = sp.textureRect;
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
        }

    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
