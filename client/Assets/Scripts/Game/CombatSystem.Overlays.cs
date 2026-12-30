using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        internal static bool HasHpBar(WorldObject e, WorldObject me, int option, out float scale)
        {
            scale = 1f;
            if (e.Info == null || option == 3) return false;
            if (e.Info.IsPlayer) return e == me ? option == 0 || option == 1 || option == 4 : option == 4 || option == 5;
            if (option == 1 || option == 5 || e.Info.HealthBar < 0) return false;
            if (!e.Info.IsEnemy && e.Info.HealthBar <= 0) return false;
            if (e.Info.DrawOnGround) return false;
            if (Invisible(e)) return false;
            if (e.Info.IsEnemy && Invulnerable(e)) return false;
            if (e.Info.IsEnemy && (e.Info.NoMiniMap || e.Info.Invincible || HasInvincible(e))) return e.Info.HealthBar > 0;
            if (e.Info.IsEnemy && e.Info.Class == "Character") return true;
            if (e.Info.HealthBar > 0 || e.Info.IsEnemy) { scale = 1.25f; return true; }
            return false;
        }

        internal static bool Invisible(WorldObject e)
        {
            return e.ClearPicture || WorldView.SizePercent(e) <= 0f;
        }

        private static bool HasInvincible(WorldObject e)
        {
            int fx;
            return e.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & FxInvincible) != 0;
        }

        private static bool Invulnerable(WorldObject e)
        {
            int fx;
            return e.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & FxInvulnerable) != 0;
        }

        internal Rect BreathBarDrawn;
        internal Rect FrostBarDrawn;

        public void DrawOverlays(Camera cam)
        {
            BreathBarDrawn = new Rect();
            FrostBarDrawn = new Rect();
            var white = Texture2D.whiteTexture;
            var old = GUI.color;
            DrawStatusIcons(cam);
            DrawHexIcons(cam);
            FightPerf.Begin(FightPerf.Bars);
            int bars = Options.Int("hpBars", 0);
            bool dynamicHp = Options.Bool(OptionRows.HpColorsPlayerOption, true);
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            foreach (var e in world.Objects)
            {
                float k;
                if (e.Dead || e.Unseen) continue;
                bool hpBar = HasHpBar(e, host.Me, bars, out k);
                int breath = 0;
                bool breathBar = e == host.Me && e.Stats.TryGetValue(StatsType.OxygenBar, out breath);
                int frost = 0;
                bool frostBar = e == host.Me && e.Stats.TryGetValue(StatsType.Blizzard, out frost);
                if (frostBar && !breathBar) { breathBar = true; breath = frost; }
                else frostBar = false;
                if (!hpBar && !breathBar) continue;
                if (EntranceFx.Hiding(e)) continue;
                int hp, max;
                if (!e.Stats.TryGetValue(StatsType.HP, out hp) || !e.Stats.TryGetValue(StatsType.MaximumHP, out max) || max <= 0) continue;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) - WorldView.Up * (0.1f * k));
                if (sp.z < 0) continue;
                float w = 0.9f * tile * k, h = Mathf.Max(2f, 0.1f * tile * k), ring = Mathf.Max(1f, Mathf.Round(0.025f * tile * k));
                float x = sp.x - w / 2f, y = UnityEngine.Screen.height - sp.y;
                if (hpBar)
                {
                    int fxBar; e.Stats.TryGetValue(StatsType.Effects, out fxBar);
                    GUI.color = (fxBar & FxInCombat) != 0 ? HpBarCombat : Color.black;
                    GuiBatch.DrawTexture(new Rect(x - ring, y - ring, w + 2f * ring, h + 2f * ring), white);
                    GUI.color = HpBarBack; GuiBatch.DrawTexture(new Rect(x, y, w, h), white);
                    float hf = Mathf.Clamp01(hp / (float)max);
                    GUI.color = e == host.Me && dynamicHp ? (hf >= 0.5f ? HpBarFill : hf >= 0.2f ? HpBarHalf : HpBarLow) : HpBarFill;
                    GuiBatch.DrawTexture(new Rect(x, y, w * hf, h), white);
                }
                if (breathBar)
                {
                    float by = hpBar ? y + h + ring : y;
                    GUI.color = Color.black;
                    GuiBatch.DrawTexture(hpBar ? new Rect(x - ring, by, w + 2f * ring, h + ring) : new Rect(x - ring, by - ring, w + 2f * ring, h + 2f * ring), white);
                    GUI.color = BreathBarBack; GuiBatch.DrawTexture(new Rect(x, by, w, h), white);
                    GUI.color = frostBar ? FrostBarFill : BreathBarFill; GuiBatch.DrawTexture(new Rect(x, by, w * Mathf.Clamp01(breath / 100f), h), white);
                    BreathBarDrawn = new Rect(x, by, w, h);
                    if (frostBar) FrostBarDrawn = new Rect(x, by, w * Mathf.Clamp01(breath / 100f), h);
                }
            }
            FightPerf.End(FightPerf.Bars);
            FightPerf.Begin(FightPerf.Texts);

            float textPx = Mathf.Max(12f, UiText.Px(UiText.DamageNumber, WorldView.ScreenPixelsPerTile * WorldView.Zoom));
            var oldMatrix = GUI.matrix;
            foreach (var t in texts)
            {
                float age = Time.time - t.Born, scale, rise, glow;
                if (age < 0f) continue;
                TextPose(t.Kind, age, out scale, out rise, out glow);
                if (t.Follow != null && (t.Follow.Dead || t.Follow.Go == null)) t.Follow = null;
                if (t.Follow != null)
                {
                    t.Position = t.Follow.Position;
                    if (t.Follow.Renderer != null) t.Height = WorldView.SpriteHeight(t.Follow) + 0.2f;
                }
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(t.Position) + WorldView.Up * (t.Height + rise));
                float cx = sp.x + t.Offset.x * tile, cy = UnityEngine.Screen.height - sp.y - t.Offset.y * tile;
                var rect = new Rect(cx - 150, cy - 12, 300, 24);
                var tint = glow > 0f ? Color.Lerp(t.Color, new Color(1f, 1f, 1f, t.Color.a), glow * 0.6f) : t.Color;
                if (TmpGui.Enabled && !OldFight)
                {
                    TmpGui.Pop(scale, new Vector2(cx, cy));
                    UiText.Draw(rect, t.Text, UiText.DamageNumber, tint, textPx);
                    TmpGui.EndPop();
                    continue;
                }
                GUI.matrix = oldMatrix;
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx, cy));
                UiText.Draw(rect, t.Text, UiText.DamageNumber, tint, textPx);
            }
            GUI.matrix = oldMatrix;
            GUI.color = old;
            FightPerf.End(FightPerf.Texts);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
