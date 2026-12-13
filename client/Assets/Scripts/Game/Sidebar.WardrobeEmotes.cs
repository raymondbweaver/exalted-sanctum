using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public EmoteSets EmoteChoices;
        public Func<List<ObjectInfo>> EmoteList;
        private int wardEmoteSlot;
        private readonly List<ObjectInfo> wardEmoteCells = new List<ObjectInfo>();
        private static readonly Color32 WardSlotNumber = new Color32(255, 255, 255, 0x78);

        private void DrawWardEmotes(WorldObject me, Rect c, Event e)
        {
            var sets = EmoteChoices;
            var all = EmoteList != null ? EmoteList() : new List<ObjectInfo>();
            if (sets == null) return;
            float cx = c.center.x, cy = c.center.y;

            var frame = new Rect(cx - 248.1f - 62f, c.y + 125f - 62f, 124f, 124f);
            MenuUi.Image(frame, "character_characterBack");
            var pic = SkinThumb(me, CurrentSkin(me));
            if (pic != null) WardPicture(new Rect(frame.center.x - 48f, frame.center.y - 48f, 96f, 96f), pic, 8.33f);
            MenuUi.Text(new Rect(cx - 125.49f - 49.37f, cy - 177f, 98.74f, 90f), "Victory Emote", 30f, Color.white, TextAnchor.MiddleCenter, true);
            DrawSetSlot(WardSetSlot(c, -1), -1, "V", sets.Victory, all);

            for (int i = 0; i < EmoteSets.Size; i++) DrawSetSlot(WardSetSlot(c, i), i, (i + 1).ToString(), sets.Current[i], all);

            for (int k = 0; k < EmoteSets.Presets; k++)
            {
                var t = WardPresetToggle(c, k);
                MenuUi.Sliced(t, k == sets.Active ? "button_primary" : "button_hover");
                MenuUi.Text(t, (k + 1).ToString(), 30f, Color.white, TextAnchor.MiddleCenter);
                if (k != sets.Active && MenuUi.Clicked(t)) { sets.Active = k; sets.Save(); }
            }

            wardEmoteCells.Clear();
            wardEmoteCells.Add(null);
            foreach (var o in all) if (sets.Owns(o)) wardEmoteCells.Add(o);
            foreach (var o in all) if (!sets.Owns(o)) wardEmoteCells.Add(o);
            var box = WardEmoteBox(c);
            MenuUi.Sliced(box, "options_volume_slider", WardListBack);
            int rows = (wardEmoteCells.Count + 3) / 4;
            float most = Mathf.Max(0f, rows * 72f + 2f - box.height);
            if (e.type == EventType.ScrollWheel && box.Contains(MenuUi.Mouse)) wardScroll += e.delta.y * 20f;
            wardScroll = Mathf.Clamp(wardScroll, 0f, most);
            string chosen = wardEmoteSlot < 0 ? sets.Victory : sets.Current[wardEmoteSlot];
            for (int i = 0; i < wardEmoteCells.Count; i++)
            {
                var r = WardEmoteCell(box, i, wardScroll);
                if (r.yMax < box.y || r.y > box.yMax) continue;
                bool whole = r.y >= box.y && r.yMax <= box.yMax;
                var o = wardEmoteCells[i];
                GUI.BeginGroup(MenuUi.Px(box));
                var local = new Rect(r.x - box.x, r.y - box.y, r.width, r.height);
                MenuUi.Sliced(local, (o == null ? chosen == "" : o.Id == chosen) ? "attributes_stats_list_button_golden" : "attributes_stats_list_button");
                if (o == null)
                {
                    ForgeImage(new Rect(local.center.x - 24f, local.center.y - 6.7f - 24f, 48f, 48f), "icon_decline");
                    MenuUi.Text(new Rect(local.center.x + 1.6f - 33f, local.center.y + 14.1f - 9f, 66f, 18f), "None", 20f, Color.white, TextAnchor.MiddleCenter);
                }
                else
                {
                    bool owned = sets.Owns(o);
                    var old = GUI.color;
                    if (!owned) GUI.color = new Color(1f, 1f, 1f, 0.35f);
                    WardEmotePicture(new Rect(local.center.x - 16f - 0.1f, local.center.y - 16f - 1.2f, 32f, 32f), o, 4f);
                    GUI.color = old;
                    if (!owned) ForgeImage(new Rect(local.xMax - 20f, local.y + 4f, 16f, 16f), "icon_lock");
                }
                int price = o != null && !sets.Owns(o) ? data.EmotePrices.Gold(o.Type) : 0;
                var buy = new Rect(r.center.x - 28f, r.center.y - 13f, 56f, 26f);
                if (price > 0) EmoteBuyButton(new Rect(buy.x - box.x, buy.y - box.y, buy.width, buy.height), buy, price, Stat(me, StatsType.Credits) >= price);
                GUI.EndGroup();
                if (whole && price > 0 && MenuUi.Clicked(buy)) { AskEmotePurchase(o, price); continue; }
                if (whole && MenuUi.Clicked(r)) ChooseWardEmote(sets, o);
            }
            if (most > 0f) wardScroll = DrawPetScrollbar("wardrobeemotes.wardScroll.96", new Rect(box.xMax - 10f, box.y + 6f, 5f, box.height - 12f), wardScroll, most, box.height);
        }

        private static void EmoteBuyButton(Rect r, Rect at, int price, bool enough)
        {
            MenuUi.Sliced(r, "button_buy");
            if (MenuUi.Over(at)) MenuUi.Sliced(r, "button_hover");
            string s = price.ToString(System.Globalization.CultureInfo.InvariantCulture);
            float tw = MenuUi.TextWidth(s, 18f), x = r.center.x - (tw + 22f) / 2f;
            MenuUi.Text(new Rect(x, r.y - 1f, tw + 2f, r.height), s, 18f, enough ? Color.white : new Color(1f, 0.45f, 0.45f));
            ForgeImage(new Rect(x + tw + 1f, r.center.y - 10.5f, 21f, 21f), "gold_icon");
        }

        private void AskEmotePurchase(ObjectInfo o, int price)
        {
            int type = o.Type;
            AskPurchase(new PurchaseAsk
            {
                YesNo = true, Name = EmoteDisplay(o), Gold = price, What = "emote 0x" + type.ToString("x"),
                Send = () => { host.Send(new ExaltedSanctum.Protocol.EmoteRequestPacket { Kind = ExaltedSanctum.Protocol.EmoteRules.Buy, Type = type }); wardSent = "emote-buy 0x" + type.ToString("x"); }
            });
        }

        public void EmotePurchaseAnswered()
        {
            if (purchase != null && purchaseSending && purchase.What.StartsWith("emote ")) PurchaseAnswered(true);
        }

        private static string EmoteDisplay(ObjectInfo o)
        {
            var n = string.IsNullOrEmpty(o.DisplayId) ? o.Id : o.DisplayId;
            return n.EndsWith(" (emote)") ? n.Substring(0, n.Length - 8) : n;
        }

        private void DrawSetSlot(Rect slot, int index, string number, string id, List<ObjectInfo> all)
        {
            MenuUi.Sliced(slot, index == wardEmoteSlot ? "button_primary" : "button_secondary");
            var em = string.IsNullOrEmpty(id) ? null : all.Find(o => o.Id == id);
            if (em != null) WardEmotePicture(new Rect(slot.center.x - 25f, slot.center.y - 25f, 50f, 50f), em, 6f);
            MenuUi.Text(new Rect(slot.center.x - 27.4f - 11.35f, slot.center.y + 32.7f - 9.9f, 22.69f, 19.8f), number, 24f, WardSlotNumber, TextAnchor.MiddleCenter);
            if (index != wardEmoteSlot && MenuUi.Clicked(slot)) wardEmoteSlot = index;
        }

        private void ChooseWardEmote(EmoteSets sets, ObjectInfo o)
        {
            if (o != null && !sets.Owns(o))
            {
                wardMessage = EmoteDisplay(o) + " is locked: an admin unlocks it with /emote <player> " + EmoteDisplay(o);
                wardMessageOk = false;
                wardMessageAt = Time.unscaledTime;
                AudioManager.Play("error");
                return;
            }
            string id = o == null ? "" : o.Id;
            if (wardEmoteSlot < 0) sets.Victory = id;
            else
            {
                var wheel = sets.Current;
                int was = id == "" ? -1 : Array.IndexOf(wheel, id);
                if (was >= 0) wheel[was] = wheel[wardEmoteSlot];
                wheel[wardEmoteSlot] = id;
            }
            sets.Save();
        }

        private void WardEmotePicture(Rect r, ObjectInfo o, float perTexel)
        {
            var t = EmoteSets.Frame(o, Time.unscaledTime);
            var sp = t.IsValid ? sheets.Get(t.Sheet, t.Index) : null;
            if (sp != null) WardPicture(r, sp, perTexel);
        }

        private static Rect WardSetSlot(Rect c, int i)
        {
            if (i < 0) return new Rect(c.center.x - 27.3f - 37.5f, c.center.y - 132f - 45f, 75f, 90f);
            float left = c.center.x - 146.4f - 180.06f + 24.06f, top = c.y + 125f + 62f + 4f;
            return new Rect(left + (i % 4) * 79f, top + (i / 4) * 94f, 75f, 90f);
        }

        private static Rect WardPresetToggle(Rect c, int k)
        {
            return new Rect(c.center.x - 155f - 180.06f + 46.06f + k * 34f, c.center.y + 183.9f - 24f, 30f, 48f);
        }

        private static Rect WardEmoteBox(Rect c)
        {
            float h = c.height - 63.92f - 16f, mid = c.center.y + 22.33f - 8f;
            return new Rect(c.xMax - 171.2f - 146.2f, mid - h / 2f, 292.4f, h);
        }

        private static Rect WardEmoteCell(Rect box, int i, float scroll)
        {
            return new Rect(box.x + 2f + (i % 4) * 67f, box.y + 2f + (i / 4) * 72f - scroll, 63f, 68f);
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
