using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class Minimap
    {
        private const float Size = 200f;
        private readonly WorldView world;
        private readonly Texture2D arrow, dot;
        private const int MinView = 25;
        private const float ZoomOutMult = 2f, ZoomInMult = 0.5f;
        private int view = MinView, maxView = MinView;
        private int builtForW = -1, builtForH = -1;
        private readonly System.Collections.Generic.List<WorldObject> far = new System.Collections.Generic.List<WorldObject>();
        private int farFrame = -1;

        public Minimap(WorldView world)
        {
            this.world = world;
            string[] rows =
            {
                "      ##      ", "      ##      ", "     ####     ", "     ####     ", "    ######    ", "    ######    ",
                "   ###  ###   ", "   ##    ##   ", "      ##      ", "     ####     ", "    ######    ", "   ###  ###   ",
                "  ###    ###  ", "  ###    ###  ", "   ###  ###   ", "    ######    ", "     ####     ", "      ##      "
            };
            const int w = 14, h = 40, top = 7;
            arrow = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int r = y - top;
                    bool on = r >= 0 && r < rows.Length && rows[r][x] == '#';
                    arrow.SetPixel(x, h - 1 - y, on ? Color.white : new Color(1, 1, 1, 0));
                }
            arrow.Apply();
            GuiAtlas.Allow(arrow);
            dot = Texture2D.whiteTexture;
        }

        private void BuildScales()
        {
            builtForW = world.MapW; builtForH = world.MapH;
            maxView = Mathf.Max(MinView, Mathf.Max(world.MapW, world.MapH) * 150 / 256);
            view = MinView;
        }

        public void HandleWheel()
        {
            ApplyWheel(Input.mouseScrollDelta.y);
        }

        private int wheelFrame = -1;

        private void ApplyWheel(float wheel)
        {
            if (wheel == 0f || WheelBlocked || wheelFrame == Time.frameCount) return;
            wheelFrame = Time.frameCount;
            if (wheel > 0f) ZoomIn(); else ZoomOut();
        }

        public void ZoomIn() { Zoom(ZoomInMult); }
        public void ZoomOut() { Zoom(ZoomOutMult); }
        private void Zoom(float mult) { view = Mathf.Clamp((int)(view * mult), MinView, maxView); }

        public System.Action<WorldObject> TeleportTo;
        public System.Action<Rect, WorldObject> DrawPortrait;
        public bool AllowTeleport;
        private readonly System.Collections.Generic.List<WorldObject> hoverList = new System.Collections.Generic.List<WorldObject>();
        private readonly System.Collections.Generic.List<WorldObject> hits = new System.Collections.Generic.List<WorldObject>();
        private Vector2 hoverAnchor;
        private bool groupOpen;
        private Rect tipBox, menuBox;
        private float teleportReadyAt;
        public const float TeleportCooldown = 10f;
        public System.Action<WorldObject> OpenPlayerMenu;
        private WorldObject beaconHit, hoverBeacon;
        private bool beaconOpen;
        private bool pinned;
        public int BeaconIconsDrawn { get; private set; }
        public bool WheelBlocked;
        public System.Func<int> QuestId;
        public Vector2 QuestDrawnAt { get; private set; }

        public float TeleportWait { get { return teleportReadyAt - Time.time; } }
        public void TeleportUsed() { teleportReadyAt = Time.time + TeleportCooldown; }

        private const float EnemyDot = 5f;
        private Vector2 Dot(WorldObject o, Color c, Rect panel, float cx, float cy, float s, bool square)
        {
            float px = panel.center.x + (o.MapPosition.x - cx) * s, py = panel.center.y + (o.MapPosition.y - cy) * s;
            float m = FrameEdge + (square ? EnemyDot / 2f : 2.75f);
            float hw = panel.width / 2f - m, hh = panel.height / 2f - m;
            if (Mathf.Abs(px - panel.center.x) > hw || Mathf.Abs(py - panel.center.y) > hh)
            {
                float dx = px - panel.center.x, dy = py - panel.center.y;
                float k = Mathf.Min(hw / Mathf.Max(0.001f, Mathf.Abs(dx)), hh / Mathf.Max(0.001f, Mathf.Abs(dy)));
                px = panel.center.x + dx * k; py = panel.center.y + dy * k;
            }
            if (square) { GUI.color = c; GuiBatch.DrawTexture(new Rect(px - EnemyDot / 2f, py - EnemyDot / 2f, EnemyDot, EnemyDot), dot); }
            else ExaltUi.Diamond(new Rect(px - 2.75f, py - 2.75f, 5.5f, 5.5f), c);
            return new Vector2(px, py);
        }

        internal static float IconScale(string piece)
        {
            float pixelsToUnits = piece.EndsWith("Lock") ? 4f : piece == "Circus" ? 3.5f : 8f;
            return 4f / pixelsToUnits;
        }
        private const float FrameEdge = 2f;

        internal static bool KeptOnEdge(string piece) { return piece == "Beacon" || piece.StartsWith("Ghost", System.StringComparison.Ordinal); }
        public int EdgeIconsDrawn { get; private set; }

        private bool DrawIcon(WorldObject o, Rect panel, float cx, float cy, float s)
        {
            Vector2 at;
            return DrawIcon(o, panel, cx, cy, s, out at);
        }

        public static bool BeaconUnlocked(WorldObject o)
        {
            int v;
            return o.Stats.TryGetValue(StatsType.BeaconUnlocked, out v) && v == 1;
        }

        private bool DrawIcon(WorldObject o, Rect panel, float cx, float cy, float s, out Vector2 at, bool keepInView = false)
        {
            at = Vector2.zero;
            var tex = ExaltUi.Tex(o.Info.MiniIcon);
            if (tex == null) return false;
            float scale = IconScale(o.Info.MiniIcon), w = tex.width * scale, h = tex.height * scale;
            float px = panel.center.x + (o.MapPosition.x - cx) * s, py = panel.center.y + (o.MapPosition.y - cy) * s;
            float hw = panel.width / 2f - w / 2f - FrameEdge, hh = panel.height / 2f - h / 2f - FrameEdge;
            bool outside = Mathf.Abs(px - panel.center.x) > hw || Mathf.Abs(py - panel.center.y) > hh;
            if (outside)
            {
                if (!KeptOnEdge(o.Info.MiniIcon) && !keepInView && !o.Info.Encounter) return true;
                EdgeIconsDrawn++;
                float dx = px - panel.center.x, dy = py - panel.center.y;
                float k = Mathf.Min(hw / Mathf.Max(0.001f, Mathf.Abs(dx)), hh / Mathf.Max(0.001f, Mathf.Abs(dy)));
                px = panel.center.x + dx * k; py = panel.center.y + dy * k;
            }
            Color tint = o.Info.HasMiniIconColor ? (Color)o.Info.MiniIconColor : Color.white;
            var old = GUI.color; GUI.color = tint;
            GuiBatch.DrawTexture(new Rect(px - w / 2f, py - h / 2f, w, h), tex);
            GUI.color = old;
            at = new Vector2(px, py);
            return true;
        }

        private static string Describe(WorldObject o)
        {
            int level; o.Stats.TryGetValue(StatsType.Level, out level);
            string cls = o.Info != null ? o.Info.Id : "";
            return cls + (level > 0 ? " " + level : "");
        }

        private const float PanelPad = 4f, ContentW = 200f, ButtonH = 36f, InstructionH = 30f, RowH = 32f, ListTop = 8f, ListBottom = 4f, RowGap = 4f, MoreH = 20f;
        private static readonly Color32 TipDark = new Color32(0x1F, 0x1F, 0x21, 255), TipSection = new Color32(0x2A, 0x2A, 0x2C, 255),
            TipHot = new Color32(0x7B, 0x7B, 0x7C, 255), TipGrey = new Color32(0x99, 0x99, 0x99, 255), TipRed = new Color32(0xFF, 0x38, 0x38, 255);

        private float TipListH(int rows, int hidden)
        {
            return ListTop + rows * RowH + Mathf.Max(0, rows - 1) * RowGap + ListBottom + (hidden > 0 ? MoreH : 0f);
        }

        private Rect TipPlace(float height, Rect old, bool keepAt)
        {
            float w = ContentW + PanelPad + 4f;
            float x = keepAt ? old.x : Mathf.Clamp(hoverAnchor.x + 10f, -(UnityEngine.Screen.width - Sidebar.PixelWidth) / Mathf.Max(0.01f, Sidebar.Scale) + 8f, 198f - w + 6f);
            float y = keepAt ? old.y : Mathf.Clamp(hoverAnchor.y + 10f, 4f, 330f);
            return new Rect(x, y, w, height);
        }

        private static void TipFrame(Rect box)
        {
            HudArt.Sliced(new Rect(box.x - 9f, box.y - 6f, box.width + 19f, box.height + 19f), "tooltip_shadow");
            HudArt.Sliced(new Rect(box.x - 5f, box.y - 5f, box.width + 10f, box.height + 10f), "tooltip_normal");
        }

        private void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c; GuiBatch.DrawTexture(r, dot);
            GUI.color = old;
        }

        private bool DrawTeleportButton(Rect r, Vector2 mouse, Event e)
        {
            float wait = teleportReadyAt - Time.time;
            bool ready = wait <= 0f, over = r.Contains(mouse) && ready;
            Fill(r, over ? TipHot : TipDark);
            if (!ready) Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(wait / TeleportCooldown), r.height), new Color32(0xDB, 0x27, 0x00, 0x80));
            HudArt.Draw(new Rect(r.x + 22f - 16f, r.center.y - 16f, 32f, 32f), "icon_teleport");
            HudArt.Text(new Rect(r.x + 40f, r.y + 5f, 120f, 26f), "Teleport", 26f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            if (!ready) HudArt.Text(new Rect(r.xMax - 129f, r.y + 5f, 120f, 26f), Mathf.CeilToInt(wait) + "s", 20f, TipRed, TextAnchor.MiddleRight, HudArt.Look.Plain);
            return over && e.type == EventType.MouseDown && e.button == 0;
        }

        private void DrawInstruction(Rect r)
        {
            Fill(r, TipDark);
            HudArt.Draw(new Rect(r.x + 22f - 10f, r.center.y - 10f, 20f, 20f), "icon_open", new Color32(0x8D, 0x8D, 0x8D, 255));
            float mw = 22f * 13f / 16f;
            HudArt.Draw(new Rect(r.x + 36f, r.center.y - 11f, mw, 22f), "mouse_input");
            HudArt.Text(new Rect(r.x + 36f + mw + 4f, r.y, 130f, r.height), "to open menu", 16f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
        }

        private void DrawRows(Rect list, int hidden)
        {
            Fill(list, TipSection);
            var grey = new Color32(0xB3, 0xB3, 0xB3, 255);
            int n = Mathf.Min(hoverList.Count, 8);
            for (int i = 0; i < n; i++)
            {
                var row = new Rect(list.x, list.y + ListTop + i * (RowH + RowGap), list.width, RowH);
                if (DrawPortrait != null) DrawPortrait(new Rect(row.x + 6, row.y + 3, 26, 26), hoverList[i]);
                string name = hoverList[i].Name;
                float nameW = HudArt.Width(name, 16f);
                HudArt.Text(new Rect(row.x + 38, row.y, nameW + 4, RowH), name, 16f, grey, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
                HudArt.Text(new Rect(row.x + 42 + nameW, row.y, row.width - 44 - nameW, RowH), "(" + Describe(hoverList[i]) + ")", 14f, new Color(0.62f, 0.62f, 0.62f), TextAnchor.MiddleLeft, HudArt.Look.Shadows);
            }
            if (hidden > 0) HudArt.Text(new Rect(list.x + 12f, list.yMax - MoreH, list.width - 12f, MoreH), "+" + hidden + " more players", 16f, TipGrey, TextAnchor.MiddleLeft, HudArt.Look.Plain);
        }

        public void DrawHoverList(GUIStyle text, Event e)
        {
            var mouse = Sidebar.LocalMouse;
            if (DrawBeaconMenu(text, e, mouse)) return;
            int shown = Mathf.Min(hoverList.Count, 8), hidden = hoverList.Count - shown;
            if (groupOpen)
            {
                bool tp = AllowTeleport;
                float listH = TipListH(shown, hidden);
                menuBox = TipPlace(2f + (tp ? ButtonH : 0f) + listH + 2f, tipBox, true);
                var content = new Rect(menuBox.x + PanelPad, menuBox.y + 2f, ContentW, 0f);
                float y = content.y;
                bool teleported = false;
                if (tp)
                {
                    var button = new Rect(content.x, y, ContentW, ButtonH);
                    if (DrawTeleportButton(button, mouse, e))
                    {
                        if (hoverList.Count > 0 && TeleportTo != null) TeleportTo(hoverList[0]);
                        TeleportUsed();
                        teleported = true;
                    }
                    y += ButtonH;
                }
                var list = new Rect(content.x, y, ContentW, listH);
                if (!teleported) DrawRows(list, hidden);
                TipFrame(menuBox);
                if (teleported) { groupOpen = false; hoverList.Clear(); e.Use(); return; }
                int rowAt = Mathf.FloorToInt((mouse.y - list.y - ListTop) / (RowH + RowGap));
                if (e.type == EventType.MouseDown && e.button == 0 && list.Contains(mouse) && rowAt >= 0 && rowAt < shown && OpenPlayerMenu != null)
                {
                    var chosen = hoverList[rowAt];
                    groupOpen = false; hoverList.Clear();
                    OpenPlayerMenu(chosen);
                    e.Use();
                    return;
                }
                if (e.type == EventType.MouseDown && !menuBox.Contains(mouse)) groupOpen = false;
                return;
            }
            if (hoverList.Count == 0) return;

            if (e.type == EventType.MouseDown && e.button == 0 && hits.Count > 0)
            {
                groupOpen = true;
                e.Use();
                return;
            }
            float lh = TipListH(shown, hidden);
            tipBox = TipPlace(2f + lh + InstructionH + 2f, tipBox, false);
            var at = new Rect(tipBox.x + PanelPad, tipBox.y + 2f, ContentW, lh);
            DrawRows(at, hidden);
            DrawInstruction(new Rect(at.x, at.yMax, ContentW, InstructionH));
            TipFrame(tipBox);
        }

        private bool DrawBeaconMenu(GUIStyle text, Event e, Vector2 mouse)
        {
            const float nameH = ListTop + RowH + ListBottom;
            if (beaconOpen && hoverBeacon != null)
            {
                menuBox = TipPlace(2f + ButtonH + nameH + 2f, tipBox, true);
                var button = new Rect(menuBox.x + PanelPad, menuBox.y + 2f, ContentW, ButtonH);
                bool pressed = DrawTeleportButton(button, mouse, e);
                var name = new Rect(button.x, button.yMax, ContentW, nameH);
                Fill(name, TipSection);
                HudArt.Text(new Rect(name.x, name.y + ListTop, name.width, RowH), BeaconName(hoverBeacon), 16f, new Color32(0xB3, 0xB3, 0xB3, 255), TextAnchor.MiddleCenter, HudArt.Look.Shadows);
                TipFrame(menuBox);
                if (pressed)
                {
                    if (TeleportTo != null) TeleportTo(hoverBeacon);
                    Hud.JourneyDone(Hud.Journey.UseBeacon);
                    TeleportUsed();
                    beaconOpen = false; hoverBeacon = null;
                    e.Use();
                    return true;
                }
                if (e.type == EventType.MouseDown && !menuBox.Contains(mouse)) { beaconOpen = false; hoverBeacon = null; }
                return true;
            }
            if (hoverList.Count > 0 || groupOpen || hoverBeacon == null) return false;
            if (e.type == EventType.MouseDown && e.button == 0 && beaconHit != null)
            {
                beaconOpen = true;
                e.Use();
                return true;
            }
            tipBox = TipPlace(2f + nameH + InstructionH + 2f, tipBox, false);
            var at = new Rect(tipBox.x + PanelPad, tipBox.y + 2f, ContentW, nameH);
            Fill(at, TipSection);
            HudArt.Text(new Rect(at.x, at.y + ListTop, at.width, RowH), BeaconName(hoverBeacon), 16f, new Color32(0xB3, 0xB3, 0xB3, 255), TextAnchor.MiddleCenter, HudArt.Look.Shadows);
            DrawInstruction(new Rect(at.x, at.yMax, ContentW, InstructionH));
            TipFrame(tipBox);
            return true;
        }

        private static string BeaconName(WorldObject o)
        {
            return o.Info.DisplayId.Length > 0 ? o.Info.DisplayId : o.Info.Id;
        }

        public static bool IsWall(ObjectInfo i) { return i != null && (i.IsWall || (i.BlocksMove && i.Static)); }

        public void Draw(WorldObject me, Vector2 myPos, Rect panel)
        {
            if (world.MiniTex == null || world.MapW <= 0 || me == null) return;
            if (builtForW != world.MapW || builtForH != world.MapH) BuildScales();
            if (Event.current.type == EventType.ScrollWheel) ApplyWheel(-Event.current.delta.y);

            var old = GUI.color;
            GUI.color = Color.black; GuiBatch.DrawTexture(panel, dot);
            GUI.color = Color.white;

            float s = Size / (2f * view);
            float half = Size / (2f * s);
            float W = world.MapW, H = world.MapH;
            float cx = W <= 2f * half ? W / 2f : Mathf.Clamp(myPos.x, half, W - half);
            float cy = H <= 2f * half ? H / 2f : Mathf.Clamp(myPos.y, half, H - half);

            float x0 = Mathf.Max(0f, cx - half), x1 = Mathf.Min(W, cx + half);
            float y0 = Mathf.Max(0f, cy - half), y1 = Mathf.Min(H, cy + half);
            var target = new Rect(panel.x + (x0 - (cx - half)) * s, panel.y + (y0 - (cy - half)) * s, (x1 - x0) * s, (y1 - y0) * s);
            var uv = new Rect(x0 / W, (H - y1) / H, (x1 - x0) / W, (y1 - y0) / H);
            GuiBatch.DrawTextureWithTexCoords(target, world.MiniTex, uv);
            if (world.MiniNear != null)
            {
                var nr = world.MiniNearRect;
                float nx0 = Mathf.Max(x0, nr.xMin), nx1 = Mathf.Min(x1, nr.xMax), ny0 = Mathf.Max(y0, nr.yMin), ny1 = Mathf.Min(y1, nr.yMax);
                if (nx1 > nx0 && ny1 > ny0)
                    GuiBatch.DrawTextureWithTexCoords(new Rect(panel.x + (nx0 - (cx - half)) * s, panel.y + (ny0 - (cy - half)) * s, (nx1 - nx0) * s, (ny1 - ny0) * s), world.MiniNear,
                        new Rect((nx0 - nr.xMin) / WorldView.MiniNearSize, (nr.yMax - ny1) / WorldView.MiniNearSize, (nx1 - nx0) / WorldView.MiniNearSize, (ny1 - ny0) / WorldView.MiniNearSize));
            }

            string myGuild = me.Guild;
            int myParty; me.Stats.TryGetValue(StatsType.Party, out myParty);
            int fxNow; me.Stats.TryGetValue(StatsType.Effects, out fxNow);
            bool dark = (fxNow & CombatSystem.FxDarkness) != 0;
            hits.Clear();
            if (!pinned) beaconHit = null;
            int beaconIcons = 0;
            EdgeIconsDrawn = 0;
            var mouse = Sidebar.LocalMouse;
            foreach (var o in world.Players)
            {
                if (o == me || o.Info == null) continue;
                Color c;
                int party; o.Stats.TryGetValue(StatsType.Party, out party);
                if (myParty > 0 && party == myParty) c = new Color(0.7f, 0.25f, 0.95f);
                else if (!string.IsNullOrEmpty(myGuild) && o.Guild == myGuild) c = Color.green;
                else c = Color.yellow;
                var at = Dot(o, c, panel, cx, cy, s, false);
                if (!string.IsNullOrEmpty(o.Name) && (at - mouse).sqrMagnitude <= 25f) hits.Add(o);
            }
            int questId = QuestId != null ? QuestId() : -1;
            var quest = questId > 0 ? world.Find(questId) : null;
            if (farFrame != Time.frameCount) { world.FarMovers(far); farFrame = Time.frameCount; }
            for (int i = 0, n = world.Objects.Count; i < n + far.Count; i++)
            {
                var o = i < n ? world.Objects[i] : far[i - n];
                if (i >= n && world.Find(o.Id) != o) continue;
                if (o == me || o == quest || o.Info == null || o.Info.IsPlayer || o.Info.NoMiniMap || o.Dead || o.Unseen || o.StyleOffMap) continue;
                if (o.Info.Class == "Beacon") continue;
                if (o.Info.MiniIcon.Length > 0 && (!o.Info.IsEnemy || !dark) && DrawIcon(o, panel, cx, cy, s)) continue;
                if (IsWall(o.Info)) continue;
                Color c;
                if (o.Info.IsEnemy) { if (dark) continue; c = Color.red; }
                else if (o.Info.Class == "Character") c = world.MapColor(o.Info);
                else if (o.Info.IsPortal || o.Info.Class == "GuildHallPortal") c = Color.blue;
                else continue;
                Dot(o, c, panel, cx, cy, s, o.Info.IsEnemy);
            }
            QuestDrawnAt = Vector2.zero;
            if (quest != null && quest.Info != null && !quest.Dead && !quest.Info.NoMiniMap && !quest.StyleOffMap && (!quest.Info.IsEnemy || !dark))
            {
                Vector2 q;
                if (quest.Info.MiniIcon.Length > 0 && DrawIcon(quest, panel, cx, cy, s, out q, true)) QuestDrawnAt = q;
                else QuestDrawnAt = Dot(quest, Color.red, panel, cx, cy, s, true);
            }
            foreach (var o in world.Beacons)
            {
                Vector2 icon;
                if (o.Info == null || !BeaconUnlocked(o) || !DrawIcon(o, panel, cx, cy, s, out icon)) continue;
                beaconIcons++;
                if (!pinned && (icon - mouse).sqrMagnitude <= 36f) beaconHit = o;
            }
            if (!groupOpen)
            {
                if (hits.Count > 0) { hoverList.Clear(); hoverList.AddRange(hits); hoverAnchor = mouse; }
                else if (!pinned) hoverList.Clear();
            }
            BeaconIconsDrawn = beaconIcons;
            if (!beaconOpen && !pinned)
            {
                hoverBeacon = hits.Count == 0 ? beaconHit : null;
                if (hoverBeacon != null) hoverAnchor = mouse;
            }

            float ax = panel.center.x + (myPos.x - cx) * s, ay = panel.center.y + (myPos.y - cy) * s;
            GUI.color = Color.white;
            var matrix = GUI.matrix;
            var pivot = new Vector3(ax, ay, 0f);
            GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, -WorldView.Yaw), Vector3.one) * Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            GuiBatch.DrawTexture(new Rect(ax - 6f, ay - 17f, 12f, 34f), arrow);
            GUI.matrix = matrix;
            GUI.color = old;

            ExaltUi.Slice(panel, "gui_mapFrame", 2f, 2f, 2f, 2f, 1f, Color.white, false);

            var plus = new Rect(panel.xMax - 25f, panel.y + 4f, 20f, 19.31f);
            var minus = new Rect(panel.xMax - 25f, panel.y + 26f, 20f, 19.31f);
            if (zoomIn == null) { zoomIn = ZoomIn; zoomOut = ZoomOut; }
            ZoomButton(plus, "button_zoomIn", view > MinView, zoomIn);
            ZoomButton(minus, "button_zoomOut", view < maxView, zoomOut);
        }

        private System.Action zoomIn, zoomOut;

        private void ZoomButton(Rect r, string picture, bool usable, System.Action act)
        {
            var mouse = Sidebar.LocalMouse;
            bool over = usable && r.Contains(mouse);
            ExaltUi.Draw(r, picture, usable ? (over ? new Color(1.25f, 1.25f, 1.25f, 1f) : Color.white) : new Color(1f, 1f, 1f, 0.45f));
            var e = Event.current;
            if (usable && over && e.type == EventType.MouseDown && e.button == 0) { act(); e.Use(); }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
