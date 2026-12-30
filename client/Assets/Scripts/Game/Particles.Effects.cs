using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Particles
    {

        public void Spark(Vector2 at, float size, float life, Color c, float z = 0f, float drift = 0f)
        {
            var p = New(Kind.Free, at, size, life, c);
            if (p == null) return;
            p.Z = z; p.Shrink = true;
            if (drift > 0f) p.Vel = new Vector2(Spread(drift), Spread(drift));
        }

        public void Dot(Vector2 a, Vector2 b, float size, float life, Color c, bool arc = false) { NewDot(a, b, size, life, c, arc); }

        private P NewDot(Vector2 a, Vector2 b, float size, float life, Color c, bool arc = false)
        {
            var p = New(Kind.Dot, a, size, life, c);
            if (p == null) return null;
            p.A = a; p.B = b; p.Arc = arc; p.TrailLife = arc ? 0.4f : 0.6f;
            return p;
        }

        public void Line(Vector2 a, Vector2 b, Color c)
        {
            int n = LowQuality ? 5 : 30;
            for (int i = 0; i < n; i++) Spark(Vector2.Lerp(a, b, i / (float)n), 100f, 0.7f, c, 0.5f, 1f);
        }

        public void Lightning(Vector2 a, Vector2 b, float size, Color c)
        {
            float dist = Vector2.Distance(a, b);
            int n = Mathf.Max(1, (int)(dist * 3f));
            for (int i = 0; i < n; i++)
            {
                float k = Mathf.Min(i, n - i), jitter = dist / 200f * k;
                Spark(Vector2.Lerp(a, b, i / (float)n) + new Vector2(Random.Range(-jitter, jitter), Random.Range(-jitter, jitter)), size, 1f - i / (float)n * 0.9f, c, 0.5f);
            }
        }

        public void DashTrail(Color c, Vector2 start, Vector2 end)
        {
            foreach (int size in new[] { 20, 100, 500 }) Lightning(end, start, size, c * Random.Range(0.9f, 1.1f));
            Lightning(end, start, 200, new Color(0.8f, 0.8f, 0.8f, 0.8f));
            Line(end, start, c);
        }

        public void Ring(Vector2 c, float r, int n, float size, float life, Color col, bool inward = false, float lifeRand = 0f, float innerFrac = 0f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float l = life + Random.value * lifeRand;
                if (inward) Dot(c + dir * r, c, size, l, col); else Dot(c + dir * r * innerFrac, c + dir * r, size, l, col);
            }
        }

        public void Aoe(Vector2 at, float radius, int rgb = 0xFF0000)
        {
            if (rgb == -1) return;
            var col = new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
            float r = AoeRadius(radius);
            int n = AoeSpokes(r);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2f * Mathf.PI / n;
                if (NewDot(at, at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, 40f, 0.2f, col) == null) return;
            }
        }

        internal static float AoeRadius(float radius) { return radius >= 5f ? 5f : radius <= 0f ? 0.1f : radius; }
        internal static int AoeSpokes(float radius) { return System.Convert.ToInt32(2f * radius) + 4; }

        public void HitSparks(Vector2 at, int count, Color color)
        {
            for (int i = 0; i < count; i++) Spark(at, 70f, 0.2f + 0.1f * Random.value, color, 0.5f, 1.6f);
        }

        public void Explosion(Vector2 at, Color color)
        {
            for (int i = 0; i < 30; i++) Spark(at, 90f, 0.2f + 0.1f * Random.value, i % 3 == 0 ? Color.white : color, 0.5f, 2.2f);
        }

        public void Fleck(Vector2 at, float size, float life, Color c, Vector2 vel)
        {
            var p = New(Kind.Free, at, size, life, c, true);
            if (p == null) return;
            p.Z = 0.5f; p.Vel = vel; p.Shrink = false;
        }

        public void LevelUp(WorldObject owner) { LevelUp(owner, new Color(0f, 1f, 0f)); }

        public void LevelUp(WorldObject owner, Color color)
        {
            if (owner == null) return;
            for (int k = 0; k < 2; k++)
                for (int i = 0; i < 20; i++)
                {
                    var p = New(Kind.Helix, owner.Position, 100f, 2f, color);
                    if (p == null) return;
                    p.Follow = owner; p.Index = i; p.Angle = k * Mathf.PI;
                }
        }

        private static Color FromPacket(ShowEffectPacket p)
        {
            if (p.A == 0 && p.R == 0 && p.G == 0 && p.B == 0) return new Color32(255, 255, 255, 255);
            return new Color32(p.R, p.G, p.B, 255);
        }

        private static void FlashOn(WorldObject o, Color c, float period, float cycles, float start, bool blink = false)
        {
            if (o == null) return;
            o.ColorFlashBlink = blink;
            o.ColorFlashColor = c; o.ColorFlashPeriod = Mathf.Max(0.02f, period);
            o.ColorFlashStart = start; o.ColorFlashEnd = start + o.ColorFlashPeriod * Mathf.Min(cycles, 100000f);
        }

        private void Heal(WorldObject target, Color col)
        {
            for (int i = 0; i < 10; i++)
            {
                var q = New(Kind.Heal, target.Position, (3 + Random.Range(0, 5)) * 20f, 1f, col);
                if (q == null) break;
                q.Follow = target; q.Angle = 2f * Mathf.PI * i / 10f; q.Radius = 0.3f + 0.4f * Random.value;
                q.Z = Random.value * 0.3f; q.Rise = (0.1f + 0.1f * Random.value) * 8f;
            }
        }

        private P OnCircle(WorldObject o, float angle, float r0, float r1, float size, float life, Color c, float delay = 0f)
        {
            var q = New(Kind.Swirl, o.Position, size, life, c);
            if (q == null) return null;
            q.Follow = o; q.Angle = angle; q.Radius = r0; q.Dist = (r0 - r1) / life; q.Born += delay;
            return q;
        }

        public void ShowEffect(ShowEffectPacket p, WorldObject target)
        {
            Vector2 a = new Vector2(p.PosA.X, p.PosA.Y), b = new Vector2(p.PosB.X, p.PosB.Y);
            Vector2 at = target != null ? target.Position : a;
            var col = FromPacket(p);
            float now = Time.time;
            var white = Color.white;
            switch (p.EffectType)
            {
                case 1:
                    if (target == null) return;
                    Heal(target, col);
                    break;
                case 2:
                    bool lowTp = LowQuality;
                    for (int i = 0; i < (lowTp ? 10 : 20); i++)
                    {
                        float an = 2f * Mathf.PI * Random.value, rr = 0.7f * Random.value;
                        var q = New(Kind.Free, a + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * rr, 50f, lowTp ? 0.005f + 0.5f * Random.value : 0.5f + Random.value, new Color(0f, 0f, 1f));
                        if (q == null) break;
                        q.Rise = 0.8f;
                    }
                    break;
                case 3:
                    for (int i = 0; i < 5; i++)
                    {
                        var q = New(Kind.Stream, a, (int)(20f * (3f + 5f * Random.value)), 1.5f + 3f * Random.value, col);
                        if (q == null) break;
                        q.A = a; q.B = b; q.Z = 1.85f; q.Period = 0.25f + 0.5f * Random.value;
                    }
                    break;
                case 4:
                    Dot(target != null ? at : b, a, 0f, p.Duration > 0f ? p.Duration : 1.5f, col, true);
                    break;
                case 5:
                case 20:
                    if (target == null) { WaitForTarget(p); return; }
                    Ring(at, p.PosA.X, System.Convert.ToInt32(2f * p.PosA.X + 4f), 200f, 0.2f, col);
                    if (target.Info != null && target.Info.Class == "Pet") target.SetAttack(target.Facing, CharAnim.EnemyAttackMs);
                    break;
                case 6:
                    if (target == null) return;
                    for (int i = 0; i < 10; i++) Spark(at, 100f, 0.4f, col, 0.75f, 4f);
                    break;
                case 7:
                    if (target == null) return;
                    Line(at, a, col);
                    break;
                case 8:
                    Ring(a, Vector2.Distance(a, b), 24, 100f, 0.1f, col, false, 0.2f);
                    break;
                case 9:
                    if (target == null) return;
                    for (int i = 0; i < 3; i++)
                    {
                        var q = New(Kind.Flow, a, (Mathf.RoundToInt(5f * Random.value) + 3) * 10f, 10f, col);
                        if (q == null) break;
                        q.Follow = target; q.Z = 0.5f; q.Speed = Random.value * 5f; q.Dist = Vector2.Distance(a, at);
                    }
                    break;
                case 10:
                    if (target == null) return;
                    bool lowRing = LowQuality;
                    int dots = lowRing ? 10 : 12;
                    for (int i = 0; i < dots; i++)
                    {
                        float an = i * 2f * Mathf.PI / dots;
                        var dir = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                        Dot(at + dir * p.PosA.X, at + dir * p.PosA.X * 0.9f, 0f, lowRing ? 0.05f : 0.2f, col);
                    }
                    break;
                case 11:
                    if (target == null) return;
                    Lightning(at, a, Mathf.Max(1f, (int)p.PosB.X), col);
                    break;
                case 12:
                    Ring(a, Vector2.Distance(a, b), 24, 300f, 0.2f, col, true);
                    break;
                case 13:
                    if (target == null) return;
                    {
                        float dir = Mathf.Atan2(a.y - at.y, a.x - at.x), spread = Mathf.PI / 3f;
                        for (int i = 0; i < 7; i++)
                        {
                            float an = dir - spread / 2f + i * spread / 7f;
                            Dot(at, at + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * p.PosB.X, 200f, 0.1f, col);
                        }
                    }
                    break;
                case 14:
                    if (WorldView.QuakeStart < 0f) WorldView.QuakeStart = now;
                    break;
                case 15:
                    FlashOn(target, col, p.PosA.X, p.PosA.Y, now);
                    break;
                case 16:
                    {
                        ThrowPicture(p, a, b);
                    }
                    break;
                case 17:
                    if (target == null) return;
                    {
                        bool big = Big(target);
                        ShockSparks(target, big, white);
                    }
                    break;
                case 18:
                    FlashOn(target, white, 0.05f, 12f, now, true);
                    break;
                case 19:
                    if (target == null || p.PosA.X <= 0f) return;
                    foreach (var e in emitters) if (e.Type == 19 && e.Target == target) return;
                    {
                        bool big = Big(target);
                        emitters.Add(new Emitter { Type = 19, Target = target, At = Snap(target.Position), Next = now, Step = big ? 0.03f : 0.06f,
                            End = now + p.PosA.X, Left = -1, Radius = big ? 2f : 1f, C1 = white });
                    }
                    break;
                case 21:
                    if (target == null) return;
                    for (int k = 0; k < 2; k++)
                        for (int i = 0; i < 5; i++)
                        {
                            var q = New(Kind.Spring, target.Position, 100f, 1f, col);
                            if (q == null) break;
                            q.Follow = target; q.Index = i; q.Angle = k * Mathf.PI;
                        }
                    FlashOn(target, col, p.PosB.X, p.PosB.Y + 1f, now);
                    {
                        float r = p.PosA.X, size = 50f;
                        if (Big(target)) { r *= 1.5f; size = 80f; }
                        int n = (int)(2f * r) + 8;
                        for (int i = 0; i < n; i++)
                        {
                            float an = 2f * Mathf.PI * i / n;
                            var q = SheetSprite("lofiparticlesMusicNotes", Random.Range(0, 9), 1, target.Position, size, 20f / 60f, white, true);
                            if (q == null) break;
                            q.Follow = target; q.A = Vector2.zero; q.B = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r; q.Move = Motion.OutExpo;
                            q.Rot = -an * Mathf.Rad2Deg; q.Born += 0.05f;
                        }
                    }
                    break;
                case 22:
                case 24:
                    if (target == null) return;
                    SheetSprite("lofiParticlesHolyBeam", p.EffectType == 22 ? 0 : 16, 16, at, 100f, Mathf.Max(0.05f, p.PosA.X), white, true);
                    break;
                case 23:
                    if (target == null) return;
                    {
                        float life = Mathf.Max(0.05f, p.PosA.X), size = p.PosA.Y * 100f;
                        var q = SheetSprite("lofiParticlesTelegraph", 0, 1, at, size, life, new Color(1f, 1f, 1f, 0.9f));
                        if (q != null) q.Follow = target;
                        q = SheetSprite("lofiParticlesTelegraph", 1, 1, at, size, life, new Color(1f, 1f, 1f, 0.35f));
                        if (q != null) { q.Follow = target; q.Move = Motion.Shrink; q.Index = Mathf.Max(1, Mathf.RoundToInt(life * 1000f / 24f)); }
                    }
                    break;
                case 25:
                    if (target == null) return;
                    for (int pass = 0; pass < 2; pass++) SmokePuff(p, target, at, pass, white);
                    break;
                case 26:
                    if (target == null) return;
                    {
                        var q = SheetSprite("lofiParticlesMeteor", 0, 23, at, 100f, Mathf.Max(0.05f, p.PosA.X), white, true);
                        if (q != null) q.Move = Motion.Meteor;
                    }
                    break;
                case 27:
                case 28:
                case 29:
                    if (target == null) return;
                    {
                        int c1 = p.EffectType == 27 ? 0xFFDC73 : p.EffectType == 28 ? 0x48466D : 0x381460;
                        int c2 = p.EffectType == 27 ? 0xFF9A00 : p.EffectType == 28 ? 0x3D84A8 : 0xB21F66;
                        int c3 = p.EffectType == 27 ? 0xA66400 : p.EffectType == 28 ? 0x46CDCF : 0xFE346E;
                        FlashOn(target, Rgb(c1), 0.5f, 9f, now);
                        emitters.Add(new Emitter { Type = 27, Target = target, Next = now, Step = 0.15f, End = now + 4.5f, Left = 10, Radius = 2f,
                            C1 = Rgb(c1), C2 = Rgb(c2), C3 = Rgb(c3) });
                    }
                    break;
                case 30:
                    if (target == null) return;
                    FlashOn(target, Rgb(0xFFDC73), 0.25f, 1f, now);
                    {
                        var q = SheetSprite("lofiParticlesBeam", 0, 6, at, 120f, 0.24f, white);
                        if (q != null) q.Z = 2f;
                        q = SheetSprite("lofiParticlesElectric", 0, 14, at, 120f, 0.36f, white);
                        if (q != null) q.Born += 0.08f;
                    }
                    break;
                case 31:
                    {
                        float period = Mathf.Max(p.PosA.X, 4f);
                        FlashOn(target, new Color(0f, 1f, 1f), period, 1f, now + p.PosA.X - period);
                    }
                    break;
                case 32:
                    FlashOn(target, Rgb(0xB21F66), 0.25f, 1f, now);
                    {
                        var q = SheetSprite("lofiParticlesSkull", 0, 14, a, 120f, 1f, white, true);
                        if (q != null) q.Move = Motion.Skull;
                    }
                    break;
                case 33:
                    ScreenTint = col; ScreenTint.a = Mathf.Min(p.A / 100f, ScreenTintMax);
                    ScreenTintEnd = now + (p.Duration > 0f ? p.Duration : 1f);
                    break;
                case 35:
                    if (target == null) return;
                    FlashOn(target, white, 0.6f, 1f, now);
                    {
                        int ownerId = (p.A << 24) | (p.R << 16) | (p.G << 8) | p.B;
                        var owner = WorldView.Current != null ? WorldView.Current.Find(ownerId) : null;
                        bool mine = owner != null && owner.IsSelf;
                        emitters.Add(new Emitter { Type = 35, Target = target, Next = now, End = now + SummonLife, Left = -1, Radius = 2f,
                            C1 = mine ? Color.white : Rgb(0xBBBBBB), Phase = mine ? 20f : 15f, At = new Vector2(mine ? 2 : 1, 0) });
                    }
                    break;
                case 37:
                    FlashOn(target, white, p.Duration > 0f ? p.Duration : 1f, 1f, now);
                    break;
                case 39:
                    if (target == null) return;
                    {
                        float r = Mathf.Max(0.1f, p.PosA.X);
                        int n = (int)(2f * r) + 4;
                        for (int i = 0; i < n; i += 2)
                        {
                            float an = 2f * Mathf.PI * i / n;
                            Dot(at, at + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r, 200f, 0.2f, col);
                        }
                    }
                    break;
                case 36:
                    if (target != null && target.IsSelf)
                    {
                        Vector2 from = Vector2.Distance(at, a) < 1f ? at : a;
                        PendingDash = new Dash { From = from, To = b, Speed = p.Duration > 0f ? p.Duration : 1f, Color = col };
                    }
                    break;
                case 38:
                    if (target != null) target.SetAttack(target.Facing, CharAnim.EnemyAttackMs);
                    break;
                case 40:
                    if (target == null) return;
                    target.Shocks = Mathf.Max(0, target.Shocks + (p.PosA.X != 0f ? 1 : -1));
                    break;
                case EntranceRules.ShowEffect:
                    PlayEntrance(data.Entrances.Get((p.R << 16) | (p.G << 8) | p.B), target, a);
                    break;
            }
        }

        private void SmokePuff(ShowEffectPacket p, WorldObject target, Vector2 at, int pass, Color white)
        {
            float r = p.PosA.Y * (pass == 0 ? 1f : 1.5f) * (Big(target) ? 1.5f : 1f), life = p.PosA.X * (pass == 0 ? 1f : 0.75f);
            for (int i = 0; i < 20; i++)
            {
                float an = 2f * Mathf.PI * Random.value;
                var dir = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                var q = SheetSprite("lofiParts", 0, 14, at, pass == 0 ? 120f : 60f, Mathf.Max(0.05f, life * (0.5f + 0.5f * Random.value)), white, true);
                if (q == null) break;
                q.A = at + dir * 0.2f * r * (0.5f + 0.5f * Random.value); q.B = at + dir * r * (0.5f + 0.5f * Random.value);
                q.Move = Motion.OutExpo; q.Rise = pass == 0 ? 1f : 0.33f;
            }
        }

        private void ShockSparks(WorldObject target, bool big, Color white)
        {
            for (int i = 1; i < 8; i++)
            {
                float an = 2f * Mathf.PI * Random.value;
                var dir = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
                var q = SheetSprite("lofiParticlesShocker", 0, 9, target.Position, big ? 40f : 30f, 0.25f, white);
                if (q == null) break;
                q.Follow = target; q.A = dir * (big ? 0.7f : 0.4f); q.B = dir * (big ? 2f : 1.3f); q.Move = Motion.Line;
                q.Rot = an * Mathf.Rad2Deg; q.FrameTime = 0.1f; q.Born += i * 0.25f;
            }
        }

        private void ThrowPicture(ShowEffectPacket p, Vector2 a, Vector2 b)
        {
            ObjectInfo info;
            Sprite sp = null;
            int objType = (p.R << 16) | (p.G << 8) | p.B;
            if (objType != 0 && data != null && data.Objects.TryGetValue(objType, out info) && info.Texture.IsValid) sp = sheets.Picture(info);
            if (sp == null) sp = sheets.Get("lofiObj3", 411);
            var q = sp != null ? New(Kind.Picture, b, 100f, p.Duration > 0f ? p.Duration : 1.5f, Color.white) : null;
            if (q == null) return;
            Picture(q, Centred(WorldView.OutlinedPicture(sp)), 100f);
            q.A = b; q.B = a; q.Arc = true;
            q.Spin = ThrowSpin;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
