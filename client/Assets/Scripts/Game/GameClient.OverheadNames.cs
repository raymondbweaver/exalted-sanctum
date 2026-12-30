using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private readonly Dictionary<string, string> signTexts = new Dictionary<string, string>();

        private void DrawSigns()
        {
            foreach (var o in world.Objects)
            {
                if (o.Info == null || o.Info.Class != "Sign" || string.IsNullOrEmpty(o.Name)) continue;
                float px = Mathf.Max(8f, 24f * WorldView.SizePercent(o) / 20f * WorldView.Zoom * 0.93f);
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (sp.z < 0 || sp.x < -300 || sp.x > UnityEngine.Screen.width + 300 || sp.y < -100 || sp.y > UnityEngine.Screen.height + 100) continue;
                string text;
                if (!signTexts.TryGetValue(o.Name, out text)) { if (signTexts.Count >= 256) signTexts.Clear(); signTexts[o.Name] = text = SignText(o.Name); }
                var size = UiText.Measure(text, UiText.NameTag, px);
                UiText.Draw(new Rect(sp.x - size.x / 2f, UnityEngine.Screen.height - sp.y - size.y / 2f, size.x + 4, size.y), text, UiText.NameTag, Color.white, px, TextAnchor.UpperCenter);
            }
        }

        internal static string SignText(string name)
        {
            return ExaltedSanctum.Protocol.SignKeys.Resolve(name, act => Options.KeyName(Options.Key((Act)System.Enum.Parse(typeof(Act), act))))
                ?? name.Replace("|", "\n");
        }

        private Texture2D starTexture, starBackground;

        private void MakeStarTextures()
        {
            const int n = 32;
            starTexture = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            starBackground = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f, r = (i % 2 == 0 ? 0.46f : 0.19f) * n;
                poly[i] = new Vector2(n / 2f + Mathf.Cos(a) * r, n / 2f + 1f + Mathf.Sin(a) * r);
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    bool inside = false;
                    for (int i = 0, j = 9; i < 10; j = i++)
                        if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
                    starTexture.SetPixel(x, y, inside ? Color.white : new Color(1, 1, 1, 0));
                    bool disc = Vector2.Distance(p, new Vector2(n / 2f, n / 2f)) < n / 2f - 0.5f;
                    starBackground.SetPixel(x, y, disc ? new Color(0, 0, 0, 0.4f) : new Color(0, 0, 0, 0));
                }
            starTexture.Apply(); starBackground.Apply();
            GuiAtlas.Allow(starTexture); GuiAtlas.Allow(starBackground);
        }

        private void DrawPortalNames()
        {
            float px = UiText.Px(UiText.NameTag, WorldView.ScreenPixelsPerTile * WorldView.Zoom);
            foreach (var o in world.Objects)
            {
                if (o.Info == null || !o.Info.NexusPortal || string.IsNullOrEmpty(o.Name)) continue;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position));
                if (sp.z < 0) continue;
                var size = UiText.Measure(o.Name, UiText.NameTag, px);
                UiText.Draw(new Rect(sp.x - size.x / 2f, UnityEngine.Screen.height - sp.y + 3f, size.x + 4, size.y), o.Name, UiText.NameTag, Color.white, px);
            }
        }

        public static string OverheadName(WorldObject o)
        {
            if (o.Info == null) return null;
            if (o.Info.IsPlayer) return string.IsNullOrEmpty(o.Name) ? null : o.Name;
            if (!o.Info.ShowName) return null;
            return string.IsNullOrEmpty(o.Name) ? null : o.Name;
        }

        private void DrawPlayerNames()
        {
            if (starTexture == null) MakeStarTextures();
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            float namePx = UiText.Px(UiText.NameTag, tile);
            int bars = Options.Int("hpBars", 0);

            foreach (var o in world.Objects)
            {
                if (o == me || o.Dead || o.Unseen || OverheadName(o) == null || EntranceFx.Hiding(o)) continue;
                float k, below = 0.12f;
                if (CombatSystem.HasHpBar(o, me, bars, out k)) below += 0.25f * k;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(o.Position) - WorldView.Up * below);
                if (sp.z < 0) continue;
                if (!o.Info.IsPlayer)
                {
                    string shown = OverheadName(o);
                    var plain = UiText.Measure(shown, UiText.NameTag, namePx);
                    UiText.Draw(new Rect(sp.x - plain.x / 2f, UnityEngine.Screen.height - sp.y, plain.x + 4, plain.y), shown, UiText.NameTag, Color.white, namePx);
                    continue;
                }

                int stars;
                o.Stats.TryGetValue(StatsType.Stars, out stars);
                Color nameColor = Sidebar.PlayerNameColor(me, o, sidebar.IsLocked(o));

                var size = UiText.Measure(o.Name, UiText.NameTag, namePx);
                FrameLog.Site("names:measure");
                float star = Mathf.Max(8f, 0.24f * tile), gap = Mathf.Max(2f, 0.04f * tile), x = sp.x - (star + gap + size.x) / 2f, y = UnityEngine.Screen.height - sp.y;
                float sy = y + (size.y - star) / 2f;
                var old = GUI.color;
                GUI.color = Color.white; GuiBatch.DrawTexture(new Rect(x, sy, star, star), starBackground);
                GUI.color = Sidebar.StarColor(stars, data); GuiBatch.DrawTexture(new Rect(x + 1, sy + 1, star - 2, star - 2), starTexture);
                GUI.color = old;
                FrameLog.Site("names:stars");
                var tag = new NameTag { Box = new Rect(x + star + gap, y - 1, size.x + 4, size.y), Name = o.Name, Color = nameColor };
                tag.Title = Sidebar.ShownTitleOf(data, o);
                if (tag.Title.Length > 0)
                {
                    tag.TitlePx = namePx * 0.8f;
                    var ts = UiText.Measure(tag.Title, UiText.NameTag, tag.TitlePx);
                    tag.TitleBox = new Rect(sp.x - ts.x / 2f, y + size.y - 2f, ts.x + 4, ts.y);
                }
                nameTags.Add(tag);
            }
            for (int i = 0; i < nameTags.Count; i++)
            {
                var tag = nameTags[i];
                UiText.Draw(tag.Box, tag.Name, UiText.NameTag, tag.Color, namePx);
                if (tag.Title.Length > 0) UiText.Draw(tag.TitleBox, tag.Title, UiText.NameTag, new Color32(0xB4, 0xB4, 0xB4, 255), tag.TitlePx);
            }
            nameTags.Clear();
            FrameLog.Site("names:draw");
        }

        private struct NameTag { public Rect Box, TitleBox; public string Name, Title; public Color Color; public float TitlePx; }
        private readonly List<NameTag> nameTags = new List<NameTag>();

        private static void Bar(Rect r, float fraction, Color color, string text)
        {
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GuiBatch.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = color; GuiBatch.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(fraction), r.height), Texture2D.whiteTexture);
            GUI.color = old;
            TmpGui.Label(new Rect(r.x + 6, r.y, r.width, r.height), text);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
