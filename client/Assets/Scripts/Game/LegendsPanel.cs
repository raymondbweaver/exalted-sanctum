using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class LegendsPanel
    {
        public bool Open { get; private set; }
        public Action<int, Vector2, float, float> ItemTooltip;
        private int hoverItem = -1;
        private string hoverEmpty;
        private bool hoverAllowed;
        private readonly GameData data;
        private readonly SheetLibrary sheets;
        private readonly Action<Action> dispatch;
        private readonly Dictionary<string, List<LegendInfo>> cache = new Dictionary<string, List<LegendInfo>>();
        private static readonly string[] Keys = { "week", "month", "all" }, Labels = { "Week", "Month", "All Time" };
        private string host, error = "";
        private int port, accountId, tab, generation;
        private bool loading, centerOwn;
        private Vector2 scroll, detailScroll;
        private LegendInfo selected;
        private FameDetails details;
        private Font font;

        public LegendsPanel(GameData data, SheetLibrary sheets, Action<Action> dispatch) { this.data = data; this.sheets = sheets; this.dispatch = dispatch; }
        public void Show(string server, int apiPort, int ownAccount)
        {
            host = server; port = apiPort; accountId = ownAccount; tab = 0; selected = null; cache.Clear(); Open = true; Load();
        }
        public void Close() { Open = false; generation++; selected = null; }
        private void Load()
        {
            int request = ++generation; string key = Keys[tab]; selected = null; error = ""; scroll = Vector2.zero; centerOwn = true;
            loading = true;
            var server = host; int apiPort = port, own = accountId;
            Task.Run(() =>
            {
                List<LegendInfo> rows = null; string failure = "";
                try { rows = new AccountApi(server, apiPort).GetLegends(key, own); } catch (Exception ex) { failure = ex.Message; }
                dispatch(() => { if (!Open || request != generation) return; loading = false; error = failure; if (rows != null) cache[key] = rows; });
            });
        }
        private void Select(LegendInfo row)
        {
            int request = ++generation; selected = row; view.Expanded = false; view.Scroll = Vector2.zero; details = null; loading = true; error = ""; detailScroll = Vector2.zero;
            var server = host; int apiPort = port;
            Task.Run(() =>
            {
                FameDetails result = null; string failure = "";
                try { result = new AccountApi(server, apiPort).GetFame(row.AccountId, row.CharId); } catch (Exception ex) { failure = ex.Message; }
                dispatch(() => { if (!Open || request != generation) return; loading = false; details = result; error = failure; });
            });
        }
        private GUIStyle Style(int size, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (font == null) font = UiText.GetFont(UiText.ChronoFont);
            return new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = align, clipping = TextClipping.Clip, wordWrap = false };
        }
        private static void Fill(Rect rect, Color color) { var old = GUI.color; GUI.color = color; GuiBatch.DrawTexture(HudArt.Snap(rect), Texture2D.whiteTexture); GUI.color = old; }
        private void Text(Rect rect, string text, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft) { UiText.Flat(rect, text, Style(size, align), color); }
        private void Portrait(Rect rect, LegendInfo row)
        {
            ObjectInfo info; data.Objects.TryGetValue(row.ObjectType, out info);
            var sprite = CharAnim.PortraitFor(sheets, data, info, row.Skin, row.Tex1, row.Tex2);
            if (sprite != null) GuiBatch.DrawTexture(rect, sprite.texture, ScaleMode.ScaleToFit);
        }
        private string ClassName(LegendInfo row) { ObjectInfo info; return data.Objects.TryGetValue(row.ObjectType, out info) ? info.Id : "Unknown class"; }
        private void Gear(Rect rect, LegendInfo row)
        {
            ObjectInfo character; data.Objects.TryGetValue(row.ObjectType, out character);
            float size = rect.height;
            for (int i = 0; i < 4; i++)
            {
                var slot = new Rect(rect.x + i * size, rect.y, size, size);
                Fill(slot, new Color32(145, 145, 145, 255)); Fill(new Rect(slot.x + 1.5f, slot.y + 1.5f, size - 3, size - 3), new Color32(89, 89, 89, 255));
                int type = i < row.Equipment.Length ? row.Equipment[i] : -1;
                ObjectInfo item; bool occupied = type > 0 && type != 0xffff && data.Objects.TryGetValue(type, out item);
                if (occupied)
                {
                    data.Objects.TryGetValue(type, out item);
                    var sprite = sheets.Picture(item); sheets.Animate(sprite); if (sprite != null) { var pic = new Rect(slot.x + 3, slot.y + 3, size - 6, size - 6); ItemOutline.Fit(pic, sprite.texture); GuiBatch.DrawTexture(pic, sprite.texture, ScaleMode.ScaleToFit); }
                    UiText.Draw(new Rect(slot.x + 2, slot.yMax - 20, size - 5, 20), Sidebar.TierBadge(item), UiText.SlotTier, Sidebar.TierColor(item), 20f);
                }
                else EquipmentSlots.DrawEmpty(slot, EquipmentSlots.Kind(character, i), sheets);
                if (hoverAllowed && slot.Contains(Event.current.mousePosition))
                {
                    if (occupied) hoverItem = type;
                    else hoverEmpty = EquipmentSlots.EmptyLabel(EquipmentSlots.Kind(character, i));
                }
            }
        }
        public void Draw(float screenWidth, float screenHeight)
        {
            hoverItem = -1; hoverEmpty = null;
            float k = UnityEngine.Screen.height / DeathUi.CanvasH, width = UnityEngine.Screen.width / k, height = DeathUi.CanvasH;
            var matrix = GUI.matrix; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var mouse = new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / k;
            if (selected != null) DrawDetails(width, mouse);
            else
            {
                Fill(new Rect(0, 0, width, height), new Color(0.07f, 0.07f, 0.08f, 0.97f));
                Text(new Rect(80, 41 - 17, width - 300, 34), "Legends", 40, Color.white);
                if (DeathUi.Button(new Rect(width - 130 - 50, 41 - 17, 100, 34), "Close", "button_red", mouse)) Close();
            }
            if (selected == null)
            {
                float left = 80f, right = width - 80f, top = 60f, bottom = 550f;
                for (int i = 0; i < 3; i++)
                {
                    var r = new Rect(left + i * 157f, top, 157f, 32f);
                    DeathUi.Sliced(r, i == tab ? "tab_on" : "tab_off", Color.white);
                    Text(r, Labels[i], 18, i == tab ? Color.white : new Color(0.75f, 0.75f, 0.75f), TextAnchor.MiddleCenter);
                    if (r.Contains(mouse) && Event.current.type == EventType.MouseDown && Event.current.button == 0) { tab = i; Load(); Event.current.Use(); }
                }
                var viewport = new Rect(left, top + 32f + 8f, right - left, bottom - top - 40f);
                hoverAllowed = viewport.Contains(mouse);
                if (loading) Text(viewport, "Loading...", 18, Color.white, TextAnchor.UpperCenter);
                else if (error.Length > 0) { var style = Style(15); style.wordWrap = true; TmpGui.Label(viewport, "Could not load Legends. " + error + "\nClick a tab to try again.", style); }
                else
                {
                    List<LegendInfo> rows;
                    const float rowH = 48f, pitch = 52f;
                    if (cache.TryGetValue(Keys[tab], out rows) && rows.Count > 0)
                    {
                        if (centerOwn) { int own = rows.FindIndex(r => r.AccountId == accountId); if (own >= 0) scroll.y = Mathf.Clamp(own * pitch - viewport.height / 2 + rowH / 2, 0, Mathf.Max(0, rows.Count * pitch - viewport.height)); centerOwn = false; }
                        GuiBatch.Flush();
                        scroll = GUI.BeginScrollView(viewport, scroll, new Rect(0, 0, viewport.width - 20, rows.Count * pitch));
                        for (int i = 0; i < rows.Count; i++)
                        {
                            var row = rows[i]; var rect = new Rect(0, i * pitch, viewport.width - 22, rowH); bool own = row.AccountId == accountId;
                            DeathUi.Sliced(rect, "attributes_stats_list_dynamic", own ? new Color(0.3f, 0.27f, 0.17f) : new Color(0.17f, 0.17f, 0.18f));
                            var gear = new Rect(rect.width - 166 - 188, rect.y + 0.5f, 188, 47);
                            if (GUI.Button(rect, GUIContent.none, GUIStyle.none) && !gear.Contains(Event.current.mousePosition)) Select(row);
                            Color color = own || row.Rank == 1 ? new Color32(252, 200, 0, 255) : Color.white;
                            Text(new Rect(rect.x + 5, rect.y, 44, rowH), row.Rank < 0 ? "-" : row.Rank.ToString(), 32, color, TextAnchor.MiddleLeft);
                            Portrait(new Rect(rect.x + 48, rect.y, 48, 48), row);
                            Text(new Rect(rect.x + 100, rect.y, rect.width - 345, rowH), row.Name, 32, color);
                            Gear(gear, row);
                            Text(new Rect(rect.width - 45 - 150 - 4, rect.y, 150, rowH), row.TotalFame.ToString(), 32, DeathUi.Fame, TextAnchor.MiddleRight);
                            DeathUi.Draw(new Rect(rect.width - 49, rect.y, 48, 48), "fame_icon", Color.white);
                        }
                        GUI.EndScrollView();
                    }
                    else Text(viewport, "No Legends Yet!", 20, new Color(0.75f, 0.75f, 0.75f), TextAnchor.MiddleCenter);
                }
            }
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape) { Back(); Event.current.Use(); }
            if (hoverItem > 0 && ItemTooltip != null) ItemTooltip(hoverItem, mouse, width, height);
            else if (hoverEmpty != null)
            {
                var style = Style(14); float w = TmpGui.CalcSize(style, hoverEmpty).x + 24;
                var tip = new Rect(Mathf.Clamp(mouse.x - w - 10, 2, width - w - 2), Mathf.Clamp(mouse.y - 18, 2, height - 38), w, 36);
                Fill(tip, Color.gray); Fill(new Rect(tip.x + 2, tip.y + 2, tip.width - 4, tip.height - 4), new Color32(30,30,30,255));
                Text(new Rect(tip.x + 10, tip.y, tip.width - 20, tip.height), hoverEmpty, 14, Color.white);
            }
            GUI.matrix = matrix;
        }
        private void Back() { if (selected != null) { selected = null; generation++; loading = false; error = ""; } else Close(); }
        private readonly DeathUi.View view = new DeathUi.View();
        private void DrawDetails(float width, Vector2 mouse)
        {
            var row = selected;
            Fill(new Rect(0, 0, width, DeathUi.CanvasH), new Color(0.04f, 0.02f, 0.02f, 0.97f));
            view.Title = "Dead!";
            view.Killed = row.DeathTime > 0 ? DeathUi.KilledLine(DateTimeOffset.FromUnixTimeSeconds(row.DeathTime).LocalDateTime, row.Killer) : "killed by " + row.Killer;
            view.Info = row.Name + ", " + (row.Level > 0 ? "Level " + row.Level : "Level unknown") + " " + ClassName(row);
            view.Details = details; view.Loading = loading; view.Total = details != null ? details.TotalFame : row.TotalFame;
            DeathUi.DrawBody(view, width, true, new[] { 1f, 1f, 1f, 1f }, view.Total, mouse, (r, a) => Portrait(r, row));
            float by = 514f;
            if (error.Length > 0) Text(new Rect(0, by - 60, width, 24), "Could not load details. " + error, 14, new Color(1f, 0.5f, 0.5f), TextAnchor.MiddleCenter);
            if (DeathUi.Button(new Rect(width / 2f - 93, by - 15, 186, 30), "Close", "button_red", mouse)) Back();
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
