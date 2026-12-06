using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class SessionStats
    {
        public static int ShotsFired, Hits, PotionsDrunk;
    }

    public sealed partial class Hud
    {
        private readonly SheetLibrary sheets;
        private readonly GameData data;
        private Font bold;
        private Texture2D triangle;

        public int QuestObjectId = -1;
        public const int MaxQuest = 5;
        public const float HidingQuestTime = 5f;
        private sealed class QuestBar { public int Id; public float LastInRange = float.NegativeInfinity; public float Shown; public string Text; public int TextHp, TextMax; }
        private readonly List<QuestBar> questBars = new List<QuestBar>();

        public void AddQuest(int id)
        {
            QuestObjectId = id;
            if (id <= 0) { questBars.Clear(); return; }
            foreach (var q in questBars) if (q.Id == id) return;
            if (questBars.Count >= MaxQuest) questBars.RemoveAt(0);
            questBars.Add(new QuestBar { Id = id });
        }
        public void ClearQuests() { QuestObjectId = -1; questBars.Clear(); }
        public int[] QuestIds() { var r = new int[questBars.Count]; for (int i = 0; i < r.Length; i++) r[i] = questBars[i].Id; return r; }
        internal static bool BarVisible(bool inRange, float lastInRange, float now) { return inRange || now - lastInRange < HidingQuestTime; }
        public float EnteredAt;

        public Hud(SheetLibrary sheets, GameData data) { this.sheets = sheets; this.data = data; }

        public Action OpenCharacters;
        public bool CharactersArea;

        public Action OpenGoldShop;
        public string ShownFame, ShownGold;
        public Rect GoldShopButton;
        public float FameRight, GoldRight, GoldLeft;

        private static Rect ResourceIcon(float numberRight) { return new Rect(numberRight, 6.1f, 20f, 20f); }

        private static Rect FameIcon(float numberRight) { return new Rect(numberRight - 0.35f, 6.6f, 19f, 19f); }

        private static readonly HashSet<string> ResourceWorlds = new HashSet<string>
        {
            "Nexus", "Vault", "Guild Hall", "Guild Hall 2", "Guild Hall 3", "Guild Hall 4", "Guild Hall 5", "Cloth Bazaar",
            "Nexus_Explanation", "Daily Quest Room", "Pet Yard", "Pet Yard 2", "Pet Yard 3", "Pet Yard 4", "Pet Yard 5", "Chess", "The Inner Workings",
        };
        public static bool ShowsResources(string mapName) { return mapName != null && ResourceWorlds.Contains(mapName); }

        public Action<WorldObject> OpenPlayerMenu;

        public static void AddToast(string text, Color color) { Notices.Add(text, Notices.KindOf(color)); }

        public Rect NoticeCover;
        public Rect LogHeader;

        private void DrawToasts(float y) { Notices.Draw(y, NoticeCover); }

        internal static bool BossBarShows(WorldObject boss, WorldObject me)
        {
            return boss != null && boss.Info != null && me != null && Stat(boss, StatsType.MaximumHP) > 0
                && Vector2.Distance(boss.Position, me.Position) <= boss.Info.BossRadius;
        }

        public void DrawBossBars(Func<int, WorldObject> find, WorldObject me, float gameW)
        {
            int row = 0;
            for (int i = 0; i < questBars.Count; i++)
            {
                var q = questBars[i];
                var boss = find(q.Id);
                if (boss == null || boss.Info == null) { questBars.RemoveAt(i--); continue; }
                bool inRange = BossBarShows(boss, me);
                if (inRange) q.LastInRange = Time.time;
                if (!BarVisible(inRange, q.LastInRange, Time.time) || Stat(boss, StatsType.MaximumHP) <= 0) continue;
                DrawBossBar(boss, q, gameW, row++ * 36f);
            }
        }

        private static readonly Color PortraitTint = new Color(1f, 0.75f, 0f, 1f);

        private void DrawBossBar(WorldObject boss, QuestBar q, float gameW, float dy)
        {
            int hp = Stat(boss, StatsType.HP), max = Stat(boss, StatsType.MaximumHP);
            float f = Mathf.Clamp01(hp / (float)max);
            var bar = new Rect(gameW - 215, 34 + dy, 170, 18);
            Fill(new Rect(bar.x - 1, bar.y - 1, bar.width + 2, bar.height + 2), new Color(0f, 0f, 0f, 0.8f));
            Fill(bar, new Color(0.14f, 0.14f, 0.14f));
            var fill = f > 0.5f ? new Color32(0x6F, 0xBF, 0x1F, 255) : f > 0.2f ? new Color32(0xE5, 0x7A, 0x1E, 255) : new Color32(0xD0, 0x30, 0x30, 255);
            FrameLog.Site("bossbar:back");
            float shown = q.Shown;
            if (shown > f) Fill(new Rect(bar.x + bar.width * f, bar.y, bar.width * (shown - f), bar.height), new Color(1f, 1f, 1f, 0.9f));
            Fill(new Rect(bar.x, bar.y, bar.width * f, bar.height), fill);
            q.Shown = Mathf.MoveTowards(shown < f ? f : shown, f, 0.25f * Time.deltaTime);
            if (q.Text == null || q.TextHp != hp || q.TextMax != max) { q.TextHp = hp; q.TextMax = max; q.Text = UiNumbers.Of(hp) + "/" + UiNumbers.Of(max); }
            FrameLog.Site("bossbar:fill");
            HudArt.Text(bar, q.Text, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Numbers, 12f);
            FrameLog.Site("bossbar:hp");
            var c = new Vector2(gameW - 28 + boss.Info.BossX, 43 + dy - boss.Info.BossY);
            var oldColor = GUI.color; GUI.color = oldColor * PortraitTint;
            AtlasIcon(new Rect(c.x - 21, c.y - 21, 42, 42), "gui_bar_portrait");
            GUI.color = oldColor;
            FrameLog.Site("bossbar:diamond");
            Portrait(new Rect(c.x - 12, c.y - 12, 24, 24), boss);
            FrameLog.Site("bossbar:portrait");
            HudArt.Text(new Rect(gameW - 215, 53 + dy, 190, 14), !string.IsNullOrEmpty(boss.Info.DisplayId) ? boss.Info.DisplayId : boss.Info.Id, 20f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers, 14f);
        }

        public static void TurnAbout(float degrees, Vector2 pivot)
        {
            var p = new Vector3(pivot.x, pivot.y, 0f);
            GUI.matrix = GUI.matrix * Matrix4x4.TRS(p, Quaternion.Euler(0f, 0f, degrees), Vector3.one) * Matrix4x4.TRS(-p, Quaternion.identity, Vector3.one);
        }

        private static void Fill(Rect r, Color c)
        {
            var old = GUI.color; GUI.color = c; GuiBatch.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old;
        }

        private GUIStyle Style(int size, TextAnchor anchor)
        {
            if (bold == null) bold = UiText.GetFont(UiText.ChronoFont);
            return new GUIStyle(GUI.skin.label) { font = bold, fontSize = size, alignment = anchor, wordWrap = false, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0) };
        }

        private static int Stat(WorldObject o, StatsType t) { int v; return o != null && o.Stats.TryGetValue(t, out v) ? v : 0; }

        public static int RealmOpenSeconds(WorldObject me, int sinceEntered)
        {
            int opened = Stat(me, StatsType.RealmOpenedAt);
            if (opened <= 0) return Mathf.Max(0, sinceEntered);
            return (int) System.Math.Max(0L, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - opened);
        }

        private void Portrait(Rect r, WorldObject o)
        {
            var sp = o != null && WorldView.Current != null ? WorldView.Current.PictureOf(o) : null;
            if (sp != null) GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit);
        }

        private static readonly HashSet<string> RealmNames = new HashSet<string>
        {
            "Bat", "Beholder", "Blob", "Chimera", "Cube", "Cyclops", "Deathmage", "Demon", "Djinn",
            "Dragon", "Drake", "Flayer", "Gargoyle", "Ghost", "Giant", "Goblin", "Golem", "Gorgon",
            "Harpy", "Hobbit", "Hydra", "Imp", "Kraken", "Leviathan", "Lich", "Medusa", "Minotaur",
            "Mummy", "Ogre", "Orc", "Phoenix", "Pirate", "Reaper", "Satyr", "Scorpion", "Skeleton",
            "Slime", "Snake", "Spectre", "Spider", "Sprite", "Titan", "Unicorn", "Wyrm", "Hearth",
            "Squall", "Frontier", "Reverie", "Horizon", "Lumen", "Cronus", "Mesa", "Zephyr", "Meridian",
        };

        public static bool IsRealm(string mapName)
        {
            return !string.IsNullOrEmpty(mapName) && (RealmNames.Contains(mapName) || mapName.Contains("Realm"));
        }

        private string starsText, clockText, realmLine, realmLineFor, timerText;
        private int starsShown, timerShown;
        private long clockSecond;

        public void Draw(WorldObject me, string mapName, float gameW, int levelNow)
        {
            bool realm = IsRealm(mapName);
            var white = Color.white;

            var cardRect = new Rect(4, 4, 230, 40);
            float kk = Sidebar.Scale;
            var vm = new Vector2(Input.mousePosition.x, UnityEngine.Screen.height - Input.mousePosition.y) / kk;
            bool overCard = CharactersArea && cardRect.Contains(vm);
            if (overCard) HudArt.Sliced(cardRect, "hud_player");
            if (overCard && Event.current.type == EventType.MouseDown && Event.current.button == 0 && OpenCharacters != null) { OpenCharacters(); Event.current.Use(); AudioManager.Click(); }

            Portrait(new Rect(6.4f, 6.4f, 35.2f, 35.2f), me);
            string name = me != null ? me.Name : "";
            bool guild = me != null && !string.IsNullOrEmpty(me.Guild);
            DrawCardName(name, Sidebar.ShownTitleOf(data, me), guild);
            if (guild)
            {
                int rank = Mathf.Clamp(Stat(me, StatsType.GuildRank) / 10 * 10, 0, 40);
                HudArt.Draw(new Rect(49f, 24.6f, 16, 16), UiNumbers.Prefixed("icon_guild_", rank));
                HudArt.Text(new Rect(67, 26.6f, 142, 16), me.Guild, 15f, new Color32(0x80, 0xFF, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Shadows);
            }
            int stars = Stat(me, StatsType.Stars);
            if (starsText == null || stars != starsShown) { starsShown = stars; starsText = stars.ToString(); }
            HudArt.Text(new Rect(175, 12.8f, 32, 20), starsText, 16f, white, TextAnchor.MiddleRight, HudArt.Look.Shadows, 0f, FontStyle.Bold);
            HudArt.Draw(new Rect(210, 13, 18, 16), "character_classRank_star", Sidebar.StarColor(stars, data));

            HudArt.Draw(new Rect(7, 50, 14, 14), "clock_icon");
            var now = DateTime.UtcNow;
            long second = now.Ticks / TimeSpan.TicksPerSecond;
            if (clockText == null || second != clockSecond) { clockSecond = second; clockText = now.ToString("HH:mm:ss"); }
            HudArt.Text(new Rect(26, 51, 60, 14), clockText, 16f, white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            HudArt.Text(new Rect(76.2f, 51, 40, 14), "UTC", 16f, white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            DrawAccelerators(vm);

            float y = 64f;
            bool step = levelNow > 0 && levelNow < 20, lines = (realm || step) && !logClosed;
            if (lines)
            {
                if (realm && realmLineFor != mapName) { realmLineFor = mapName; realmLine = "Free \"" + mapName + "\" from Oryx's Minions!"; }
                if (realm) { HudArt.Text(new Rect(4, y + 12f, 300, 14), realmLine, 14f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleLeft, HudArt.Look.Numbers); y += 18f; }
                else y += 4f;
                y += 2f;
                if (realm) y = DrawRealmScore(me, y);
                if (step)
                {
                    y += 6f;
                    HudArt.Sliced(new Rect(10, y - 1f, 18, 18), "quests_checkbox");
                    HudArt.Text(new Rect(34, y - 2.5f, 300, 21), "Reach <color=#A862F4>Level 20</color> and become stronger.", 14f, white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
                    y += 16f;
                }
                y += 2f;
            }
            else y = 70f;

            var header = new Rect(4, y, 230, 28);
            var arrow = new Rect(header.x, header.y, 28, 28);
            var m = GUI.matrix;
            if (logClosed) TurnAbout(180f, arrow.center);
            HudArt.Draw(new Rect(arrow.center.x - 18f, arrow.center.y - 18f, 36, 36), "quests_arrow_bordered");
            GUI.matrix = m;
            if (realm || step) HudArt.Text(new Rect(header.x + 30.1f, header.y + 4.2f, 195, 24), "Log", 20f, white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            else HudArt.Sliced(new Rect(header.x + 29.6f, header.y + 13.8f, 196.2f, 2f), "tooltip_separateLine", new Color32(0x7B, 0x7C, 0x7D, 255));
            if ((realm || step) && arrow.Contains(vm) && Event.current.type == EventType.MouseDown && Event.current.button == 0) { logClosed = !logClosed; Event.current.Use(); }
            LogHeader = header;
            float keys = DrawDavyKeys(header.yMax + 4f);
            keys += DrawDungeonProgress(header.yMax + 4f + keys);
            DrawToasts(header.yMax + keys + Notices.BelowHeader);

            ShownFame = ShownGold = null; GoldShopButton = new Rect(-1000, -1000, 0, 0);
            if (ShowsResources(mapName))
            {
                string gold = UiNumbers.Of(Stat(me, StatsType.Credits)), fame = UiNumbers.Of(Stat(me, StatsType.CurrentFame));
                float goldRight = gameW - 57f, goldLeft = goldRight - HudArt.Width(gold, 26f), fameRight = goldLeft - 32f;
                HudArt.Text(new Rect(goldRight - 120f, 6, 120, 24), gold, 26f, white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
                HudArt.Draw(ResourceIcon(goldRight), "gold_icon");
                HudArt.Text(new Rect(fameRight - 160f, 6, 160, 24), fame, 26f, white, TextAnchor.MiddleRight, HudArt.Look.Numbers);
                HudArt.Draw(FameIcon(fameRight), "fame_icon");
                ShownFame = fame; ShownGold = gold; FameRight = fameRight; GoldRight = goldRight; GoldLeft = goldLeft;
                var plus = new Rect(goldRight + 40f - 12f, 18f + 1.5f - 13f, 24f, 26f);
                GoldShopButton = plus;
                HudArt.Sliced(plus, "button_primary");
                if (plus.Contains(vm)) HudArt.Sliced(plus, "button_hover");
                HudArt.Draw(new Rect(plus.center.x - 8f, plus.center.y - 1f - 8f, 16f, 16f), "button_add_icon");
                if (plus.Contains(vm) && Event.current.type == EventType.MouseDown && Event.current.button == 0 && OpenGoldShop != null) { OpenGoldShop(); Event.current.Use(); AudioManager.Click(); }
            }

            if (realm)
            {
                int t = RealmOpenSeconds(me, (int)(Time.time - EnteredAt));
                if (timerText == null || t != timerShown) { timerShown = t; timerText = (t / 60).ToString("00") + ":" + (t % 60).ToString("00"); }
                HudArt.Text(new Rect(gameW / 2f - 60, 4, 120, 24), timerText, 24f, new Color32(0xFF, 0xC0, 0x00, 255), TextAnchor.MiddleCenter, HudArt.Look.Numbers);
                HudArt.Text(new Rect(gameW / 2f - 100, 22, 200, 18), "Time Opened", 18f, white, TextAnchor.MiddleCenter, HudArt.Look.Numbers);
            }
            DrawAcceleratorTip();
        }

        private float DrawRealmScore(WorldObject me, float y)
        {
            int goal = Stat(me, StatsType.RealmScoreGoal), score = Stat(me, StatsType.RealmScore);
            if (goal <= 0) return y;
            Notices.RealmScore(WorldView.Current, score, goal);
            score = Mathf.Clamp(score, 0, goal);
            int percent = score * 100 / goal;
            var green = "<color=#00ff00>";
            y += 8f;
            var box = new Rect(10f, y, 193.27f, 34.74f);
            HudArt.Sliced(new Rect(box.x, box.y + 1.26f, box.width, 33.48f), "realmScore_border");
            if (scoreText == null || percent != scoreShown) { scoreShown = percent; scoreText = "Realm Score: " + green + percent + "%</color>"; }
            HudArt.Text(new Rect(box.x + 6.15f, box.y + 2.46f, 146.8f, 21f), scoreText, 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Numbers);
            HudArt.Draw(new Rect(box.xMax - 28.73f - 27.94f, box.y + 12.95f - 21.49f, 55.87f, 42.98f), "oryxHeader");
            var bar = new Rect(box.x + 6.0f, box.y + 25.9f - 2.76f, box.width - 73.02f, 5.52f);
            var old = GUI.color;
            GUI.color = new Color32(0x30, 0x30, 0x30, 255); GuiBatch.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color32(0xFF, 0xC0, 0x00, 255); GuiBatch.DrawTexture(new Rect(bar.x, bar.y, bar.width * score / goal, bar.height), Texture2D.whiteTexture);
            GUI.color = old;
            HudArt.Draw(new Rect(box.x + 96.64f + 23.9f - 8f, box.y + 12.3f - 8f, 16f, 16f), "icon_info");
            return y + 34.74f + 2f;
        }

        private bool logClosed;
        private string scoreText;
        private int scoreShown;

        private Texture2D Triangle()
        {
            if (triangle != null) return triangle;
            const int n = 16;
            triangle = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float half = (n - 1 - y) / (float)(n - 1) * (n / 2f);
                    bool inside = Mathf.Abs(x + 0.5f - n / 2f) <= half;
                    triangle.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
                }
            triangle.Apply();
            return triangle;
        }

        public void DrawQuestMarker(Camera cam, WorldObject quest)
        {
            if (quest == null || cam == null) return;
            float k = Sidebar.Scale;
            float gameW = UnityEngine.Screen.width - Sidebar.PixelWidth, H = UnityEngine.Screen.height;
            var sp = DrunkBlur.Project(cam, WorldView.ToWorld(quest.Position) + WorldView.Up * (WorldView.SpriteHeight(quest) * 0.5f));
            var target = new Vector2(sp.x, H - sp.y);
            var centre = new Vector2(gameW / 2f, H / 2f);
            float margin = 34f * k, half = 15f * k;
            var pos = target;
            bool outside = pos.x < margin || pos.x > gameW - margin || pos.y < margin + 40f * k || pos.y > H - margin;
            if (!outside) return;
            pos.x = Mathf.Clamp(pos.x, margin, gameW - margin);
            pos.y = Mathf.Clamp(pos.y, margin + 40f * k, H - margin);
            if (pos.x < 262f * k + half && pos.y < 100f * k + half)
            {
                if (100f * k + half - pos.y < 262f * k + half - pos.x) pos.y = 100f * k + half; else pos.x = 262f * k + half;
            }
            var box = new Rect(pos.x - half, pos.y - half, half * 2f, half * 2f);
            Fill(box, new Color(0.45f, 0.1f, 0.08f, 0.9f));
            float b = Mathf.Max(1f, 1.5f * k);
            var edge = new Color32(0xC0, 0x30, 0x28, 255);
            Fill(new Rect(box.x, box.y, box.width, b), edge); Fill(new Rect(box.x, box.yMax - b, box.width, b), edge);
            Fill(new Rect(box.x, box.y, b, box.height), edge); Fill(new Rect(box.xMax - b, box.y, b, box.height), edge);
            if (Options.Bool("questPortraits", true)) Portrait(new Rect(box.x + 3f * k, box.y + 3f * k, box.width - 6f * k, box.height - 6f * k), quest);

            var dir = (target - centre); if (dir.sqrMagnitude < 1f) dir = Vector2.up * -1f; dir.Normalize();
            var tip = pos + dir * (half + 9f * k);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.x, -dir.y) * Mathf.Rad2Deg, tip);
            var oldColor = GUI.color; GUI.color = new Color32(0xE0, 0x30, 0x20, 255);
            GuiBatch.DrawTexture(new Rect(tip.x - 7f * k, tip.y - 7f * k, 14f * k, 14f * k), Triangle());
            GUI.color = oldColor;
            GUI.matrix = matrix;
        }

        private sealed class PartyArrow { public Vector2 At, Dir; public readonly List<WorldObject> Players = new List<WorldObject>(); }
        private readonly List<PartyArrow> partyArrows = new List<PartyArrow>(), arrowPool = new List<PartyArrow>();

        public void DrawPartyArrows(Camera cam, List<WorldObject> members)
        {
            if (cam == null || members.Count == 0) return;
            float k = Sidebar.Scale;
            float gameW = UnityEngine.Screen.width - Sidebar.PixelWidth, H = UnityEngine.Screen.height;
            var centre = new Vector2(gameW / 2f, H / 2f);
            float margin = 12f * k, merge = 8f * k;
            var arrows = partyArrows;
            for (int i = 0; i < arrows.Count; i++) { arrows[i].Players.Clear(); arrowPool.Add(arrows[i]); }
            arrows.Clear();
            foreach (var o in members)
            {
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) + WorldView.Up * (WorldView.SpriteHeight(o) * 0.5f));
                var target = new Vector2(sp.x, H - sp.y);
                if (target.x >= 0f && target.x <= gameW && target.y >= 0f && target.y <= H) continue;
                var dir = target - centre; if (dir.sqrMagnitude < 1f) dir = Vector2.up; dir.Normalize();
                float reach = Mathf.Min((gameW / 2f - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.x)), (H / 2f - margin) / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
                var at = centre + dir * reach;
                PartyArrow near = null;
                foreach (var a in arrows) if ((a.At - at).sqrMagnitude <= merge * merge) { near = a; break; }
                if (near == null)
                {
                    if (arrows.Count >= 8) continue;
                    if (arrowPool.Count > 0) { near = arrowPool[arrowPool.Count - 1]; arrowPool.RemoveAt(arrowPool.Count - 1); } else near = new PartyArrow();
                    near.At = at; near.Dir = dir; arrows.Add(near);
                }
                near.Players.Add(o);
            }

            var mouse = Event.current.mousePosition;
            var oldColor = GUI.color;
            foreach (var a in arrows)
            {
                bool over = (mouse - a.At).sqrMagnitude <= 121f * k * k;
                float size = (over ? 11f : 8f) * k * 2f;
                var matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(Mathf.Atan2(a.Dir.x, -a.Dir.y) * Mathf.Rad2Deg, a.At);
                GUI.color = Color.white; GuiBatch.DrawTexture(new Rect(a.At.x - size / 2f, a.At.y - size / 2f, size, size), Triangle());
                float inner = size - 5f * k;
                GUI.color = new Color32(0x3F, 0xC4, 0xD2, 255); GuiBatch.DrawTexture(new Rect(a.At.x - inner / 2f, a.At.y - inner / 2f, inner, inner), Triangle());
                GUI.matrix = matrix;
                GUI.color = oldColor;
                if (!over) continue;
                if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && OpenPlayerMenu != null) { OpenPlayerMenu(a.Players[0]); Event.current.Use(); }
                var names = new List<string>();
                foreach (var p in a.Players) names.Add(p.Name);
                float tipX = Mathf.Clamp(a.At.x, 80f * k, gameW - 80f * k), tipY = Mathf.Clamp(a.At.y, 24f * k, H - 24f * k);
                GUI.matrix = matrix;
                var style = Style(Mathf.RoundToInt(13f * k), TextAnchor.MiddleCenter);
                GameClient.OutlinedLabel(new Rect(tipX - 80f * k, tipY + (a.At.y > H / 2f ? -40f : 16f) * k, 160f * k, 20f * k), string.Join(", ", names.ToArray()), style, new Color32(0x3F, 0xC4, 0xD2, 255));
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
