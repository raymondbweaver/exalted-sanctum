using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private Sprite DeathNoticeIcon(int graveType)
        {
            ObjectInfo grave;
            if (data == null || WorldView.Current == null) return null;
            if (graveType > 0 && data.Objects.TryGetValue(graveType, out grave) && grave.Texture.IsValid) return WorldView.Current.PictureOfInfo(grave);
            return data.ObjectsById.TryGetValue("Gravestone 11", out grave) ? WorldView.Current.PictureOfInfo(grave) : null;
        }

        private sealed class DeathInfo
        {
            public string Killer, Name; public int Level, Fame, Shots, Hits, Potions; public ObjectInfo Class; public Sprite Picture; public float Started; public DateTime When;
            public int AccountLevel = AccountLevels.Default;
            public long AlxpBefore = -1, AlxpAfter = -1;
            public int BarLevelShown = -1;
            public FameDetails Details;
        }

        private void FetchFameDetails(DeathInfo info, int accountId, int charId)
        {
            var h = host; var p = apiPort;
            Offload.Run(() =>
            {
                for (int attempt = 0; attempt < 6; attempt++)
                {
                    Offload.Sleep(attempt == 0 ? 400 : 900);
                    try
                    {
                        var d = new AccountApi(h, p).GetFame(accountId, charId);
                        mainThread.Enqueue(() => info.Details = d);
                        return;
                    }
                    catch (Exception) { }
                }
            });
        }
        private DeathInfo dead;

        private readonly DeathUi.View deathView = new DeathUi.View();

        private void DrawDeath()
        {
            float W = UnityEngine.Screen.width, H = UnityEngine.Screen.height;
            Cursor.visible = true;
            float t = Time.time - dead.Started;
            var old = GUI.color;
            float tint = Mathf.Clamp01((t - 0.5f) / 0.7f);
            DeathUi.Fill(new Rect(0, 0, W, H), new Color(0.16f, 0.0f, 0.03f, 0.68f * tint));
            float gh = 148.5f * H / DeathUi.CanvasH;
            var grad = DeathUi.Tex("pause_gradient");
            if (grad != null)
            {
                GUI.color = new Color(1f, 1f, 1f, tint);
                GuiBatch.DrawTexture(new Rect(8, H - gh, W - 16, gh), grad, ScaleMode.StretchToFill);
                GuiBatch.DrawTextureWithTexCoords(new Rect(8, 0, W - 16, gh), grad, new Rect(0, 1, 1, -1));
                GUI.color = old;
            }
            float m = 6f, th = 2f; var frame = new Color(0.8f, 0.1f, 0.12f, tint);
            DeathUi.Fill(new Rect(m, m, W - 2 * m, th), frame); DeathUi.Fill(new Rect(m, H - m - th, W - 2 * m, th), frame);
            DeathUi.Fill(new Rect(m, m, th, H - 2 * m), frame); DeathUi.Fill(new Rect(W - m - th, m, th, H - 2 * m), frame);
            var deco = DeathUi.Tex("death_deco");
            if (deco != null)
            {
                float dh = 32f * H / DeathUi.CanvasH;
                DeathUi.Sliced(new Rect(8, 8, W - 16, dh), "death_deco", new Color(1f, 1f, 1f, tint));
                GuiBatch.DrawTextureWithTexCoords(new Rect(8, H - 8 - dh, W - 16, dh), deco, new Rect(0, 1, 1, -1));
            }

            float k = H / DeathUi.CanvasH, cw = W / k;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            var mouse = MenuUi.Mouse;
            float cx = cw / 2f;
            var v = deathView;
            v.Title = "You died!"; v.Killed = DeathUi.KilledLine(dead.When, dead.Killer);
            v.Info = dead.Name + ", Level " + dead.Level + " " + (dead.Class != null ? dead.Class.ClassName : "");
            v.Details = dead.Details; v.Loading = dead.Details == null; v.Total = dead.Details != null ? dead.Details.TotalFame : dead.Fame;
            float shown = Mathf.Lerp(0f, v.Total, Mathf.Clamp01((t - 1.7f) / 0.9f));
            float first = Mathf.Clamp01(t / 0.2f);
            var fade = new[] { first, Mathf.Clamp01((t - 1.6f) / 0.5f), Mathf.Clamp01((t - 1.7f) / 0.3f), first };
            DeathUi.DrawBody(v, cw, false, fade, shown, mouse, (r, a) =>
            {
                if (dead.Class == null || !dead.Class.Texture.IsValid) return;
                var sp = dead.Picture ?? sheets.Get(dead.Class.Texture.Sheet, dead.Class.Texture.Index);
                if (sp != null) { GUI.color = new Color(1f, 1f, 1f, a); GuiBatch.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit); GUI.color = old; }
            });
            DrawDeathAccountBar(dead, t, first);
            bool open = deathView.Expanded;
            float shift = 0f;
            float tail = Mathf.Clamp01((t - 3.5f) / 0.5f);
            if (tail <= 0f) { GUI.matrix = matrix; return; }

            var alive = new List<ExaltedSanctum.Protocol.CharacterInfo>();
            if (account != null) foreach (var c in account.Characters) if (!c.Dead) alive.Add(c);
            var white = new Color(1f, 1f, 1f, tail);
            if (open) { }
            else if (alive.Count > 0)
            {
                DeathUi.Label(new Rect(0, 404f + shift - 10, cw, 20), "Continue with:", 18, new Color(0.79f, 0.78f, 0.79f, tail));
                float cell = 56f, icon = 44f, viewW = Mathf.Min(cw - 200f, alive.Count * cell), startX = cx - viewW / 2f, y0 = 452f + shift;
                float max = Mathf.Max(0f, alive.Count * cell - viewW);
                var strip = new Rect(startX, y0 - 30f, viewW, 60f);
                if (strip.Contains(mouse) && Event.current.type == EventType.ScrollWheel) { deathStrip = Mathf.Clamp(deathStrip + Event.current.delta.y * 20f, 0f, max); Event.current.Use(); }
                deathStrip = Mathf.Clamp(deathStrip, 0f, max);
                if (max > 0f)
                {
                    var track = new Rect(strip.x, strip.yMax - 2.5f, strip.width, 10f);
                    float hw = Mathf.Max(20f, track.width * viewW / (alive.Count * cell));
                    deathStrip = ScrollDrag.Update("death.strip", track, ScrollDrag.Handle(track, hw, deathStrip, max, false), deathStrip, max, viewW, false, mouse);
                    DeathUi.Sliced(track, "attributes_stats_list_dynamic", new Color32(0x32, 0x32, 0x32, (byte)(255 * tail)));
                    DeathUi.Sliced(ScrollDrag.Handle(track, hw, deathStrip, max, false), "attributes_stats_list_dynamic", new Color32(0xB3, 0xB3, 0xB3, (byte)(255 * tail)));
                }
                string hover = null; hoverChar = null;
                GUI.BeginGroup(strip);
                for (int i = 0; i < alive.Count; i++)
                {
                    var r = new Rect(i * cell + (cell - icon) / 2f - deathStrip, (strip.height - icon) / 2f, icon, icon);
                    bool over = (strip.Contains(mouse) && new Rect(strip.x + r.x, strip.y + r.y, r.width, r.height).Contains(mouse)) || i == deathHoverForced;
                    GUI.color = new Color(1f, 1f, 1f, tail * (over ? 1f : 0.9f));
                    ObjectInfo info; data.Objects.TryGetValue(alive[i].ObjectType, out info);
                    DrawCharacterBox(r, alive[i], info);
                    GUI.color = old;
                    if (over) { hover = (info != null ? info.ClassName : "") + " " + LevelOrFame(alive[i].Level, alive[i].Fame); hoverChar = alive[i]; hoverAt = new Vector2(strip.x + r.center.x, strip.y); }
                    if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { DeathAudioLeave(); StartPlaying(alive[i].Id, -1); Event.current.Use(); }
                }
                GUI.EndGroup();
                if (hover != null) DeathUi.Label(new Rect(0, y0 + 34f, cw, 18), hover, 16, new Color(0.85f, 0.85f, 0.85f, tail));
            }
            else
            {
                DeathUi.Label(new Rect(0, 404f + shift - 12, cw, 24), "Continue by starting a new Character.", 18, white);
                var arrow = DeathUi.Tex("death_fame_arrow");
                if (arrow != null) { GUI.color = white; GUIUtility.RotateAroundPivot(180f, new Vector2(cx, 444f + shift)); GuiBatch.DrawTexture(new Rect(cx - 5f, 440f + shift, 10, 8), arrow); GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f)); GUI.color = old; }
            }
            float by = 514f + shift;
            if (DeathUi.Button(new Rect(cx - 93, by - 15, 186, 30), "New Character", "button_primary", mouse, tail)) { DeathAudioLeave(); dead = null; RefreshAccount(); creating = true; createClass = -1; screen = Screen.Characters; }
            else if (DeathUi.Button(new Rect(cx - 93, by + 25, 186, 30), "Legends", "button_secondary", mouse, tail)) { OpenLegends(); }
            GUI.matrix = matrix;
            DrawDeathCard();
        }
        private void DrawDeathAccountBar(DeathInfo d, float t, float fade)
        {
            const float start = 2.6f, levelsPerSecond = 0.5f;
            var track = Sidebar.AccountTrack;
            int level = d.AccountLevel;
            float frac = 0f;
            long into = 0, span = 0;
            bool points = d.AlxpAfter >= 0 && track.MaxLevel > 0;
            if (points)
            {
                float from = DeathBarPos(track, d.AlxpBefore), to = DeathBarPos(track, d.AlxpAfter);
                float pos = to <= from ? to : Mathf.Min(to, from + Mathf.Max(0f, t - start) * levelsPerSecond);
                level = Mathf.Min(track.MaxLevel, Mathf.FloorToInt(pos + 1e-4f));
                frac = level >= track.MaxLevel ? 1f : Mathf.Clamp01(pos - level);
                span = level >= track.MaxLevel ? 0 : track.Threshold(level + 1) - track.Threshold(level);
                into = pos >= to - 1e-4f ? Math.Max(0, d.AlxpAfter - track.Threshold(level)) : (long)(frac * span);
                if (d.BarLevelShown < 0) d.BarLevelShown = Mathf.FloorToInt(from + 1e-4f);
                if (level > d.BarLevelShown) { d.BarLevelShown = level; AudioManager.Play("loot_appears"); DeathBarCrossed = true; }
            }
            var bar = new Rect(165.8f - 97.8f, 45.3f - 16.25f, 195.6f, 32.5f);
            var white = new Color(1f, 1f, 1f, fade);
            Hud.AtlasSliced(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), "gui_bar_border", new Color32(0xF5, 0xC9, 0x09, (byte)(255 * fade)));
            Hud.AtlasSliced(bar, "gui_bar_empty", new Color32(0x49, 0x49, 0x49, (byte)(255 * fade)));
            if (frac > 0f)
                Hud.AtlasSliced(new Rect(bar.x, bar.y + 0.8f, bar.width * frac, bar.height - 1.6f), "gui_bar_masked", new Color32(0xCF, 0x97, 0x27, (byte)(255 * fade)));
            var icon = new Rect(bar.x - 22f - 20f, bar.center.y + 0.5f - 20f, 40f, 40f);
            var next = new Rect(bar.xMax + 22f - 20f, icon.y, 40f, 40f);
            Hud.AtlasIconTinted(icon, "campaign_tierIcon", white);
            Hud.AtlasIconTinted(next, "campaign_tierIcon_locked", white);
            DeathUi.Label(icon, level.ToString(System.Globalization.CultureInfo.InvariantCulture), 18, white);
            DeathUi.Label(next, (level + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), 18, white);
            string label = points && span > 0 ? DeathBarNumber(into) + "/" + DeathBarNumber(span) : "";
            if (label.Length > 0) DeathUi.Label(new Rect(bar.x + 2f, bar.center.y - 1f - 10f, bar.width - 4f, 20f), label, 16, white);
            DeathUi.Label(new Rect(bar.center.x - 74f, bar.yMax + 2f, 148f, 20f), "Account Level", 18, white);
            if (d.BarLevelShown >= 0 && level > Mathf.FloorToInt(DeathBarPos(track, d.AlxpBefore) + 1e-4f))
                DeathUi.Label(new Rect(bar.center.x - 103.95f, bar.yMax + 35.1f - 10.25f, 207.9f, 20.5f), "New Reward Unlocked!", 18, new Color(1f, 0.8f, 0.1f, fade));
            DeathAccountBarForCheck = bar; DeathAccountLevelsForCheck = level + ">" + (level + 1); DeathAccountPointsForCheck = label; DeathAccountFillForCheck = frac;
        }

        private static float DeathBarPos(AccountLevelTrack track, long alxp)
        {
            int level = track.LevelFor(alxp);
            long into, span;
            track.Progress(alxp, out into, out span);
            return span > 0 ? level + (float)into / span : level;
        }

        internal static string DeathBarNumber(long v)
        {
            return v >= 100000 ? (v / 1000).ToString(System.Globalization.CultureInfo.InvariantCulture) + "K" : v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        internal Rect DeathAccountBarForCheck;
        internal string DeathAccountLevelsForCheck = "";
        internal string DeathAccountPointsForCheck = "";
        internal float DeathAccountFillForCheck;
        internal bool DeathBarCrossed;

        private float deathStrip;
        private ExaltedSanctum.Protocol.CharacterInfo hoverChar; private Vector2 hoverAt;
        private int deathHoverForced = -1;

        private void DrawDeathCard()
        {
            var c = hoverChar; hoverChar = null;
            if (c == null || account == null) return;
            charsPanel.DrawCardAt(c, account, new Vector2(hoverAt.x - 191f, hoverAt.y - 262f - 12f));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
