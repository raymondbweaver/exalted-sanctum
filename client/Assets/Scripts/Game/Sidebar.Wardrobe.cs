using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private const float WardW = 701.26f, WardH = 520f, WardRow = 44f, WardGap = 4f;
        private static readonly string[] WardTabs = { "Select a Skin", "Select a Title", "Select a Gravestone", "Select Emotes", "Select Entrance" };
        private static readonly Color WardListBack = new Color32(0x1F, 0x1F, 0x1F, 255), WardUnlockText = new Color32(0xB4, 0xB4, 0xB4, 255);

        public AccountInfo Account;

        private bool playerWardrobeOpen;
        private int wardTab, wardSkin, wardTheme, wardTier, wardTitleTab;
        private float wardScroll, wardScroll2;
        private string wardMessage = "";
        private bool wardMessageOk;
        private float wardMessageAt = -100f;
        private int dyeRequests;
        private string wardSent = "";

        partial void OpenDyes();

        public bool PlayerWardrobeOpen { get { return playerWardrobeOpen; } }

        public void OpenPlayerWardrobe(WorldObject me)
        {
            playerWardrobeOpen = true;
            wardTab = 0; wardTitleTab = 0; wardScroll = wardScroll2 = 0f;
            wardSkin = CurrentSkin(me);
            wardMessage = "";
            RequestWardrobeTabs();
            entrancesAsked = false;
        }

        private static int CurrentSkin(WorldObject me) { int s = Stat(me, StatsType.BaseSkin); return s > 0 ? s : 0; }

        public void OnSkinResult(SkinResultPacket p)
        {
            if (p.Success && p.Kind == SkinRules.Buy && Account != null && !Account.OwnedSkins.Contains(p.SkinType)) Account.OwnedSkins.Add(p.SkinType);
            bool boxed = p.Kind == SkinRules.Buy && PurchaseAnswered(p.Success);
            wardMessage = boxed && p.Success ? "" : p.Message ?? "";
            wardMessageOk = p.Success;
            wardMessageAt = Time.unscaledTime;
            AudioManager.Play(p.Success ? "button_click" : "error");
            if (p.Success && p.Kind == SkinRules.Reskin) playerWardrobeOpen = false;
        }

        private void DrawReskinPanel(WorldObject me, float y, Vector2 mouse, Event e)
        {
            HudArt.Text(new Rect(6, y + 4, 188, 40), "Change Skin", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            if (ExaltButton(new Rect(12, y + 58, 176, 30), "Choose", "button_primary", mouse, e)) OpenPlayerWardrobe(me);
        }

        private static Rect WardRect() { return new Rect((MenuUi.W - WardW) / 2f, (MenuUi.H - WardH) / 2f, WardW, WardH); }

        public void DrawPlayerWardrobe(WorldObject me)
        {
            if (!playerWardrobeOpen) return;
            if (me == null || (AreaName != "Vault" && AreaName != "Guild Hall")) { playerWardrobeOpen = false; return; }
            var e = Event.current;
            KeyboardMouseInput.Dragging = true;
            if (DyesOpen && e.type != EventType.Repaint) return;
            var held = HoldUnderPurchase(e);
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape) { playerWardrobeOpen = false; e.Use(); GUI.matrix = saved; return; }
            var r = WardRect();
            MenuUi.Popup(r, "Wardrobe");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.67f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red")) { playerWardrobeOpen = false; GUI.matrix = saved; return; }
            float tw = (r.width - 53.24f - 4f * (WardTabs.Length - 1)) / WardTabs.Length;
            for (int i = 0; i < WardTabs.Length; i++)
            {
                var t = new Rect(r.x + 26.62f + i * (tw + 4f), r.y + 54f, tw, 32f);
                MenuUi.Sliced(t, i == wardTab ? "tab_on" : "tab_off");
                bool wide = MenuUi.TextWidth(WardTabs[i], 18f) > tw - 10f;
                MenuUi.Text(new Rect(t.x + 4f, t.y, t.width - 8f, t.height), WardTabs[i], wide ? 14f : 18f, i == wardTab ? Color.white : MenuUi.Grey, TextAnchor.MiddleCenter, wide);
                if (i != wardTab && MenuUi.Clicked(t)) { wardTab = i; wardTitleTab = 0; wardScroll = wardScroll2 = 0f; }
            }
            var c = new Rect(r.x, r.y + 44f, r.width, r.height - 44f);
            if (wardTab == 0) DrawWardSkins(me, c, e);
            else if (wardTab == 1) DrawWardTitles(me, c, e);
            else if (wardTab == 2) DrawWardGravestones(me, c, e);
            else if (wardTab == 3) DrawWardEmotes(me, c, e);
            else DrawWardEntrances(me, c, e);
            if (wardMessage != "" && Time.unscaledTime - wardMessageAt < 4f)
                MenuUi.Text(new Rect(r.x, r.yMax + 4f, r.width, 22f), wardMessage, 16f, wardMessageOk ? new Color32(0x91, 0xFF, 0x00, 255) : new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
            DrawPurchase(me, e, held);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
            GUI.matrix = saved;
        }

        internal List<ObjectInfo> WardrobeSkins(WorldObject me)
        {
            var list = new List<ObjectInfo> { null };
            if (me == null || me.Info == null) return list;
            foreach (var s in data.SkinsOf(me.Info.Type))
                if (SkinRules.Listed(s.NoSkinSelect, s.SetSkin, GameData.OwnsSkin(Account, s), SkinPrice(s), s.UnlockSpecial)) list.Add(s);
            return list;
        }

        internal int SkinPrice(ObjectInfo s)
        {
            return s == null ? -1 : SkinRules.PriceOf(data.SkinPrices.Gold(s.Type), s.UnlockSpecial, s.NoSkinSelect);
        }

        private static string WardSkinName(ObjectInfo s)
        {
            if (s == null) return "Default";
            return !string.IsNullOrEmpty(s.DisplayId) && !s.DisplayId.StartsWith("{") ? s.DisplayId : s.Id;
        }

        private static Rect WardList(Rect c, float from = 0.04f, float to = 0.65f, float top = 54f, float bottom = 26f)
        {
            return new Rect(c.x + from * c.width, c.y + top, (to - from) * c.width, c.height - top - bottom);
        }

        internal Rect WardSkinRow(Rect list, int i) { return new Rect(list.x + 5f, list.y + 5f + i * (WardRow + WardGap) - wardScroll, list.width - 20f, WardRow); }

        private void DrawWardSkins(WorldObject me, Rect c, Event e)
        {
            var skins = WardrobeSkins(me);
            var list = WardList(c);
            MenuUi.Sliced(list, "options_volume_slider", WardListBack);
            float most = Mathf.Max(0f, skins.Count * (WardRow + WardGap) + 15f - list.height);
            if (e.type == EventType.ScrollWheel && list.Contains(MenuUi.Mouse)) wardScroll += e.delta.y * 20f;
            wardScroll = Mathf.Clamp(wardScroll, 0f, most);
            int gold = Stat(me, StatsType.Credits);
            for (int i = 0; i < skins.Count; i++)
            {
                var row = WardSkinRow(list, i);
                if (row.yMax < list.y || row.y > list.yMax) continue;
                var s = skins[i];
                int type = s == null ? 0 : s.Type;
                bool owned = s == null || GameData.OwnsSkin(Account, s);
                int price = SkinPrice(s);
                GUI.BeginGroup(MenuUi.Px(list));
                var local = new Rect(row.x - list.x, row.y - list.y, row.width, row.height);
                MenuUi.Sliced(local, type == wardSkin ? "characters_list_active" : "characters_list_normal");
                var pic = SkinThumb(me, type);
                if (pic != null) WardPicture(new Rect(local.x + 21f - 16f, local.center.y - 16f, 32f, 32f), pic, 4f);
                string name = WardSkinName(s);
                string note = owned ? "" : s.UnlockSpecial;
                float ny = note.Length > 0 ? local.y + 8f : local.center.y - 9f;
                bool priced = !owned && price >= 0;
                float textW = local.width - 56f - (priced ? 76f : 0f);
                MenuUi.Text(new Rect(local.x + 48f, ny - 1f, textW, 20f), name, 18f, Color.white);
                if (!owned) MenuUi.Image(new Rect(local.x + 48f + MenuUi.TextWidth(name, 18f) + 4f, ny + 3f, 12f, 12f), "icon_lock");
                if (note.Length > 0) MenuUi.Text(new Rect(local.x + 48f, local.y + 24f, textW, 16f), note, 14f, MenuUi.Grey);
                var buy = new Rect(row.xMax - 40f - 30f, row.center.y - 13f, 60f, 26f);
                if (priced) WardPriceButton(new Rect(buy.x - list.x, buy.y - list.y, buy.width, buy.height), buy, price, gold >= price);
                GUI.EndGroup();
                if (priced && buy.y >= list.y && buy.yMax <= list.yMax && MenuUi.Clicked(buy)) { AskSkinPurchase(me, s, price); wardSkin = type; continue; }
                if (MenuUi.Clicked(Rect.MinMaxRect(row.x, Mathf.Max(row.y, list.y), row.xMax, Mathf.Min(row.yMax, list.yMax)))) { wardSkin = type; }
            }
            if (most > 0f) wardScroll = DrawPetScrollbar("wardrobe.wardScroll.184", new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f), wardScroll, most, list.height);
            MenuUi.Image(new Rect(list.x, list.yMax - 16f, list.width, 16f), "scrollView_gradient_bottom");

            var d = new Rect(c.x + 0.65f * c.width, c.y, 0.33f * c.width, c.height);
            string cls = me.Info != null ? me.Info.ClassName : "";
            MenuUi.Text(new Rect(d.x + 25f, c.y + 50f, d.width - 50f, 32f), cls, 30f, Color.white, TextAnchor.MiddleCenter);
            var frame = new Rect(d.center.x - 62f, c.y + 140f - 62f, 124f, 124f);
            MenuUi.Image(frame, "character_characterBack");
            var big = SkinThumb(me, wardSkin);
            if (big != null) WardPicture(new Rect(frame.center.x - 48f, frame.center.y - 48f, 96f, 96f), big, 8.33f);
            var dye = new Rect(d.center.x - 20f, c.y + 230.2f - 20f, 40f, 40f);
            if (MenuUi.Button(dye, "", "button_secondary")) { dyeRequests++; OpenDyes(); }
            ForgeImage(new Rect(dye.center.x - 16f, dye.center.y - 16f, 32f, 32f), "icon_customise");
            string desc = me.Info != null ? me.Info.Description : "";
            MenuUi.Text(new Rect(d.x + 15f, c.y + 265f, d.width - 30f, 109.5f), desc, 16f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            ObjectInfo chosen = null;
            bool can = wardSkin == 0 || (data.Objects.TryGetValue(wardSkin, out chosen) && GameData.OwnsSkin(Account, chosen));
            if (MenuUi.Button(new Rect(d.center.x - 85f, c.yMax - 42f - 16f, 170f, 32f), "Select", "button_primary", 18f, can && wardSkin != CurrentSkin(me)))
                WardSend(new ReskinPacket { SkinType = wardSkin }, "reskin", wardSkin);
        }

        private void AskSkinPurchase(WorldObject me, ObjectInfo s, int price)
        {
            int type = s.Type;
            AskPurchase(new PurchaseAsk
            {
                YesNo = true,
                New = r => { var pic = SkinThumb(me, type); if (pic != null) WardPicture(r, pic, 8.33f); },
                Name = WardSkinName(s), Gold = price, BoughtTitle = "Skin Purchased", What = "skin 0x" + type.ToString("x"),
                Send = () => WardSend(new BuySkinPacket { SkinType = type }, "buy", type),
                Equip = () => { wardSkin = type; WardSend(new ReskinPacket { SkinType = type }, "reskin", type); }
            });
        }

        private void WardSend(ClientPacket p, string what, int skin)
        {
            host.Send(p);
            wardSent = what + " 0x" + skin.ToString("x");
        }

        private Sprite SkinThumb(WorldObject me, int skin)
        {
            if (me == null || me.Info == null) return null;
            return CharAnim.PortraitFor(sheets, data, me.Info, skin, 0, 0);
        }

        private static void WardPicture(Rect r, Sprite sp, float perTexel)
        {
            var tr = sp.textureRect;
            var tex = sp.texture;
            float k = Mathf.Min(perTexel, Mathf.Min(r.width / tr.width, r.height / tr.height));
            float w = tr.width * k, h = tr.height * k;
            GuiBatch.DrawTextureWithTexCoords(HudArt.Snap(MenuUi.Px(new Rect(r.center.x - w / 2f, r.center.y - h / 2f, w, h))), tex,
                new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        private static void WardPriceButton(Rect r, Rect at, int price, bool enough)
        {
            MenuUi.Sliced(r, "button_buy");
            if (MenuUi.Over(at)) MenuUi.Sliced(r, "button_hover");
            string s = price.ToString("N0");
            float tw = MenuUi.TextWidth(s, 18f);
            float x = r.center.x - (tw + 24f) / 2f;
            MenuUi.Text(new Rect(x, r.y - 1f, tw + 2f, r.height), s, 18f, enough ? Color.white : new Color(1f, 0.45f, 0.45f));
            ForgeImage(new Rect(x + tw + 2f, r.center.y - 11f, 22f, 22f), "gold_icon");
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
