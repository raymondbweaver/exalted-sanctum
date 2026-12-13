using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool dyesOpen;
        private int dyeTab;
        private int dyeCloth = DyeRules.Keep, dyeAccessory = DyeRules.Keep;
        private bool dyeClothFame, dyeAccessoryFame;
        private int dyeStyle = DyeRules.Keep;
        private string dyeSearch = "";
        private float dyeScroll;
        private readonly HashSet<int> ownedDyes = new HashSet<int>();
        private bool dyesListed;
        private bool dyeScrollToWorn;
        private string dyeMessage = "";
        private bool dyeMessageOk;
        private float dyeMessageAt = -100f;
        private List<ObjectInfo> clothDyes, accessoryDyes;
        private string dyesSent = "";
        private int clothRemoverLit, accessoryRemoverLit;

        private static readonly int[] ClothRemovers = { 0x13e, 0x999 }, AccessoryRemovers = { 0x13d, 0x998 };
        private static readonly Color DyeClothBack = new Color32(62, 62, 62, 255);

        partial void OpenDyes() { ShowDyes(); }

        public void ShowDyes()
        {
            dyesOpen = true;
            dyeTab = 0;
            dyeCloth = dyeAccessory = dyeStyle = DyeRules.Keep;
            dyeClothFame = dyeAccessoryFame = false;
            dyeSearch = "";
            dyeSearchUnfocus = true;
            dyeScroll = 0f;
            dyeScrollToWorn = true;
            dyesListed = false;
            dyeMessage = "";
            presetChosen = 0;
            presetListOpen = presetAsking = styleCategoryOpen = false;
            dyeConfirm = dyeBuying = dyeBoughtOpen = false;
            SendCustomize(new CustomizeRequestPacket { Mode = DyeRules.List });
        }

        public bool DyesOpen { get { return dyesOpen; } }

        private static Rect DyeMenuRect() { return new Rect(MenuUi.W / 2f - 400f, MenuUi.H / 2f - 260f, 800f, 520f); }

        private void SendCustomize(CustomizeRequestPacket p)
        {
            dyesSent = p.Mode + " " + p.PresetIndex + " " + p.ClothType.ToString("x") + "/" + p.AccessoryType.ToString("x") + "/" + p.StyleType.ToString("x") + " " + p.Buy
                + (p.Buy == DyeRules.PayEach ? " " + p.FameSlots : "");
            host.Send(p);
        }

        public void OnCustomizeResult(CustomizeResultPacket p)
        {
            if (p.Owned != null)
            {
                ownedDyes.Clear();
                foreach (int t in p.Owned) ownedDyes.Add(t);
                OnDyePresets(p.Presets);
                dyesListed = true;
            }
            bool bought = dyeBuying;
            dyeBuying = false;
            if (p.Result == DyeRules.Done && !string.IsNullOrEmpty(p.Message))
            {
                dyeMessage = p.Message;
                dyeMessageOk = true;
                dyeMessageAt = Time.unscaledTime;
            }
            else if (p.Result == DyeRules.Done && (dyeCloth != DyeRules.Keep || dyeAccessory != DyeRules.Keep || dyeStyle != DyeRules.Keep))
            {
                dyeCloth = dyeAccessory = dyeStyle = DyeRules.Keep;
                dyeClothFame = dyeAccessoryFame = false;
                if (bought) { dyeConfirm = false; dyeBoughtOpen = true; }
                else
                {
                    dyeMessage = "Your character has been customized";
                    dyeMessageOk = true;
                    dyeMessageAt = Time.unscaledTime;
                }
                AudioManager.Play("button_click");
            }
            else if (p.Result != DyeRules.Done)
            {
                dyeConfirm = false;
                dyeMessage = string.IsNullOrEmpty(p.Message) ? "Refused" : p.Message;
                dyeMessageOk = false;
                dyeMessageAt = Time.unscaledTime;
                AudioManager.Play("error");
            }
        }

        private void BuildDyeLists()
        {
            if (clothDyes != null) return;
            var all = data.Objects.Values.Where(o => o.IsItem && o.Class == "Dye" && DyeRules.Offered(o.HasTex1 ? o.Tex1 : 0, o.HasTex2 ? o.Tex2 : 0)).ToList();
            clothDyes = all.Where(o => o.HasTex1 && o.Tex1 != 0).OrderBy(o => SolidDye(o) ? 1 : 0).ThenBy(DyeName).ToList();
            accessoryDyes = all.Where(o => o.HasTex2 && o.Tex2 != 0).OrderBy(o => SolidDye(o) ? 1 : 0).ThenBy(DyeName).ToList();
        }

        private static string DyeName(ObjectInfo o) { return !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id; }
        private static int DyeTex(ObjectInfo o) { return o.HasTex1 && o.Tex1 != 0 ? o.Tex1 : o.Tex2; }
        private static bool SolidDye(ObjectInfo o) { return ((DyeTex(o) >> 24) & 0xFF) == 1; }

        private static string DyeShortName(ObjectInfo o)
        {
            string n = DyeName(o);
            foreach (var end in new[] { " Clothing Dye", " Accessory Dye", " Cloth" })
                if (n.EndsWith(end, StringComparison.Ordinal) && n.Length > end.Length) { n = n.Substring(0, n.Length - end.Length); break; }
            foreach (var start in new[] { "Large ", "Small " })
                if (n.StartsWith(start, StringComparison.Ordinal) && n.Length > start.Length) { n = n.Substring(start.Length); break; }
            return n;
        }

        private static int DyeCost(ObjectInfo o, bool fame) { return fame ? DyeRules.FamePrice(DyeTex(o)) : DyeRules.Price(DyeTex(o)); }

        private int ChosenTex(WorldObject me, bool cloth)
        {
            int pick = cloth ? dyeCloth : dyeAccessory;
            if (pick == DyeRules.Keep) return Stat(me, cloth ? StatsType.Texture1 : StatsType.Texture2);
            ObjectInfo o;
            return pick != DyeRules.Plain && data.Objects.TryGetValue(pick, out o) ? DyeTex(o) : 0;
        }

        private ObjectInfo ChosenDye(WorldObject me, bool cloth)
        {
            int pick = cloth ? dyeCloth : dyeAccessory;
            ObjectInfo o;
            if (pick > 0) return data.Objects.TryGetValue(pick, out o) ? o : null;
            if (pick == DyeRules.Plain) return null;
            int tex = Stat(me, cloth ? StatsType.Texture1 : StatsType.Texture2);
            if (tex == 0 || tex == -1) return null;
            var list = cloth ? clothDyes : accessoryDyes;
            return list.Where(d => DyeTex(d) == tex).OrderByDescending(d => ownedDyes.Contains(d.Type)).FirstOrDefault();
        }

        private int ChosenStyle(WorldObject me)
        {
            if (dyeStyle == DyeRules.Keep) return Stat(me, StatsType.ArcaneStyle);
            return dyeStyle > 0 ? dyeStyle : 0;
        }

        private List<ObjectInfo> DyesToBuy(WorldObject me)
        {
            var buy = new List<ObjectInfo>();
            foreach (bool cloth in new[] { true, false })
            {
                int pick = cloth ? dyeCloth : dyeAccessory;
                ObjectInfo o;
                if (pick > 0 && !ownedDyes.Contains(pick) && data.Objects.TryGetValue(pick, out o)) buy.Add(o);
            }
            return buy;
        }

        private int DyesToPay(bool fame)
        {
            int sum = 0;
            ObjectInfo o;
            if (dyeCloth > 0 && dyeClothFame == fame && !ownedDyes.Contains(dyeCloth) && data.Objects.TryGetValue(dyeCloth, out o)) sum += DyeCost(o, fame);
            if (dyeAccessory > 0 && dyeAccessoryFame == fame && !ownedDyes.Contains(dyeAccessory) && data.Objects.TryGetValue(dyeAccessory, out o)) sum += DyeCost(o, fame);
            var st = StyleToBuy();
            if (!fame && st != null) sum += st.Price;
            return sum;
        }

        private Texture DyePicture(ObjectInfo o)
        {
            var sp = sheets.Picture(o);
            if (sp == null) return null;
            sheets.Animate(sp);
            return sp.texture;
        }

        public void DrawDyes(WorldObject me)
        {
            if (!dyesOpen) return;
            if (me == null) { dyesOpen = false; return; }
            BuildDyeLists();
            var e = Event.current;
            SettleDyeSearchFocus();
            KeyboardMouseInput.Dragging = true;
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.identity;
            bool dialog = DyeDialogOpen;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                if (dialog) CloseDyeDialog();
                else if (presetListOpen || presetAsking || styleCategoryOpen) presetListOpen = presetAsking = styleCategoryOpen = false;
                else dyesOpen = false;
                e.Use(); GUI.matrix = saved; return;
            }

            var held = EventType.Ignore;
            if ((presetAsking || presetListOpen || dialog) && (e.type == EventType.MouseDown || e.type == EventType.MouseUp || e.type == EventType.ScrollWheel
                || (dialog && e.type == EventType.KeyDown)))
            {
                held = e.type;
                e.type = EventType.Ignore;
            }
            var r = DyeMenuRect();
            MenuUi.Popup(r, "Customize Character");
            if (MenuUi.Button(new Rect(r.xMax - 22f - 13.7f, r.y + 22f - 15f, 27.33f, 30f), "X", "button_red", 18f)) dyesOpen = false;
            var details = new Rect(r.x + 16.1f, r.y + 49.64f, 220f, 459.76f);
            DrawDyeDetails(me, details);

            var tabs = new Rect(r.x + 241.8f, r.y + 49.8f, 546f, 32f);
            string[] names = { "Arcane Styles", "Cloth", "Accessories" };
            for (int t = 0; t < 3; t++)
                if (MenuUi.Tab(new Rect(tabs.x + t * tabs.width / 3f, tabs.y, tabs.width / 3f, 32f), dyeTab == t, names[t])) { dyeTab = t; dyeScroll = 0f; dyeScrollToWorn = true; }
            var bar = new Rect(tabs.x, r.y + 98.3f - 16f, tabs.width, 32f);
            var grid = new Rect(r.x + 242.46f, r.y + 121.7f, 545f, 387f);
            if (dyeTab == 0) DrawArcaneStyles(me, bar, grid, e);
            else
            {
                DrawStyleFilter(new Rect(bar.x, bar.center.y - 13f, bar.width, 26f), e);
                DrawDyeGrid(me, grid, dyeTab == 1, e);
            }
            if (held != EventType.Ignore && !dialog) e.type = held;
            DrawDyePresets(me, details, e);
            if (held != EventType.Ignore && dialog) e.type = held;
            DrawDyePurchase(me, e);
            if (dyeMessage != "" && Time.unscaledTime - dyeMessageAt < 4f)
                MenuUi.Text(new Rect(r.x, r.yMax + 6f, r.width, 22f), dyeMessage, 16f, dyeMessageOk ? new Color32(0x91, 0xFF, 0x00, 255) : new Color(1f, 0.3f, 0.3f), TextAnchor.MiddleCenter);
            if (e.type == EventType.MouseDown || e.type == EventType.ScrollWheel) e.Use();
            GUI.matrix = saved;
        }

        private void DrawDyeDetails(WorldObject me, Rect p)
        {
            MenuUi.Fill(p, new Color32(0x26, 0x26, 0x28, 255));
            MenuUi.Text(new Rect(p.x + 25f, p.y + 10f, p.width - 50f, 32f), me.Info.ClassName, 30f, Color.white, TextAnchor.MiddleCenter);
            var icon = new Rect(p.center.x - 75f, p.y + 118.2f - 75f, 150f, 150f);
            var sp = CharAnim.PortraitFor(sheets, data, me.Info, Stat(me, StatsType.Skin), ChosenTex(me, true), ChosenTex(me, false));
            var style = ChosenStyleInfo(me);
            StylePicture(icon, sp, style, Color.white);
            float cy = p.y + p.height / 2f;
            DrawStyleSlot(new Rect(p.center.x + 1.28f - 95.3f, cy - 24f, 190.57f, 48f), style, sp);
            DyeChosenSlot(new Rect(p.center.x + 1.28f - 95.3f, cy + 53.7f - 24f, 190.57f, 48f), true);
            DyeChosenSlot(new Rect(p.center.x + 1.28f - 95.3f, cy + 107.4f - 24f, 190.57f, 48f), false);

            var buy = DyesToBuy(me);
            var buyStyle = StyleToBuy();
            bool changed = dyeCloth != DyeRules.Keep || dyeAccessory != DyeRules.Keep || dyeStyle != DyeRules.Keep;
            var foot = new Rect(p.x + 14.7f + 1.28f, p.yMax - 25.9f - 16f, p.width - 29.43f, 32f);
            if (buy.Count == 0 && buyStyle == null)
            {
                if (!changed) MenuUi.Button(foot, "Buy", "button_buy", 18f, false);
                else if (MenuUi.Button(foot, "Apply", "button_primary", 18f, dyesListed)) SendDyes(DyeRules.Owned);
                return;
            }
            int gold = DyesToPay(false), fame = DyesToPay(true);
            bool afford = dyesListed && Stat(me, StatsType.Credits) >= gold && Stat(me, StatsType.CurrentFame) >= fame;
            if (MenuUi.Button(foot, "Buy", "button_buy", 18f, afford)) { dyeConfirm = true; AudioManager.Play("button_click"); }
        }

        private void DyeChosenSlot(Rect r, bool cloth)
        {
            MenuUi.Sliced(r, "attributes_stats_list");
            int pick = cloth ? dyeCloth : dyeAccessory;
            if (pick == DyeRules.Keep) return;
            ObjectInfo o = null;
            if (pick == DyeRules.Plain)
            {
                var removers = cloth ? ClothRemovers : AccessoryRemovers;
                data.Objects.TryGetValue(removers[cloth ? clothRemoverLit : accessoryRemoverLit], out o);
            }
            else data.Objects.TryGetValue(pick, out o);
            var ic = new Rect(r.x + 24f - 22f, r.center.y - 22f, 44f, 44f);
            if (o != null)
            {
                var pic = DyePicture(o);
                if (pic != null) MenuUi.Picture(new Rect(ic.x + 2f, ic.y + 2f, 40f, 40f), pic);
            }
            bool fame = cloth ? dyeClothFame : dyeAccessoryFame;
            bool locked = pick > 0 && o != null && !ownedDyes.Contains(pick);
            string price = locked ? DyeCost(o, fame).ToString() : "";
            float cw = locked ? MenuUi.TextWidth(price, 18f) + 24f : 0f, nx = ic.xMax + 4f;
            string name = o == null ? "" : pick == DyeRules.Plain ? DyeName(o) : DyeShortName(o);
            MenuUi.Text(new Rect(nx, r.y, r.xMax - nx - cw - 4f, r.height), name, 15.7f, Color.white, TextAnchor.MiddleLeft, true);
            if (!locked) return;
            MenuUi.Text(new Rect(r.xMax - cw - 4f, r.y, cw - 20f, r.height), price, 18f, Color.white, TextAnchor.MiddleRight);
            ForgeImage(new Rect(r.xMax - 22f, r.center.y - 8f, 16f, 16f), fame ? "fame_icon" : "gold_icon");
        }

        private void DrawStyleSlot(Rect r, ArcaneStyles.Style style, Sprite sp)
        {
            MenuUi.Sliced(r, "attributes_stats_list");
            if (dyeStyle == DyeRules.Keep) return;
            var picked = dyeStyle > 0 ? data.ArcaneStyles.Find(dyeStyle) : null;
            var ic = new Rect(r.x + 24f - 22f, r.center.y - 22f, 44f, 44f);
            StylePicture(new Rect(ic.x + 4f, ic.y + 4f, 36f, 36f), picked != null ? StyleItemIcon(picked) : RemoverPicture(), picked, Color.white, false);
            bool locked = picked != null && !ownedDyes.Contains(picked.Id);
            string price = locked ? picked.Price.ToString() : "";
            float cw = locked ? MenuUi.TextWidth(price, 18f) + 24f : 0f, nx = ic.xMax + 4f;
            MenuUi.Text(new Rect(nx, r.y, r.xMax - nx - cw - 4f, r.height), picked != null ? picked.Name : "Arcane Style Remover", 13.5f, Color.white, TextAnchor.MiddleLeft, true);
            if (!locked) return;
            MenuUi.Text(new Rect(r.xMax - cw - 4f, r.y, cw - 20f, r.height), price, 18f, Color.white, TextAnchor.MiddleRight);
            ForgeImage(new Rect(r.xMax - 22f, r.center.y - 8f, 16f, 16f), "gold_icon");
        }

        private void SendDyes(byte buy)
        {
            SendCustomize(new CustomizeRequestPacket
            {
                Mode = DyeRules.Apply, ClothType = dyeCloth, AccessoryType = dyeAccessory, StyleType = dyeStyle, Buy = buy,
                FameSlots = (byte)((dyeClothFame ? DyeRules.FameCloth : 0) | (dyeAccessoryFame ? DyeRules.FameAccessory : 0))
            });
            AudioManager.Play("button_click");
        }

        private struct DyeCell
        {
            public ObjectInfo Item;
            public bool Fame;
            public int Remover;
            public int Type { get { return Remover > 0 ? DyeRules.Plain : Item.Type; } }
        }

        private List<DyeCell> dyeCells;
        private string dyeCellsKey;

        private List<DyeCell> DyeCells(bool cloth)
        {
            string q = (dyeSearch ?? "").Trim();
            string key = (cloth ? "c" : "a") + q;
            if (dyeCells != null && dyeCellsKey == key) return dyeCells;
            Func<string, bool> match = n => q == "" || n.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
            var cells = new List<DyeCell>();
            var list = cloth ? clothDyes : accessoryDyes;
            foreach (var o in list) if (!SolidDye(o) && match(DyeShortName(o))) cells.Add(new DyeCell { Item = o });
            var removers = cloth ? ClothRemovers : AccessoryRemovers;
            for (int i = 0; i < removers.Length; i++)
            {
                ObjectInfo o;
                if (data.Objects.TryGetValue(removers[i], out o) && match(DyeName(o))) cells.Add(new DyeCell { Item = o, Remover = i + 1 });
            }
            foreach (var o in list)
            {
                if (!SolidDye(o) || !match(DyeShortName(o))) continue;
                cells.Add(new DyeCell { Item = o });
                if (DyeRules.FamePrice(DyeTex(o)) > 0) cells.Add(new DyeCell { Item = o, Fame = true });
            }
            dyeCells = cells;
            dyeCellsKey = key;
            return cells;
        }

        private bool DyeCellChosen(DyeCell c, bool cloth, ObjectInfo worn)
        {
            int pick = cloth ? dyeCloth : dyeAccessory;
            if (c.Remover > 0) return pick == DyeRules.Plain && (cloth ? clothRemoverLit : accessoryRemoverLit) == c.Remover - 1;
            if (pick == c.Item.Type) return (cloth ? dyeClothFame : dyeAccessoryFame) == c.Fame;
            return pick == DyeRules.Keep && !c.Fame && c.Item == worn;
        }

        private void DrawDyeGrid(WorldObject me, Rect area, bool cloth, Event e)
        {
            MenuUi.Fill(area, StyleGridBack);
            if (!dyesListed) { MenuUi.Loader(new Rect(area.center.x - 16f, area.center.y - 16f, 32f, 32f)); return; }
            var cells = DyeCells(cloth);
            var view = DyeView(area);
            int count = cells.Count;
            float most = Mathf.Max(0f, Mathf.Ceil(count / (float)StyleColumns) * StyleCell - view.height);
            if (e.type == EventType.ScrollWheel && area.Contains(MenuUi.Mouse)) dyeScroll = Mathf.Clamp(dyeScroll + e.delta.y * 30f, 0f, most);
            dyeScroll = Mathf.Clamp(dyeScroll, 0f, most);
            var worn = (cloth ? dyeCloth : dyeAccessory) == DyeRules.Keep ? ChosenDye(me, cloth) : null;
            if (dyeScrollToWorn && e.type == EventType.Repaint)
            {
                dyeScrollToWorn = false;
                int at = cells.FindIndex(c => DyeCellChosen(c, cloth, worn));
                dyeScroll = at < 0 ? 0f : Mathf.Clamp((at / StyleColumns) * StyleCell - StyleCell, 0f, most);
            }
            int under = -1;
            if (MenuUi.Over(view))
            {
                var m = MenuUi.Mouse;
                float lx = m.x - view.x, ly = m.y - view.y + dyeScroll;
                int col = Mathf.FloorToInt(lx / StyleCell), row = Mathf.FloorToInt(ly / StyleCell);
                if (col >= 0 && col < StyleColumns && row * StyleColumns + col < count) under = row * StyleColumns + col;
            }
            if (under >= 0 && MenuUi.Clicked(view))
            {
                var c = cells[under];
                if (c.Remover > 0) { if (cloth) clothRemoverLit = c.Remover - 1; else accessoryRemoverLit = c.Remover - 1; }
                SetDyeChoice(cloth, c.Type, c.Fame);
            }
            GUI.BeginGroup(MenuUi.Px(view));
            for (int i = 0; i < count; i++)
            {
                var c = new Rect(view.x + (i % StyleColumns) * StyleCell, view.y + (i / StyleColumns) * StyleCell - dyeScroll, StyleCell, StyleCell);
                if (c.yMax < view.y || c.y > view.yMax) continue;
                var d = new Rect(c.x - view.x, c.y - view.y, StyleCell, StyleCell);
                var cell = cells[i];
                if (DyeCellChosen(cell, cloth, worn)) StylePickedSquare(d, new Rect(0f, 0f, view.width, view.height));
                else if (cell.Remover == 0 && !SolidDye(cell.Item)) MenuUi.Fill(new Rect(d.center.x - 17f, d.center.y - 17f, 34f, 34f), DyeClothBack);
                var pic = DyePicture(cell.Item);
                if (pic != null) MenuUi.Picture(new Rect(d.center.x - StyleIcon / 2f, d.center.y - StyleIcon / 2f, StyleIcon, StyleIcon), pic);
            }
            GUI.EndGroup();
            if (count == 0)
                MenuUi.Text(new Rect(view.x, view.y + StyleCell, view.width, 30f), "No results for \"" + (dyeSearch ?? "").Trim() + "\"", 16f, MenuUi.Grey, TextAnchor.MiddleCenter);
            if (most > 0f) dyeScroll = DrawPetScrollbar("dyes.dyeScroll.481", new Rect(area.xMax - 6f, area.y + 4f, 4.3f, area.height - 8f), dyeScroll, most, view.height);
            if (under >= 0)
            {
                var h = cells[under];
                if (h.Remover > 0) DyeTooltip(DyeName(h.Item), 0, false);
                else DyeTooltip(DyeShortName(h.Item), ownedDyes.Contains(h.Item.Type) ? 0 : DyeCost(h.Item, h.Fame), h.Fame);
            }
        }

        private static Rect DyeView(Rect area) { return new Rect(area.x + 4.2f, area.y + 0.5f, StyleColumns * StyleCell, area.height - 1f); }

        private static void DyeTooltip(string name, int price, bool fame)
        {
            const float pad = 15.6f, band = 30.6f, size = 17f;
            float w = MenuUi.TextWidth(name, size) + 2f * pad, h = price > 0 ? 2f * band : band;
            var m = MenuUi.Mouse;
            var box = new Rect(Mathf.Min(m.x + 8f, MenuUi.W - w - 4f), Mathf.Min(m.y + 10f, MenuUi.H - h - 4f), w, h);
            MenuUi.Fill(new Rect(box.x - 1.5f, box.y - 1.5f, box.width + 3f, box.height + 3f), StyleTipEdge);
            MenuUi.Fill(box, StyleTipTitle);
            MenuUi.Text(new Rect(box.x + pad, box.y, w - 2f * pad, band), name, size, Color.white);
            if (price <= 0) return;
            var low = new Rect(box.x, box.y + band, w, band);
            MenuUi.Fill(low, StyleGridBack);
            string p = price.ToString();
            float tw = MenuUi.TextWidth(p, 16f);
            MenuUi.Text(new Rect(low.x + pad, low.y, tw, band), p, 16f, StyleTipPrice);
            ForgeImage(new Rect(low.x + pad + tw + 4f, low.center.y - 6.5f, 13f, 13f), fame ? "fame_icon" : "gold_icon");
        }

        private bool dyeSearchUnfocus;

        private void SettleDyeSearchFocus()
        {
            if (GUI.GetNameOfFocusedControl() != "dyeSearch") { dyeSearchUnfocus = false; return; }
            if (dyeSearchUnfocus) { GUIUtility.keyboardControl = 0; dyeSearchUnfocus = false; return; }
            var editor = GUIUtility.QueryStateObject(typeof(TextEditor), GUIUtility.keyboardControl) as TextEditor;
            int n = (dyeSearch ?? "").Length;
            if (editor == null || (editor.cursorIndex <= n && editor.selectIndex <= n)) return;
            editor.text = dyeSearch ?? "";
            editor.cursorIndex = Mathf.Min(editor.cursorIndex, n);
            editor.selectIndex = Mathf.Min(editor.selectIndex, n);
        }

        private void SetDyeChoice(bool cloth, int type, bool fame)
        {
            if (cloth) { dyeCloth = type; dyeClothFame = fame; }
            else { dyeAccessory = type; dyeAccessoryFame = fame; }
            presetChosen = 0;
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
