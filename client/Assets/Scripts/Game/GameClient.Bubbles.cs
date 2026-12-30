using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private const float BalloonPpu = 50f;
        private const float BalloonTextTile = 0.285f;
        private const float BalloonPadX = 0.30f, BalloonPadY = 0.257f, BalloonWrapTiles = 3.5f;
        private const float BodyLeft = 7f, BodyRight = 7f, BodyTop = 4f, BodyBottom = 25f, ArrowW = 26f, ArrowH = 28f, ArrowTip = 18f, ArrowOverlap = 3f;

        private struct BalloonLook { public string Sprite, Arrow; public Color Ink; public BalloonLook(string s, string a, int ink) { Sprite = s; Arrow = a; Ink = new Color32((byte)(ink >> 16), (byte)(ink >> 8), (byte)ink, 255); } }

        private static readonly BalloonLook[] BalloonLooks =
        {
            new BalloonLook("speech_normal", "arrow_normal", 0x545454),
            new BalloonLook("speech_enemy", "arrow_enemy", 0xCDBFBF),
            new BalloonLook("speech_guild", "arrow_guild", 0xD3F8CC),
            new BalloonLook("speech_party", "arrow_party", 0xD3CDF7),
            new BalloonLook("speech_tell", "arrow_tell", 0xD3CDF7),
        };

        private GUIStyle balloonStyle;
        private readonly Dictionary<string, string> balloonArrows = new Dictionary<string, string>();

        private GUIStyle BalloonStyle(float tile)
        {
            int px = Mathf.Max(9, Mathf.RoundToInt(BalloonTextTile * tile));
            if (balloonStyle == null)
                balloonStyle = new GUIStyle(GUI.skin.label) { font = UiText.GetFont(UiText.UbuntuFont), wordWrap = true, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Overflow, padding = new RectOffset(0, 0, 0, 0), margin = new RectOffset(0, 0, 0, 0) };
            balloonStyle.fontSize = px;
            balloonStyle.normal.textColor = Color.white;
            return balloonStyle;
        }

        private Rect DrawBalloon(Vector2 head, string text, string sprite, string arrow, Color ink, float alpha, float tile)
        {
            var style = BalloonStyle(tile);
            float k = tile / BalloonPpu;
            var one = TmpGui.CalcSize(style, text);
            float tw = Mathf.Min(one.x, BalloonWrapTiles * tile), th = TmpGui.CalcHeight(style, text, tw + 1f);
            float bw = Mathf.Round(tw + 2f * BalloonPadX * tile), bh = Mathf.Round(th + 2f * BalloonPadY * tile);
            float bottom = Mathf.Round(head.y - (ArrowTip - ArrowOverlap) * k);
            var body = new Rect(Mathf.Round(head.x - bw / 2f), bottom - bh, bw, bh);
            var white = new Color(1f, 1f, 1f, alpha);
            DeathUi.Sliced(new Rect(body.x - BodyLeft * k, body.y - BodyTop * k, body.width + (BodyLeft + BodyRight) * k, body.height + (BodyTop + BodyBottom) * k), sprite, white, k);
            if (arrow != null) DeathUi.Draw(new Rect(Mathf.Round(body.center.x - ArrowW / 2f * k), bottom - ArrowOverlap * k, ArrowW * k, ArrowH * k), arrow, white);
            UiText.Flat(new Rect(body.x, body.y, body.width, body.height), text, style, new Color(ink.r, ink.g, ink.b, alpha));
            return body;
        }

        private sealed class BubbleText { public bool EmoteOnly; public string Shown; public List<ObjectInfo> Emotes; }
        private readonly Dictionary<string, BubbleText> bubbleTexts = new Dictionary<string, BubbleText>();
        private readonly List<int> expiredBubbles = new List<int>();

        private BubbleText BubbleTextOf(string text)
        {
            BubbleText t;
            if (bubbleTexts.TryGetValue(text, out t)) return t;
            if (bubbleTexts.Count >= 256) bubbleTexts.Clear();
            t = new BubbleText { EmoteOnly = EmoteOnly(text) };
            if (t.EmoteOnly) t.Emotes = EmotesIn(text); else t.Shown = WithEmoteNames(text);
            return bubbleTexts[text] = t;
        }

        private void DrawBubbles()
        {
            if (bubbles.Count == 0) { bubbleTexts.Clear(); return; }
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            var expired = expiredBubbles;
            expired.Clear();
            foreach (var kv in bubbles)
            {
                if (Time.time > kv.Value.Value) { expired.Add(kv.Key); continue; }
                var o = world.Find(kv.Key);
                if (o == null) continue;
                var said = BubbleTextOf(kv.Value.Key);
                if (said.EmoteOnly)
                {
                    var ep = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) + WorldView.Up * (WorldView.SpriteHeight(o) + 0.3f));
                    if (ep.z >= 0) DrawEmoteBubble(said.Emotes, ep, kv.Value.Value);
                    continue;
                }
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) + WorldView.Up * (WorldView.SpriteHeight(o) + 0.1f));
                if (sp.z < 0) continue;
                int kind; bubbleKind.TryGetValue(kv.Key, out kind);
                var look = BalloonLooks[Mathf.Clamp(kind, 0, BalloonLooks.Length - 1)];
                var head = new Vector2(Mathf.Round(sp.x), Mathf.Round(UnityEngine.Screen.height - sp.y));
                var body = DrawBalloon(head, said.Shown, look.Sprite, look.Arrow, look.Ink, Mathf.Clamp01((kv.Value.Value - Time.time) / 0.5f), tile);
            }
            foreach (var id in expired) { bubbles.Remove(id); bubbleKind.Remove(id); }
        }

        private void DrawShopBalloons()
        {
            var list = world.Balloons;
            if (list.Count == 0) return;
            list.RemoveAll(b => Time.time > b.Until || b.Owner.Go == null);
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            foreach (var b in list)
            {
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(b.Owner.Position) + WorldView.Up * (WorldView.SpriteHeight(b.Owner) + 0.1f));
                if (sp.z < 0) continue;
                string arrow;
                if (!balloonArrows.TryGetValue(b.Sprite, out arrow)) balloonArrows[b.Sprite] = arrow = b.Sprite.Replace("speech_", "arrow_");
                DrawBalloon(new Vector2(Mathf.Round(sp.x), Mathf.Round(UnityEngine.Screen.height - sp.y)), b.Text, b.Sprite, arrow, b.Ink, Mathf.Clamp01((b.Until - Time.time) / 0.5f), tile);
            }
        }

        private readonly Dictionary<int, KeyValuePair<string, float>> bubbles = new Dictionary<int, KeyValuePair<string, float>>();
        private readonly Dictionary<int, int> bubbleKind = new Dictionary<int, int>();
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
