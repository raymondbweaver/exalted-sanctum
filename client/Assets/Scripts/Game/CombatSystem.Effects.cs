using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {

        public void HitSparks(Vector2 at, int count, Color color) { world.Fx.HitSparks(at, count, color); }

        public void Explosion(Vector2 at, Color color) { world.Fx.Explosion(at, color); }

        private readonly Dictionary<Sprite, Color32[]> spriteColours = new Dictionary<Sprite, Color32[]>();
        private static readonly Color32[] NoColours = new Color32[0];

        private Color32[] ColoursOf(Sprite sp)
        {
            if (sp == null) return NoColours;
            Color32[] pix;
            if (spriteColours.TryGetValue(sp, out pix)) return pix;
            pix = NoColours;
            if (sp.texture != null && sp.texture.isReadable)
            {
                var r = sp.textureRect;
                var all = sp.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
                var list = new List<Color32>();
                foreach (var c in all) if (c.a > 0f) { Color32 c32 = c; c32.a = 255; list.Add(c32); }
                pix = list.ToArray();
            }
            spriteColours[sp] = pix;
            return pix;
        }

        private Color32[] ColoursOf(WorldObject o)
        {
            Sprite sp = o.BaseSprite;
            if (sp == null && o.Info != null) { var t = o.Info.TextureFor(o.Id); if (t.IsValid) sp = sheets.Get(t.Sheet, t.Index); }
            if (sp == null && o.Renderer != null) sp = o.Renderer.sprite;
            return ColoursOf(sp);
        }

        private static Color Pick(Color32[] pix, ObjectInfo blood)
        {
            if (blood != null && blood.BloodProb > 0f && Random.value < blood.BloodProb) return blood.BloodColor;
            return pix[Random.Range(0, pix.Length)];
        }

        private void HitEffect(Vector2 at, Color32[] pix, ObjectInfo blood, float size, int count, float angle, float speed)
        {
            if (pix.Length == 0) return;
            var back = new Vector2(Mathf.Cos(angle + Mathf.PI), Mathf.Sin(angle + Mathf.PI)) * (speed / 600f);
            for (int i = 0; i < count; i++)
                world.Fx.Fleck(at, size, 0.2f + 0.1f * Random.value, Pick(pix, blood), back + new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 0.4f);
        }

        private void ExplosionEffect(Vector2 at, Color32[] pix, ObjectInfo blood, float size, int count)
        {
            if (pix.Length == 0) return;
            bool low = Particles.LowQuality;
            if (low) count = 2;
            for (int i = 0; i < count; i++)
                world.Fx.Fleck(at, size, low ? 0.05f + 0.1f * Random.value : 0.2f + 0.1f * Random.value, Pick(pix, blood), new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 8f);
        }

        public const string NoEnemyParticlesOption = "noEnemyParticles", NoPlayerHitParticlesOption = "noPlayerHitParticles";

        public void DamageEffect(WorldObject target, bool killed, bool byShot, float shotAngle, float shotSpeed)
        {
            if (target == null) return;
            bool player = target.Info != null && target.Info.IsPlayer;
            if (killed && !player) Hud.JourneyEnemyDied();
            if (Options.Bool(player ? NoPlayerHitParticlesOption : NoEnemyParticlesOption, false)) return;
            var pix = ColoursOf(target);
            float size = WorldView.SizePercent(target);
            if (killed) ExplosionEffect(target.Position, pix, target.Info, size, 30);
            else if (byShot) HitEffect(target.Position, pix, target.Info, size, 10, shotAngle, shotSpeed);
            else ExplosionEffect(target.Position, pix, target.Info, size, 10);
        }

        public void LevelUpEffect(WorldObject owner) { world.Fx.LevelUp(owner); }

        public void OnAoe(AOEPacket p)
        {
            if (Options.Bool(OptionRows.NoAoeOption, false)) return;
            world.Fx.Aoe(new Vector2(p.Position.X, p.Position.Y), p.Radius, p.Color);
        }

        public void OnShowEffect(ShowEffectPacket p, WorldObject target)
        {
            if (TrailDrawn(p)) return;
            world.Fx.ShowEffect(p, target);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
