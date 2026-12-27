using System;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        public const float BossCellW = 125f, BossCellH = 24f, BossGapX = 48f, BossGapY = 40f, BossPadRight = 44f, BossPadTop = 24f, BossLeftLimit = 230f;
        public const float BossFadeSeconds = 0.3f, BossTrailWait = 0.35f, BossTrailDrain = 1.75f;
        private static readonly Color32 BossGold = new Color32(0xFF, 0xC0, 0x00, 255), BossBlue = new Color32(0x5C, 0x6D, 0xFE, 255),
            FillGreen = new Color32(0x87, 0xDA, 0x3E, 255), FillOrange = new Color32(0xFF, 0x80, 0x10, 255), FillRed = new Color32(0xDE, 0x38, 0x3D, 255),
            FillBlue = new Color32(0x24, 0x3E, 0xFE, 255), BarBack = new Color32(0x4C, 0x4C, 0x4C, 255),
            BossNumbers = new Color32(0xF6, 0xEA, 0x0B, 255);

        private static Color BossFill(float f, bool shielded)
        {
            if (shielded) return FillBlue;
            if (!Options.Bool(OptionRows.HpColorsBossOption, true)) return new Color32(0xFA, 0x4D, 0x53, 255);
            return f >= 0.5f ? FillGreen : f >= 0.2f ? FillOrange : FillRed;
        }
        private const string IconSheet = "exaltLofiInterface2";
        private const int InvIconCell = 0x11;
        private const int FxStunImmune = 1 << 11, FxArmorBrokenImmune = 1 << 16, FxStasisImmune = 1 << 22, FxInvincible = 1 << 23, FxInvulnerable = 1 << 24;
        private const int Fx2SlowedImmune = 1 << 0, Fx2DazedImmune = 1 << 1, Fx2ParalyzedImmune = 1 << 2, Fx2CurseImmune = 1 << 7;

        private sealed partial class QuestBar
        {
            public bool Shown;
            public float ShownAt, Counted;
            public float Damage, LastFill, Wait;
            public int Frame = -1;
        }

        internal static bool BossBarShows(WorldObject boss, WorldObject me)
        {
            return boss != null && boss.Info != null && me != null && Stat(boss, StatsType.MaximumHP) > 0
                && Vector2.Distance(boss.Position, me.Position) <= boss.Info.BossRadius;
        }

        internal static Rect BossCell(int k, float gameW)
        {
            int perRow = Mathf.Max(1, Mathf.FloorToInt((gameW - BossLeftLimit - BossPadRight + BossGapX) / (BossCellW + BossGapX)));
            int col = k % perRow, row = k / perRow;
            return new Rect(gameW - BossPadRight - BossCellW - col * (BossCellW + BossGapX), BossPadTop + row * (BossCellH + BossGapY), BossCellW, BossCellH);
        }

        internal readonly System.Collections.Generic.List<Rect> BossCellsShown = new System.Collections.Generic.List<Rect>();

        public void DrawBossBars(Func<int, WorldObject> find, WorldObject me, float gameW)
        {
            int k = 0;
            if (Event.current.type == EventType.Repaint) BossCellsShown.Clear();
            for (int i = 0; i < questBars.Count; i++)
            {
                var q = questBars[i];
                var boss = find(q.Id);
                if (boss == null || boss.Info == null) { q.Shown = false; q.LastInRange = float.NegativeInfinity; continue; }
                bool inRange = BossBarShows(boss, me);
                if (inRange) q.LastInRange = Time.time;
                if (!BarVisible(inRange, q.LastInRange, Time.time) || Stat(boss, StatsType.MaximumHP) <= 0)
                {
                    if (q.Frame != Time.frameCount) { q.Frame = Time.frameCount; q.Shown = false; }
                    continue;
                }
                var cell = BossCell(k++, gameW);
                DrawBossBar(boss, q, cell);
                if (Event.current.type == EventType.Repaint) BossCellsShown.Add(cell);
            }
        }

        internal static bool BossShielded(WorldObject boss) { return boss.Info != null && boss.Info.Invincible || (Stat(boss, StatsType.Effects) & (FxInvincible | FxInvulnerable)) != 0; }

        private void StepBossBar(QuestBar q, int hp, int max)
        {
            if (q.Frame == Time.frameCount) return;
            q.Frame = Time.frameCount;
            float dt = Time.deltaTime;
            if (!q.Shown) { q.Shown = true; q.ShownAt = Time.time; q.Counted = 0f; q.Damage = q.LastFill = 0f; q.Wait = 0f; }
            bool counting = q.Counted < hp;
            if (counting) q.Counted = Mathf.Min(hp, q.Counted + max / 2f * dt);
            float f = Mathf.Clamp01((counting ? q.Counted : hp) / (float)max);
            if (counting) { q.Damage = q.LastFill = f; return; }
            if (f < q.LastFill) q.Wait = BossTrailWait;
            else if (q.Damage <= f) q.Damage = f;
            q.LastFill = f;
            q.Wait -= dt;
            if (q.Wait < 0f && q.Damage > f) q.Damage = Mathf.Max(f, q.Damage - BossTrailDrain * dt);
        }

        private void DrawBossBar(WorldObject boss, QuestBar q, Rect bar)
        {
            int hp = Stat(boss, StatsType.HP), max = Stat(boss, StatsType.MaximumHP);
            StepBossBar(q, hp, max);
            int shownHp = q.Counted < hp ? Mathf.RoundToInt(q.Counted) : hp;
            float f = Mathf.Clamp01(shownHp / (float)max);
            bool shielded = BossShielded(boss);
            var state = shielded ? BossBlue : BossGold;
            float a = Mathf.Clamp01((Time.time - q.ShownAt) / BossFadeSeconds);
            var old = GUI.color; GUI.color = new Color(old.r, old.g, old.b, old.a * a);
            AtlasSliced(new Rect(bar.x - 2f, bar.y - 2f, bar.width + 4f, bar.height + 4f), "gui_bar_border", state);
            AtlasSliced(bar, "gui_bar_empty", BarBack);
            FrameLog.Site("bossbar:back");
            var area = new Rect(bar.x, bar.y + 0.8f, bar.width, bar.height - 1.6f);
            AtlasFilled(area, "gui_bar_masked", q.Damage, Color.white);
            AtlasFilled(area, "gui_bar_masked", f, BossFill(f, shielded));
            FrameLog.Site("bossbar:fill");
            if (q.Text == null || q.TextHp != shownHp || q.TextMax != max) { q.TextHp = shownHp; q.TextMax = max; q.Text = UiNumbers.Of(shownHp) + "/" + UiNumbers.Of(max); }
            HudArt.Text(new Rect(bar.x + 2f, bar.center.y - 10f + 1f, bar.width - 4f, 20f), q.Text, 18f, BossNumbers, TextAnchor.MiddleCenter, HudArt.Look.Numbers, 12f);
            FrameLog.Site("bossbar:hp");
            var c = new Vector2(bar.xMax + 11.6f + boss.Info.BossX, bar.center.y - boss.Info.BossY);
            AtlasIconTinted(new Rect(c.x - 24f, c.y - 0.7f - 23.7f, 48f, 47.4f), "gui_bar_portrait", state);
            FrameLog.Site("bossbar:diamond");
            Portrait(new Rect(c.x - 15f, c.y - 15f, 30f, 30f), boss);
            FrameLog.Site("bossbar:portrait");
            if (shielded) SheetIcon(new Rect(bar.xMax + 11.6f - 12f, bar.center.y + 22f - 12f, 24f, 24f), InvIconCell);
            HudArt.Text(new Rect(bar.x, bar.yMax + 2f, bar.width, 20f), !string.IsNullOrEmpty(boss.Info.DisplayId) ? boss.Info.DisplayId : boss.Info.Id, 20f, Color.white, TextAnchor.MiddleRight, HudArt.Look.Numbers, 14f);
            DrawImmunities(boss, bar);
            GUI.color = old;
        }

        private static readonly int[] ImmunityCells = { 0x37, 0x3A, 0x2C, 0x36, 0x01, 0x3F, 0x2D };
        private readonly bool[] immunities = new bool[7];

        internal static void BossImmunities(WorldObject boss, bool[] has)
        {
            int fx = Stat(boss, StatsType.Effects), fx2 = Stat(boss, StatsType.Effects2);
            var i = boss.Info;
            has[0] = (fx & FxArmorBrokenImmune) != 0;
            has[1] = (fx2 & Fx2CurseImmune) != 0;
            has[2] = (fx2 & Fx2DazedImmune) != 0 || (i != null && i.DazedImmune);
            has[3] = (fx2 & Fx2ParalyzedImmune) != 0 || (i != null && i.ParalyzeImmune);
            has[4] = (fx2 & Fx2SlowedImmune) != 0 || (i != null && i.SlowImmune);
            has[5] = (fx & FxStasisImmune) != 0 || (i != null && i.StasisImmune);
            has[6] = (fx & FxStunImmune) != 0 || (i != null && i.StunImmune);
        }

        private void DrawImmunities(WorldObject boss, Rect bar)
        {
            BossImmunities(boss, immunities);
            float x = bar.x, y = bar.y - 12f - 8f;
            for (int n = 0; n < immunities.Length; n++)
            {
                if (!immunities[n]) continue;
                var r = new Rect(x, y, 16f, 16f);
                AtlasIconTinted(r, "ImmunituesBackground", Color.white);
                SheetIcon(new Rect(r.x, r.y - 0.6f, 16f, 16f), ImmunityCells[n]);
                x += 16f + 3f;
            }
        }

        private void SheetIcon(Rect r, int cell)
        {
            var sp = sheets.Get(IconSheet, cell);
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect;
            GuiBatch.DrawTextureWithTexCoords(r, t, new Rect(tr.x / t.width, tr.y / t.height, tr.width / t.width, tr.height / t.height));
        }

        internal static void AtlasIconTinted(Rect r, string name, Color tint)
        {
            var old = GUI.color; GUI.color = old * tint;
            AtlasIcon(r, name);
            GUI.color = old;
        }

        private static void AtlasFilled(Rect r, string name, float fraction, Color tint)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            fraction = Mathf.Clamp01(fraction);
            if (sp == null || fraction <= 0f) return;
            var t = sp.texture; var tr = sp.textureRect;
            var old = GUI.color; GUI.color = old * tint;
            GuiBatch.DrawTextureWithTexCoords(new Rect(r.x, r.y, r.width * fraction, r.height), t, new Rect(tr.x / t.width, tr.y / t.height, tr.width * fraction / t.width, tr.height / t.height));
            GUI.color = old;
        }

        internal static void AtlasSliced(Rect r, string name, Color tint) { AtlasSlicedScaled(r, name, tint, 1f); }

        private static readonly float[] sliceXs = new float[4], sliceYs = new float[4], sliceUs = new float[4], sliceVs = new float[4];

        private static void AtlasSlicedScaled(Rect r, string name, Color tint, float k)
        {
            var sp = ExaltedSanctum.UI.UiAtlas.Get(name);
            if (sp == null) return;
            var t = sp.texture; var tr = sp.textureRect; var b = sp.border;
            float u = 100f / sp.pixelsPerUnit * k;
            float l = b.x * u, bo = b.y * u, rr = b.z * u, tp = b.w * u;
            float sx = l + rr > r.width ? r.width / (l + rr) : 1f, sy = bo + tp > r.height ? r.height / (bo + tp) : 1f;
            l *= sx; rr *= sx; bo *= sy; tp *= sy;
            float[] xs = sliceXs, ys = sliceYs, us = sliceUs, vs = sliceVs;
            xs[0] = r.x; xs[1] = r.x + l; xs[2] = r.xMax - rr; xs[3] = r.xMax;
            ys[0] = r.y; ys[1] = r.y + tp; ys[2] = r.yMax - bo; ys[3] = r.yMax;
            us[0] = tr.x; us[1] = tr.x + b.x; us[2] = tr.xMax - b.z; us[3] = tr.xMax;
            vs[0] = tr.yMax; vs[1] = tr.yMax - b.w; vs[2] = tr.y + b.y; vs[3] = tr.y;
            var old = GUI.color; GUI.color = old * tint;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var cell = new Rect(xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j]);
                    if (cell.width <= 0.01f || cell.height <= 0.01f) continue;
                    GuiBatch.DrawTextureWithTexCoords(cell, t, new Rect(us[i] / t.width, vs[j + 1] / t.height, (us[i + 1] - us[i]) / t.width, (vs[j] - vs[j + 1]) / t.height));
                }
            GUI.color = old;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
