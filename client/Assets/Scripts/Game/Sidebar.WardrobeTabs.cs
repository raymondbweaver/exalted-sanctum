using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private readonly HashSet<int> wardGravesOwned = new HashSet<int>();
        private int[] wardGraveChoice = new int[WardrobeTabRules.Tiers];
        private readonly HashSet<int> wardFavTitles = new HashSet<int>();
        private readonly HashSet<int> wardOwnedTitles = new HashSet<int>();
        private int wardTitleA, wardTitleB, wardPendA, wardPendB;
        private string wardTabsSent = "";

        private static Dictionary<int, WardrobeTitle> titleCache;
        private static GameData titleCacheData;

        private void RequestWardrobeTabs() { WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.List }); }

        private void WardTabsSend(WardrobeTabsRequestPacket p)
        {
            host.Send(p);
            wardTabsSent = p.Mode + " " + p.Theme + " " + p.TitleA.ToString("x") + "/" + p.TitleB.ToString("x") + (p.Stone != 0 ? " " + p.Stone.ToString("x") : "");
        }

        public void OnWardrobeTabs(WardrobeTabsStatePacket p)
        {
            bool ok = p.Result == WardrobeTabRules.Done;
            if (ok || p.Mode == WardrobeTabRules.List)
            {
                wardGravesOwned.Clear();
                foreach (int t in p.OwnedGraves) wardGravesOwned.Add(t);
                wardGraveChoice = new int[WardrobeTabRules.Tiers];
                for (int i = 0; i < wardGraveChoice.Length && i < p.ChosenGraves.Length; i++) wardGraveChoice[i] = p.ChosenGraves[i];
                wardOwnedTitles.Clear();
                foreach (int t in p.OwnedTitles) wardOwnedTitles.Add(t);
                wardFavTitles.Clear();
                foreach (int t in p.FavouriteTitles) wardFavTitles.Add(t);
                wardTitleA = p.TitleA;
                wardTitleB = p.TitleB;
                if (p.Mode == WardrobeTabRules.List || p.Mode == WardrobeTabRules.ChooseTitle) { wardPendA = wardTitleA; wardPendB = wardTitleB; }
                if (p.Mode == WardrobeTabRules.List) wardTheme = Mathf.Max(0, GravestoneThemes().IndexOf(EquippedTheme(wardTier)));
            }
            if (p.Mode == WardrobeTabRules.List && ok) return;
            if (ok && p.Mode == WardrobeTabRules.FavouriteTitle) return;
            if (ok && p.Mode == WardrobeTabRules.ChooseTitle) { playerWardrobeOpen = false; return; }
            wardMessage = !string.IsNullOrEmpty(p.Message) ? p.Message : p.Mode == WardrobeTabRules.ChooseTitle ? "Title saved." : "Gravestone selected.";
            wardMessageOk = ok;
            wardMessageAt = Time.unscaledTime;
            AudioManager.Play(ok ? "button_click" : "error");
        }

        private static Dictionary<int, WardrobeTitle> Titles(GameData data)
        {
            if (titleCache != null && titleCacheData == data) return titleCache;
            titleCache = new Dictionary<int, WardrobeTitle>();
            titleCacheData = data;
            if (data != null)
                foreach (var t in data.WardrobeTitles)
                    titleCache[t.Type] = new WardrobeTitle { Type = t.Type, Tier = t.Tier, Name = t.Name, Kind = t.Kind, Unlock = t.Text };
            return titleCache;
        }

        private static WardrobeTitle TitleDef(GameData data, int type)
        {
            WardrobeTitle t;
            return type != 0 && Titles(data).TryGetValue(type, out t) ? t : null;
        }

        public static string TitleOf(GameData data, WorldObject o)
        {
            if (o == null) return "";
            int a = Stat(o, StatsType.TitleA), b = Stat(o, StatsType.TitleB);
            if (a == 0 && b == 0) return "";
            long key = ((long)a << 32) | (uint)b;
            string text;
            if (titleTexts.TryGetValue(key, out text)) return text;
            if (titleTexts.Count >= 1024) titleTexts.Clear();
            return titleTexts[key] = WardrobeTabRules.TitleText(TitleDef(data, a), TitleDef(data, b));
        }
        private static readonly Dictionary<long, string> titleTexts = new Dictionary<long, string>();

        private bool OwnsTitle(WardrobeEntry t) { return t.Text.Length == 0 || wardOwnedTitles.Contains(t.Type); }

        private static readonly Color[] TitleTierColors = { Color.white, Color.white, new Color32(0xEF, 0xB5, 0x73, 255), new Color32(0xCA, 0xD1, 0xE3, 255),
                                                            new Color32(0xED, 0xDB, 0x94, 255), new Color32(0xBA, 0x5A, 0x51, 255) };
        private static readonly Color TitleAmount = new Color32(0xE7, 0xA8, 0x00, 255);

        private static Color TitleTierColor(int tier) { return tier >= 0 && tier < TitleTierColors.Length ? TitleTierColors[tier] : Color.white; }

        private void DrawWardTitles(WorldObject me, Rect c, Event e)
        {
            var bar = new Rect(c.center.x - 322.5f, c.y + 44.9f, 645f, 40f);
            MenuUi.Sliced(bar, "options_volume_slider", new Color32(0x2D, 0x2D, 0x2D, 255));
            string who = string.IsNullOrEmpty(me.Name) ? (me.Info != null ? me.Info.ClassName : "") : me.Name;
            WardrobeTitle a = TitleDef(data, wardPendA), b = TitleDef(data, wardPendB);
            string picked = WardrobeTabRules.TitleText(a, b);
            MenuUi.Text(new Rect(bar.x + 16f, bar.y, bar.width - 220f, bar.height), picked.Length > 0 ? who + " " + picked : who, 24f, Color.white);
            string why;
            bool changed = wardPendA != wardTitleA || wardPendB != wardTitleB;
            bool can = !changed || WardrobeTabRules.CanWear(a, b, wardPendA, wardPendB, wardOwnedTitles, out why);
            if (MenuUi.Button(new Rect(bar.xMax - 90.1f - 85f, bar.center.y - 1.5f - 16f, 170f, 32f), "Save", "button_primary", 18f, can))
            {
                if (changed) WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.ChooseTitle, TitleA = wardPendA, TitleB = wardPendB });
                else playerWardrobeOpen = false;
            }
            float tw = 320f;
            var tabs = new Rect(c.center.x - 322.5f, c.y + 113.67f - 16f, 645f, 32f);
            if (MenuUi.Tab(new Rect(tabs.x, tabs.y, tw, 32f), wardTitleTab == 0, "Full")) { wardTitleTab = 0; wardScroll = wardScroll2 = 0f; }
            if (MenuUi.Tab(new Rect(tabs.xMax - tw, tabs.y, tw, 32f), wardTitleTab == 1, "Modular")) { wardTitleTab = 1; wardScroll = wardScroll2 = 0f; }
            if (wardTitleTab == 0)
                DrawTitleList(new Rect(c.center.x - 322.5f, c.y + 134f, 645f, 307f), "", TitleList(WardrobeTabRules.Full), ref wardScroll, e, true, 0);
            else
            {
                DrawTitleList(new Rect(c.center.x - 169f - 160f, c.y + 134f, 320f, 310f), "PREFIX", TitleList(WardrobeTabRules.Prefix), ref wardScroll, e, false, 1);
                DrawTitleList(new Rect(c.center.x + 168f - 160f, c.y + 134f, 320f, 310f), "SUFFIX", TitleList(WardrobeTabRules.Suffix), ref wardScroll2, e, false, 2);
            }
        }

        private List<WardrobeEntry> TitleList(string kind)
        {
            return WardrobeTabRules.FavouritesFirst(data.WardrobeTitles.Where(t => t.Kind == kind && (!t.Secret || OwnsTitle(t))), t => t.Type, wardFavTitles);
        }

        private int HiddenTitles() { return data.WardrobeHiddenTitles + data.WardrobeTitles.Count(t => t.Secret && !OwnsTitle(t)); }

        private static Rect TitleStarRect(Rect row) { return new Rect(row.xMax - 40f, row.center.y - 12f, 24f, 24f); }

        internal Rect WardTitleRow(Rect view, int i, List<float> heights, float scroll)
        {
            float y = 5f;
            for (int k = 0; k < i; k++) y += heights[k] + 4f;
            return new Rect(view.x + 5f, view.y + y - scroll, view.width - 30f, heights[i]);
        }

        private List<float> TitleHeights(List<WardrobeEntry> list, float w)
        {
            return list.Select(t => OwnsTitle(t) ? 48f : Mathf.Max(48f, 10f + 18f + 3f + MenuUi.TextHeight(t.Text.Length > 0 ? t.Text : " ", 16f, w - 124f))).ToList();
        }

        private static string TitleUnlockRich(WardrobeEntry t)
        {
            int at = t.Amount.Length > 0 ? t.Text.IndexOf(t.Amount, System.StringComparison.Ordinal) : -1;
            if (at < 0) return t.Text;
            return t.Text.Substring(0, at) + "<color=#" + ColorUtility.ToHtmlStringRGB(TitleAmount) + ">" + t.Amount + "</color>" + t.Text.Substring(at + t.Amount.Length);
        }

        private static Rect TitleView(Rect box, string head) { return head.Length > 0 ? new Rect(box.x, box.y + 32f, box.width, box.height - 32f) : box; }

        private void DrawTitleList(Rect box, string head, List<WardrobeEntry> list, ref float scroll, Event e, bool hiddenLine, int slot)
        {
            MenuUi.Sliced(box, "options_volume_slider", WardListBack);
            var view = TitleView(box, head);
            if (head.Length > 0)
            {
                var h = new Rect(box.x + 4f, box.y + 4f, box.width - 8f, 24f);
                MenuUi.Fill(h, new Color32(0x33, 0x33, 0x33, 255));
                MenuUi.Text(h, head, 16f, Color.white, TextAnchor.MiddleCenter);
            }
            float w = view.width - 30f;
            var heights = TitleHeights(list, w);
            float total = heights.Sum(x => x + 4f) + (hiddenLine ? 30f : 0f) + 10f;
            float most = Mathf.Max(0f, total - view.height);
            if (e.type == EventType.ScrollWheel && view.Contains(MenuUi.Mouse)) scroll += e.delta.y * 20f;
            scroll = Mathf.Clamp(scroll, 0f, most);
            GUI.BeginGroup(MenuUi.Px(view));
            float y = 5f;
            for (int i = 0; i < list.Count; i++)
            {
                var row = new Rect(5f, y - scroll, w, heights[i]);
                y += heights[i] + 4f;
                if (row.yMax < 0f || row.y > view.height) continue;
                var t = list[i];
                bool owned = OwnsTitle(t), picked = t.Type == (slot == 2 ? wardPendB : wardPendA);
                byte grey = picked ? (byte)0x71 : owned ? (byte)0x38 : (byte)0x14;
                MenuUi.Fill(row, new Color32(grey, grey, grey, 255));
                Color name = TitleTierColor(t.Tier);
                if (owned)
                {
                    MenuUi.Text(new Rect(row.x + 24f, row.y, row.width - 70f, row.height), t.Name, 18f, name);
                    TitleStar(TitleStarRect(row), wardFavTitles.Contains(t.Type));
                }
                else
                {
                    MenuUi.Text(new Rect(row.x + 24f, row.y + 5f, row.width - 124f, 20f), t.Name, 18f, name);
                    MenuUi.Text(new Rect(row.x + 24f, row.y + 26f, row.width - 124f, row.height - 28f), TitleUnlockRich(t), 16f, WardUnlockText, TextAnchor.UpperLeft, true, true);
                    var tag = new Rect(row.xMax - 18f - 60f, row.center.y - 13f, 60f, 26f);
                    MenuUi.Sliced(tag, "button_buy", new Color(0.44f, 0.47f, 0.47f));
                    MenuUi.Text(tag, "Locked", 16f, Color.white, TextAnchor.MiddleCenter);
                }
            }
            int hidden = hiddenLine ? HiddenTitles() : 0;
            if (hidden > 0)
                MenuUi.Text(new Rect(5f, y - scroll, w, 26f), "and " + hidden + " hidden titles", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (list.Count == 0) MenuUi.Text(new Rect(0f, 0f, view.width, view.height), "None", 18f, MenuUi.Grey, TextAnchor.MiddleCenter);
            GUI.EndGroup();
            for (int i = 0; i < list.Count; i++)
            {
                var row = WardTitleRow(view, i, heights, scroll);
                var shown = Rect.MinMaxRect(row.x, Mathf.Max(row.y, view.y), row.xMax, Mathf.Min(row.yMax, view.yMax));
                if (shown.height <= 0f || !OwnsTitle(list[i])) continue;
                int type = list[i].Type;
                var star = TitleStarRect(row);
                if (star.y >= shown.y && star.yMax <= shown.yMax && MenuUi.Clicked(star))
                {
                    WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.FavouriteTitle, TitleA = type, TitleB = wardFavTitles.Contains(type) ? 0 : 1 });
                    continue;
                }
                if (!MenuUi.Clicked(shown)) continue;
                if (slot == 0) { wardPendA = wardPendA == type ? 0 : type; wardPendB = 0; }
                else if (slot == 1) { if (TitleDef(data, wardPendA) != null && TitleDef(data, wardPendA).Kind == WardrobeTabRules.Full) wardPendA = 0; wardPendA = wardPendA == type ? 0 : type; }
                else { if (TitleDef(data, wardPendA) != null && TitleDef(data, wardPendA).Kind == WardrobeTabRules.Full) wardPendA = 0; wardPendB = wardPendB == type ? 0 : type; }
            }
            if (most > 0f) scroll = DrawPetScrollbar("wardrobetabs.scroll.249", new Rect(view.xMax - 14f, view.y + 6f, 6f, view.height - 12f), scroll, most, view.height);
        }

        private static void TitleStar(Rect r, bool on)
        {
            MenuUi.Image(r, "character_classRank_star", Color.white, true);
            if (!on) MenuUi.Image(new Rect(r.center.x - r.width * 0.32f, r.center.y - r.height * 0.3f, r.width * 0.64f, r.height * 0.64f), "character_classRank_star", new Color32(0x19, 0x19, 0x19, 255), true);
        }

        private List<string> GravestoneThemes() { return data.WardrobeGravestones.Select(g => g.Theme).Distinct().ToList(); }

        private bool OwnsStone(WardrobeEntry stone) { return stone != null && data.WardrobeTable.OwnsStone(wardGravesOwned, stone.Type); }

        private string EquippedTheme(int tier)
        {
            var s = data.WardrobeTable.Stone(data.WardrobeTable.Equipped(wardGraveChoice, tier));
            return s != null ? s.Theme : WardrobeTabRules.DefaultTheme;
        }

        private bool ThemeChanges(string theme)
        {
            if (!data.WardrobeTable.OwnsTheme(wardGravesOwned, theme)) return false;
            var after = data.WardrobeTable.ThemeChoice(theme, wardGravesOwned, wardGraveChoice);
            return after != null && !after.SequenceEqual(wardGraveChoice);
        }

        internal Rect WardThemeRow(Rect list, int i) { return new Rect(list.x + 5f, list.y + 5f + i * (WardRow + WardGap) - wardScroll, list.width - 20f, WardRow); }

        private static Rect WardTierSlot(Rect c, int i) { return new Rect(c.x + 26f + i * 59f, c.y + 36f + 3f, 58f, 58f); }

        private static Rect WardGraveRowBuy(Rect row) { return new Rect(row.xMax - 40f - 30f, row.center.y - 13f, 60f, 26f); }

        internal static string GraveTierTip(int tier)
        {
            string when = tier == 0 ? "Equip at level 1" : tier == 1 ? "Equip at level 2-19" : "Equip at maxed stats " + (tier - 2) + "/8";
            return "Tier " + (tier + 1) + "\n" + when;
        }

        private WardrobeEntry GraveAt(string theme, int tier) { return data.WardrobeGravestones.FirstOrDefault(g => g.Theme == theme && g.Tier == tier); }

        private void DrawWardGravestones(WorldObject me, Rect c, Event e)
        {
            var themes = GravestoneThemes();
            if (themes.Count == 0) { MenuUi.Text(c, "No gravestones", 18f, MenuUi.Grey, TextAnchor.MiddleCenter); return; }
            wardTheme = Mathf.Clamp(wardTheme, 0, themes.Count - 1);
            var strip = data.WardrobeGravestones.Where(g => g.Theme == WardrobeTabRules.DefaultTheme).OrderBy(g => g.Tier).ToList();
            wardTier = Mathf.Clamp(wardTier, 0, Mathf.Max(0, strip.Count - 1));
            int hoverTier = -1;
            for (int i = 0; i < strip.Count; i++)
            {
                var slot = WardTierSlot(c, i);
                MenuUi.Sliced(slot, i == wardTier ? "characters_list_active" : "characters_list_normal");
                var pic = Gravestone(strip[i]);
                if (pic != null) WardStone(new Rect(slot.x + 5f, slot.yMax - 53f, 48f, 48f), pic, 3f);
                if (MenuUi.Over(slot)) hoverTier = i;
                if (i != wardTier && MenuUi.Clicked(slot)) wardTier = i;
            }
            var list = WardList(c, 0.04f, 0.65f, 100f, 26f);
            MenuUi.Sliced(list, "options_volume_slider", WardListBack);
            float most = Mathf.Max(0f, themes.Count * (WardRow + WardGap) + 15f - list.height);
            if (e.type == EventType.ScrollWheel && list.Contains(MenuUi.Mouse)) wardScroll += e.delta.y * 20f;
            wardScroll = Mathf.Clamp(wardScroll, 0f, most);
            int gold = Stat(me, StatsType.Credits);
            for (int i = 0; i < themes.Count; i++)
            {
                var row = WardThemeRow(list, i);
                if (row.yMax < list.y || row.y > list.yMax) continue;
                var stone = GraveAt(themes[i], wardTier);
                bool owned = stone == null || OwnsStone(stone);
                int? price = stone != null ? data.WardrobeTable.PriceOf(stone.Type) : null;
                bool sold = !owned && price != null;
                GUI.BeginGroup(MenuUi.Px(list));
                var local = new Rect(row.x - list.x, row.y - list.y, row.width, row.height);
                MenuUi.Sliced(local, i == wardTheme ? "characters_list_active" : "characters_list_normal");
                var pic = stone != null ? Gravestone(stone) : null;
                if (pic != null) WardStone(new Rect(local.x + 5f, local.center.y - 16f, 32f, 32f), pic, 2f);
                string name = stone != null ? stone.Name : themes[i];
                MenuUi.Text(new Rect(local.x + 48f, local.center.y - 10f, local.width - 56f - (sold ? 76f : 0f), 20f), name, 18f, Color.white);
                if (!owned) MenuUi.Image(new Rect(local.x + 48f + MenuUi.TextWidth(name, 18f) + 4f, local.center.y - 6f, 12f, 12f), "icon_lock");
                var buy = WardGraveRowBuy(row);
                if (sold) WardPriceButton(new Rect(buy.x - list.x, buy.y - list.y, buy.width, buy.height), buy, price.Value, gold >= price.Value);
                GUI.EndGroup();
                if (sold && buy.y >= list.y && buy.yMax <= list.yMax && MenuUi.Clicked(buy)) { wardTheme = i; WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.BuyGrave, Stone = stone.Type }); continue; }
                if (i != wardTheme && MenuUi.Clicked(Rect.MinMaxRect(row.x, Mathf.Max(row.y, list.y), row.xMax, Mathf.Min(row.yMax, list.yMax)))) wardTheme = i;
            }
            if (most > 0f) wardScroll = DrawPetScrollbar("wardrobetabs.wardScroll.346", new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f), wardScroll, most, list.height);

            var d = new Rect(c.x + 0.65f * c.width, c.y + 100f, 0.33f * c.width, c.height - 100f);
            string theme = themes[wardTheme];
            var g0 = GraveAt(theme, wardTier);
            if (g0 != null)
            {
                MenuUi.Text(new Rect(d.x + 20f, d.y + 10f, d.width - 40f, 44f), g0.Name, 18f, Color.white, TextAnchor.MiddleCenter, true);
                var frame = new Rect(d.center.x - 62f, d.y + 119.8f - 62f, 124f, 124f);
                MenuUi.Image(frame, "character_characterBack");
                var big = Gravestone(g0);
                if (big != null) WardStone(new Rect(frame.center.x - 48f, frame.center.y - 48f, 96f, 96f), big, 5f);
                MenuUi.Text(new Rect(d.x + 15f, d.y + 195.3f, d.width - 30f, 80f), g0.Text, 14f, MenuUi.Grey, TextAnchor.UpperCenter, true);
            }
            if (MenuUi.Button(new Rect(d.center.x - 85f, d.yMax - 79.3f - 16f, 170f, 32f), "Select Tier", "button_primary", 18f,
                    g0 != null && OwnsStone(g0) && data.WardrobeTable.Equipped(wardGraveChoice, wardTier) != g0.Type))
                WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.ChooseTier, Stone = g0.Type });
            if (MenuUi.Button(new Rect(d.center.x - 85f, d.yMax - 42f - 16f, 170f, 32f), "Select Theme", "button_primary", 18f, ThemeChanges(theme)))
                WardTabsSend(new WardrobeTabsRequestPacket { Mode = WardrobeTabRules.ChooseTheme, Theme = theme });

            if (hoverTier >= 0)
            {
                string[] tip = GraveTierTip(hoverTier).Split('\n');
                var slot = WardTierSlot(c, hoverTier);
                float w = Mathf.Max(MenuUi.TextWidth(tip[1], 14f), MenuUi.TextWidth(tip[0], 16f)) + 36f;
                var box = new Rect(Mathf.Min(slot.center.x, c.xMax - w - 8f), slot.yMax - 10f, w, 64f);
                MenuUi.Fill(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), new Color32(0x5A, 0x5A, 0x5A, 255));
                MenuUi.Fill(new Rect(box.x, box.y, box.width, 34f), new Color32(0x1F, 0x1F, 0x21, 255));
                MenuUi.Fill(new Rect(box.x, box.y + 34f, box.width, box.height - 34f), new Color32(0x2D, 0x2D, 0x2D, 255));
                MenuUi.Text(new Rect(box.x + 16f, box.y, box.width - 24f, 34f), tip[0], 16f, Color.white);
                MenuUi.Text(new Rect(box.x + 16f, box.y + 34f, box.width - 24f, 30f), tip[1], 14f, new Color32(0x80, 0x80, 0x80, 255));
            }
        }

        private static void WardStone(Rect box, Sprite sp, float perTexel)
        {
            var tr = sp.textureRect;
            float k = Mathf.Min(perTexel, Mathf.Min(box.width / tr.width, box.height / tr.height));
            float w = tr.width * k, h = tr.height * k;
            WardPicture(new Rect(box.center.x - w / 2f, box.yMax - h, w, h), sp, k);
        }

        private Sprite Gravestone(WardrobeEntry g)
        {
            return g.Picture.IsValid ? sheets.Get(g.Picture.Sheet, g.Picture.Index) : null;
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
