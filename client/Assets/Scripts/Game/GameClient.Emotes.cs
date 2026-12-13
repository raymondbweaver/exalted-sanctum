using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const int EmotePresetSize = EmoteRules.Size;
        private static readonly Regex EmoteTag = new Regex("<sprite name=([^>]*)>");
        private const string Gap = "    ";
        internal const string EmotesBeforeFinishOption = "emotesBeforeFinish";
        internal const string HideChatEmotesOption = "hideChatEmotes";
        private float victoryAt = -1f;

        private List<ObjectInfo> emotes;
        private readonly EmoteSets emoteSets = new EmoteSets();
        private string[] emotePreset { get { return emoteSets.Current; } }
        private bool emoteWheelOpen, emoteWheelSent;
        private int emoteWheelHover = -1;
        private Vector2 emoteWheelCentre;
        private float emoteWheelOpenedAt, emoteSentAt = -10f;
        private readonly Dictionary<int, KeyValuePair<ObjectInfo, float>> emoteShows = new Dictionary<int, KeyValuePair<ObjectInfo, float>>();

        private static readonly Vector2[] WheelPos = { new Vector2(-60f, 60f), new Vector2(0f, 77f), new Vector2(60f, 60f), new Vector2(72f, 0f),
            new Vector2(60f, -60f), new Vector2(0f, -72f), new Vector2(-60f, -60f), new Vector2(-72f, 0f) };
        private static readonly Vector2[] WheelSize = { new Vector2(60f, 60f), new Vector2(58f, 60f), new Vector2(60f, 60f), new Vector2(60f, 58f),
            new Vector2(60f, 60f), new Vector2(58f, 60f), new Vector2(60f, 60f), new Vector2(60f, 58f) };
        private static readonly Vector2[] WheelIndex = { new Vector2(22.4f, -20.1f), new Vector2(1f, -20.1f), new Vector2(-18.35f, -20.1f), new Vector2(-19.6f, 0f),
            new Vector2(-17.4f, 15.7f), new Vector2(0f, 16.8f), new Vector2(20.57f, 15.91f), new Vector2(22.6f, 0f) };
        private const float WheelHalf = 107f;
        private const float WheelPopTime = 0.15f;
        private const float EmoteShowTime = 1.5f, EmoteShowFade = 0.2f, EmoteShowLift = 0.26f;

        private List<ObjectInfo> Emotes()
        {
            if (emotes != null && emotes.Count > 0) return emotes;
            emotes = new List<ObjectInfo>();
            if (data != null)
                foreach (var o in data.Objects.Values) if (o.Class == "Emote" && o.Texture.IsValid) emotes.Add(o);
            emotes.Sort((a, b) => a.Type.CompareTo(b.Type));
            return emotes;
        }

        private ObjectInfo EmoteById(string id)
        {
            foreach (var o in Emotes()) if (o.Id == id) return o;
            return null;
        }

        private ObjectInfo EmoteByType(int type)
        {
            foreach (var o in Emotes()) if (o.Type == type) return o;
            return null;
        }

        private static string EmoteName(ObjectInfo o)
        {
            var n = string.IsNullOrEmpty(o.DisplayId) ? o.Id : o.DisplayId;
            return n.EndsWith(" (emote)") ? n.Substring(0, n.Length - 8) : n;
        }

        private void LoadEmotePreset() { emoteSets.Saved = SaveEmotePreset; emoteSets.Load(Emotes()); }

        private void SaveEmotePreset() { if (con != null) con.Send(emoteSets.ToRequest(Emotes())); }

        private void OnOwnedEmotes(OwnedEmotesPacket p)
        {
            emoteSets.Saved = SaveEmotePreset;
            if (emoteSets.Apply(p, Emotes())) SaveEmotePreset();
            sidebar.EmotePurchaseAnswered();
        }

        private void OnEmoteShow(EmoteShowPacket p)
        {
            if (p.ObjectId != myObjectId && sidebar.IsIgnored(p.ObjectId)) return;
            if (!ShowsEmoteOverHead(Options.Bool(EmotesBeforeFinishOption, true), mapName, victoryAt.CompareTo(hud.EnteredAt) == 0)) return;
            var o = EmoteByType(p.Type);
            if (o != null) emoteShows[p.ObjectId] = new KeyValuePair<ObjectInfo, float>(o, Time.time);
        }

        private void SendVictoryEmote()
        {
            victoryAt = hud.EnteredAt;
            LoadEmotePreset();
            var o = EmoteById(emoteSets.Victory);
            if (o != null && emoteSets.Owns(o)) SendEmote(o);
        }

        private void WireWardrobeEmotes()
        {
            if (sidebar.EmoteChoices != null) return;
            LoadEmotePreset();
            sidebar.EmoteChoices = emoteSets;
            sidebar.EmoteList = Emotes;
        }

        private void ToggleEquipped(ObjectInfo o)
        {
            int at = Array.IndexOf(emotePreset, o.Id);
            if (at >= 0) emotePreset[at] = "";
            else if (emoteSets.Owns(o)) { int free = Array.IndexOf(emotePreset, ""); if (free >= 0) emotePreset[free] = o.Id; }
            else return;
            SaveEmotePreset();
        }

        internal void SendEmote(ObjectInfo o)
        {
            if (o == null || con == null || !emoteSets.Owns(o)) return;
            float left = emoteSentAt + EmoteRules.SayGapMs / 1000f - Time.unscaledTime;
            if (left > 0f)
            {
                Notices.Add(string.Format(EmoteRules.CooldownText, left.ToString("0.##", CultureInfo.InvariantCulture)), Notices.Kind.Error);
                return;
            }
            emoteSentAt = Time.unscaledTime;
            con.Send(new EmoteRequestPacket { Kind = EmoteRules.Say, Type = o.Type });
        }

        private void UpdateEmotes()
        {
            bool want = !KeyboardMouseInput.Typing && !menu.Open && screen == Screen.Playing && con != null && Options.Bool(Options.EmoteWheelOption, true) && Options.Held(Act.EmoteWheel);
            if (want && !emoteWheelOpen)
            {
                LoadEmotePreset();
                emoteWheelSent = false;
                emoteWheelHover = -1;
                var m = MenuUi.Mouse;
                emoteWheelCentre = new Vector2(Mathf.Clamp(m.x, WheelHalf, MenuUi.W - WheelHalf), Mathf.Clamp(m.y, WheelHalf, MenuUi.H - WheelHalf));
                emoteWheelOpenedAt = Time.unscaledTime;
            }
            if (emoteWheelOpen && want && !emoteWheelSent)
            {
                for (int i = 0; i < EmotePresetSize; i++)
                    if (Input.GetKeyDown(Options.Key(Act.Slot1 + i))) { SendEmote(EmoteById(emotePreset[i])); emoteWheelSent = true; break; }
                if (!emoteWheelSent && Input.GetMouseButtonDown(0) && emoteWheelHover >= 0) { SendEmote(EmoteById(emotePreset[emoteWheelHover])); emoteWheelSent = true; }
            }
            if (emoteWheelOpen && !want && !EmoteHoverForced && !emoteWheelSent && emoteWheelHover >= 0) SendEmote(EmoteById(emotePreset[emoteWheelHover]));
            emoteWheelOpen = want || EmoteHoverForced;
        }

        private static float OutElastic(float t, float d)
        {
            if (t <= 0f) return 0f;
            if (t >= d) return 1f;
            float period = d * 0.3f, amp = 1.70158f, s = period / (2f * Mathf.PI) * Mathf.Asin(1f / amp);
            return amp * Mathf.Pow(2f, -10f * t / d) * Mathf.Sin((t - s) * (2f * Mathf.PI) / period) + 1f;
        }

        private void DrawEmoteWheel()
        {
            DrawEmoteShows();
            if (!emoteWheelOpen) return;
            float k = MenuUi.K, s = 0.7f + 0.3f * OutElastic(Time.unscaledTime - emoteWheelOpenedAt, WheelPopTime);
            var mid = emoteWheelCentre;
            var mouse = MenuUi.Mouse;
            var oldC = GUI.color;
            if (!EmoteHoverForced) emoteWheelHover = -1;
            var rects = new Rect[EmotePresetSize];
            for (int i = 0; i < EmotePresetSize; i++)
            {
                var c = new Vector2(mid.x + WheelPos[i].x * s, mid.y - WheelPos[i].y * s);
                rects[i] = new Rect(c.x - WheelSize[i].x * s / 2f, c.y - WheelSize[i].y * s / 2f, WheelSize[i].x * s, WheelSize[i].y * s);
                if (!EmoteHoverForced && rects[i].Contains(mouse)) emoteWheelHover = i;
            }
            if (emoteWheelHover >= 0) KeyboardMouseInput.Dragging = true;
            for (int i = 0; i < EmotePresetSize; i++)
            {
                var r = rects[i];
                MenuUi.Sliced(r, i == emoteWheelHover ? "character_charSelect_selected" : "character_charSelect", new Color(1f, 1f, 1f, 148f / 255f));
                var o = EmoteById(emotePreset[i]);
                if (o != null)
                {
                    float side = 42f * s;
                    var pic = new Rect(r.center.x - side / 2f, r.center.y - side / 2f, side, side);
                    GUI.color = new Color(0f, 0f, 0f, 89f / 255f);
                    DrawEmotePicture(MenuUi.Px(new Rect(pic.x + 2f * s, pic.y + 2f * s, side, side)), o);
                    GUI.color = oldC;
                    DrawEmotePicture(MenuUi.Px(pic), o);
                }
                var at = new Vector2(r.center.x + WheelIndex[i].x * s, r.center.y - WheelIndex[i].y * s);
                MenuUi.Text(new Rect(at.x - 20f * s, at.y - 15f * s, 40f * s, 30f * s), (i + 1).ToString(), 24f * s, new Color(1f, 1f, 1f, 120f / 255f), TextAnchor.MiddleCenter);
            }
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(90f, mid * k);
            MenuUi.Sliced(new Rect(mid.x - 27f * s, mid.y - 27f * s, 54f * s, 54f * s), "character_characterBack");
            GUI.matrix = m;
            GUIUtility.RotateAroundPivot(45f, mid * k);
            MenuUi.Sliced(new Rect(mid.x - 25f * s, mid.y - 25f * s, 50f * s, 50f * s), "character_characterBack");
            GUI.matrix = m;
            GUI.color = oldC;
        }

        private void DrawEmoteShows()
        {
            if (emoteShows.Count == 0) return;
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            List<int> gone = null;
            var old = GUI.color;
            foreach (var kv in emoteShows)
            {
                float age = Time.time - kv.Value.Value;
                var obj = world.Find(kv.Key);
                if (age > EmoteShowTime || obj == null) { (gone ?? (gone = new List<int>())).Add(kv.Key); continue; }
                var p = DrunkBlur.Project(cam, WorldView.ToWorld(obj.Position) + WorldView.Up * (WorldView.SpriteHeight(obj) + EmoteShowLift));
                if (p.z < 0) continue;
                float a = Mathf.Clamp01((EmoteShowTime - age) / EmoteShowFade);
                var r = new Rect(Mathf.Round(p.x - tile / 2f), Mathf.Round(UnityEngine.Screen.height - p.y - tile), tile, tile);
                GUI.color = new Color(1f, 1f, 1f, a);
                DrawEmotePicture(r, kv.Value.Key);
            }
            GUI.color = old;
            if (gone != null) foreach (int id in gone) emoteShows.Remove(id);
        }

        private bool EmoteHoverForced;

        private void DrawEmotePicture(Rect r, ObjectInfo o)
        {
            var frame = EmoteSets.Frame(o, Time.time);
            var sp = frame.IsValid ? sheets.Get(frame.Sheet, frame.Index) : null;
            if (sp == null) return;
            var tr = sp.textureRect; var tex = sp.texture;
            float side = Mathf.Min(r.width, r.height);
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x + (r.width - side) / 2f, r.y + (r.height - side) / 2f, side, side), tex,
                new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height));
        }

        internal static bool EmoteOnly(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            int tags = 0;
            for (int i = 0; i < text.Length;)
            {
                if (char.IsWhiteSpace(text[i])) { i++; continue; }
                if (string.CompareOrdinal(text, i, EmoteTagStart, 0, EmoteTagStart.Length) != 0) return false;
                int end = text.IndexOf('>', i + EmoteTagStart.Length);
                if (end < 0) return false;
                tags++;
                i = end + 1;
            }
            return tags > 0;
        }
        private const string EmoteTagStart = "<sprite name=";

        private string WithEmoteGaps(string text) { return Options.Bool(HideChatEmotesOption, false) ? WithEmoteNames(text) : EmoteTag.Replace(text, Gap); }

        internal static bool ShowsEmoteOverHead(bool duringCombat, string map, bool victory)
        {
            return duringCombat || victory || Hud.IsRealm(map) || Hud.ShowsResources(map);
        }

        private string WithEmoteNames(string text)
        {
            return EmoteTag.Replace(text, m => { var o = EmoteById(m.Groups[1].Value); return "[" + (o != null ? EmoteName(o) : m.Groups[1].Value) + "]"; });
        }

        private List<ObjectInfo> EmotesIn(string text)
        {
            var list = new List<ObjectInfo>();
            foreach (Match m in EmoteTag.Matches(text ?? "")) { var o = EmoteById(m.Groups[1].Value); if (o != null) list.Add(o); }
            return list;
        }

        private void DrawChatEmotes(ChatLine line, string rich, Rect r, GUIStyle style, float u, float alpha)
        {
            if (line.Text.IndexOf("<sprite", StringComparison.Ordinal) < 0 || Options.Bool(HideChatEmotesOption, false)) return;
            var here = EmotesIn(line.Text);
            if (here.Count == 0) return;
            var oneRow = new GUIStyle(style) { wordWrap = false };
            float row = TmpGui.CalcSize(oneRow, "Ag").y, s = Mathf.Max(row, 17f * u);
            int at = Mathf.Max(0, rich.LastIndexOf("<color=", StringComparison.Ordinal));
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            for (int k = 0; k < here.Count; k++)
            {
                at = rich.IndexOf(Gap, at, StringComparison.Ordinal);
                if (at < 0) break;
                float w = TmpGui.CalcSize(oneRow, rich.Substring(0, at)).x;
                if (w + s <= r.width) DrawEmotePicture(new Rect(r.x + w + 1f * u, r.y + (row - s) / 2f + 1f * u, s, s), here[k]);
                at += Gap.Length;
            }
            GUI.color = old;
        }

        private void DrawEmoteBubble(List<ObjectInfo> list, Vector3 screen, float until)
        {
            float size = 34f * TextK, bob = Mathf.Sin(Time.time * 6f) * 2f * TextK, left = Mathf.Clamp01((until - Time.time) / 0.5f);
            float total = list.Count * size, x = screen.x - total / 2f, y = UnityEngine.Screen.height - screen.y - size - 6f + bob;
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, left);
            for (int i = 0; i < list.Count; i++) { DrawEmotePicture(new Rect(x, y, size, size), list[i]); x += size; }
            GUI.color = old;
        }

        internal void EmoteBubbleForCheck(int objectId, string text) { bubbles[objectId] = new KeyValuePair<string, float>(text, Time.time + 60f); bubbleKind[objectId] = 0; }

        internal void EmoteWheelForCheck(bool open, int hover = 1)
        {
            LoadEmotePreset();
            emoteWheelOpen = open;
            emoteWheelHover = open ? hover : -1;
            EmoteHoverForced = open;
            emoteWheelCentre = new Vector2(MenuUi.W / 2f, MenuUi.H / 2f);
            emoteWheelOpenedAt = Time.unscaledTime - 1f;
        }

    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
