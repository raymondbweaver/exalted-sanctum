using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Particles
    {
        private static bool Big(WorldObject o) { return o.Shown != null && o.Shown.rect.width > 8f; }

        private static Vector2 Snap(Vector2 v) { return new Vector2(Mathf.Round(v.x * 10f) / 10f, Mathf.Round(v.y * 10f) / 10f); }

        private void RunEmitters(float now)
        {
            for (int k = emitters.Count - 1; k >= 0; k--)
            {
                var e = emitters[k];
                bool gone = e.Target == null || e.Target.Go == null;
                if (!gone && e.Type == 19 && Snap(e.Target.Position) != e.At) gone = true;
                if (gone) { emitters.RemoveAt(k); continue; }
                while (now >= e.Next && now < e.End && e.Left != 0)
                {
                    var o = e.Target;
                    if (e.Type == 19)
                    {
                        float side = e.Radius + 1f, u = Random.value * side, h = side / 2f;
                        int edge = Random.Range(0, 4);
                        var off = edge == 0 ? new Vector2(u - h, -h) : edge == 1 ? new Vector2(u - h, h) : edge == 2 ? new Vector2(-h, u - h) : new Vector2(h, u - h);
                        var q = New(Kind.Dot, o.Position + off, 100f, side > 2f ? 1.5f : 0.75f, e.C1);
                        if (q != null) { q.A = q.Pos; q.B = o.Position; q.TrailLife = 0f; }
                    }
                    else if (e.Type == 27)
                    {
                        e.Phase -= 0.01618f;
                        float life = e.End - e.Next;
                        for (int i = 0; i < 3; i++)
                        {
                            var q = OnCircle(o, 2f * Mathf.PI * (i / 3f - e.Phase), e.Radius, e.Radius, 100f, life, i == 0 ? e.C1 : i == 1 ? e.C2 : e.C3);
                            if (q != null) q.FadeOut = life * 0.6f;
                        }
                    }
                    else if (e.Type == 35)
                    {
                        int n = (int)e.At.x;
                        for (int i = 0; i < n; i++)
                        {
                            float an = 2f * Mathf.PI * Random.value, size = e.Phase;
                            var start = o.Position + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * e.Radius;
                            var q = New(Kind.Free, start, 0f, (1f - 0.015f) / SummonSink, e.C1);
                            if (q == null) break;
                            q.Vel = (o.Position - start).normalized * SummonPull; q.Z = 1f; q.Rise = -SummonSink;
                            q.Growth = 10f * size; q.SizeCap = (3.5f + 2f * Random.value) * size;
                        }
                    }
                    e.Next = e.Type == 35 ? now + 1e-4f : e.Next + e.Step;
                    if (e.Left > 0) e.Left--;
                }
                if (now >= e.End)
                {
                    if (e.Type == 19) FlashOn(e.Target, Color.white, 0.033f, 12f, now);
                    if (e.Type == 27) Heal(e.Target, e.C1);
                    emitters.RemoveAt(k);
                }
            }
        }

        private static readonly int[][] MistFrames = { new[] { 1, 2, 3, 4, 5, 6, 0, 7, 8, 9, 10, 11, 12, 13 }, new[] { 1, 3, 4, 5, 6, 7, 8, 10, 11, 12, 13 } };

        public void Emit(WorldObject o, float dt)
        {
            if (off) return;
            string name = o.Info.Effect; int color = o.Info.EffectColor; var e = o.Info.EffectArgs;
            int alt; EffectParams ae;
            if (o.StyleAlt >= 0) alt = o.StyleAlt;
            else if (!o.Stats.TryGetValue(StatsType.AltTextureIndex, out alt)) alt = -1;
            if (o.Info.AltEffects != null && alt >= 0 && o.Info.AltEffects.TryGetValue(alt, out ae))
            { name = ae.Name; color = ae.Color; e = ae; }
            switch (name)
            {
                case "Fountain":
                {
                    bool fill; int n = PerFrame(o, dt, 0.05f, out fill);
                    for (int k = 0; k < n; k++)
                    {
                        float age = Age(o, fill, n, k, 0.05f);
                        if (age >= 1.4f) continue;
                        var p = New(Kind.Free, o.Position, 100f, 3f, color < 0 ? Rgb(0x4165D5) : Rgb(color));
                        if (p == null) return;
                        p.Vel = Random.insideUnitCircle.normalized * 0.8f;
                        p.Z = 0.5f; p.Rise = 6.5f; p.RiseAcc = -9.8f; p.Land = true;
                        p.Born -= age; p.Pos += p.Vel * age; p.Z += p.Rise * age - 4.9f * age * age; p.Rise += p.RiseAcc * age;
                    }
                    break;
                }
                case "FountainSnowy":
                {
                    bool fill; int n = PerFrame(o, dt, 0.1f, out fill);
                    for (int k = 0; k < n; k++)
                    {
                        float age = Age(o, fill, n, k, 0.1f);
                        var p = New(Kind.Free, o.Position, 100f, 4f, color < 0 ? Color.white : Rgb(color));
                        if (p == null) return;
                        p.Vel = Random.insideUnitCircle.normalized * 0.8f;
                        p.Z = 0.5f; p.Rise = 2f; p.RiseAcc = -1.6f; p.Land = true;
                        p.Born -= age; p.Pos += p.Vel * age; p.Z += p.Rise * age - 0.8f * age * age; p.Rise += p.RiseAcc * age;
                    }
                    break;
                }
                case "Vent":
                {
                    bool fill; int n = PerFrame(o, dt, 0.05f, out fill);
                    for (int i = 0; i < n; i++)
                    {
                        float age = Age(o, fill, n, i, 0.05f);
                        float k = Random.value, an = Random.value * Mathf.PI, r = Random.value * 0.4f;
                        if ((2.5f - 1.5f * k) * age >= 1f) continue;
                        var p = New(Kind.Free, o.Position + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * r, 75f + k * 50f, 10f, Rgb(0x26CAFF));
                        if (p == null) return;
                        p.Rise = 2.5f - 1.5f * k;
                        p.Dist = 1f;
                        p.Born -= age; p.Z = p.Rise * age;
                    }
                    break;
                }
                case "Healing":
                    Healing(o, dt);
                    break;
                case "CustomParticles":
                case "CustomParticlesAlwaysVisible":
                    if (e == null) return;
                    o.EffectClock += dt * e.Rate;
                    for (; o.EffectClock >= 1f; o.EffectClock -= 1f)
                    {
                        Vector2 off2 = new Vector2(Spread(e.RangeX), Spread(e.RangeY));
                        var p = New(Kind.Free, o.Position + off2, e.Size * 20f, e.Life + Spread(e.LifeVariance), color < 0 ? Color.black : Rgb(color));
                        if (p == null) return;
                        if (e.BitmapFile.Length > 0)
                        {
                            var sp = sheets.Get(e.BitmapFile, e.BitmapIndex);
                            if (sp != null) Picture(p, WorldView.OutlinedPicture(sp), e.Size);
                        }
                        p.Vel = new Vector2(e.Speed + Spread(e.SpeedVariance), e.Speed + Spread(e.SpeedVariance));
                        p.Rise = e.Rise + Spread(e.RiseVariance); p.RiseAcc = e.RiseAcc;
                        p.Z = e.ZOffset;
                        if (e.Attached) { p.Attached = true; p.Follow = o; p.A = off2; }
                    }
                    break;
                case "XMLEffect":
                    if (e == null || e.Particle != "SwirlingMist") return;
                    o.EffectClock -= dt;
                    if (o.EffectClock >= 0f) return;
                    o.EffectClock = e.Cooldown;
                    {
                        var p = New(Kind.Picture, o.Position, 100f, 3f, Color.white);
                        if (p == null) return;
                        p.Frames = MistFrames[Random.value < 0.5f ? 0 : 1];
                        p.Z = 0.2f;
                        float an = Random.value * Mathf.PI * 2f;
                        p.Vel = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 0.5f;
                        GiveRenderer(p);
                        p.T.localScale = Vector3.one * WorldView.SpriteUnit;
                        p.Sr.drawMode = SpriteDrawMode.Simple; p.Sr.color = Color.white; p.Color = Color.white;
                    }
                    break;

                case "ExplosionComplex":
                    if (e == null || o.EffectClock < 0f) return;
                    o.EffectClock = -1f;
                    for (int i = 0; i < e.Amount; i++)
                    {
                        float an = 2f * Mathf.PI * Random.value, rr = e.MinRadius + (e.MaxRadius - e.MinRadius) * Random.value;
                        var p = New(Kind.Free, o.Position, (int)e.Size, e.Life, color < 0 ? Color.black : Rgb(color));
                        if (p == null) return;
                        p.Vel = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * (rr / Mathf.Max(0.05f, e.Life));
                        p.Z = 0.2f;
                    }
                    break;
                case "Circle":
                    if (e == null || o.EffectClock < 0f) return;
                    o.EffectClock = -1f;
                    for (int i = 0; i < e.Amount; i++)
                    {
                        var c = color < 0 ? Color.black : Rgb(color);
                        c.r = Mathf.Clamp01(c.r * (1f + Spread(0.05f))); c.g = Mathf.Clamp01(c.g * (1f + Spread(0.05f))); c.b = Mathf.Clamp01(c.b * (1f + Spread(0.05f)));
                        var p = New(Kind.Swirl, o.Position, 100f + 20f * Random.value, e.Life, c);
                        if (p == null) return;
                        p.Follow = o; p.Angle = 2f * Mathf.PI * i / e.Amount; p.Radius = e.MinRadius; p.Dist = -e.Rise; p.Period = e.MaxRadius;
                        p.Speed = e.Speed * 60f; p.Z = 0.2f + 0.2f * Random.value;
                    }
                    break;
                case "SkyBeam":
                    if (e == null) return;
                    o.EffectAge += dt;
                    {
                        float spread = Mathf.Min(e.MaxRadius, e.MinRadius + e.Rise * o.EffectAge);
                        bool fill; int n = PerFrame(o, dt, 0.03f, out fill);
                        for (int k = 0; k < n; k++)
                        {
                            float an = 2f * Mathf.PI * Random.value, d = Random.value * spread;
                            var p = New(Kind.Free, o.Position + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * d, 80f + 40f * Random.value, 10f,
                                color < 0 ? Color.black : Rgb(color));
                            if (p == null) return;
                            p.Z = e.ZOffset; p.Rise = -Mathf.Max(0.1f, e.MaxRadius - d + e.Speed); p.Land = true;
                        }
                    }
                    break;
                case "Vortex":
                {
                    bool fill; int n = PerFrame(o, dt, 0.05f, out fill);
                    for (int k = 0; k < n; k++)
                    {
                        float v = 2.5f + 0.5f * Random.value;
                        var p = New(Kind.Swirl, o.Position, (3.5f + 2f * Random.value) * 20f, 6f / (v * 0.5f), color < 0 ? Rgb(0x270068) : Rgb(color));
                        if (p == null) return;
                        p.Follow = o; p.Angle = 2f * Mathf.PI * Random.value; p.Radius = 6f; p.Dist = v * 0.5f; p.Speed = v * 0.866f / 3f;
                        p.Z = 1f;
                    }
                    break;
                }
                case "Heart":
                    if (e == null || o.EffectClock < 0f) return;
                    o.EffectClock = -1f;
                    for (int i = 0; i < e.Amount; i++)
                    {
                        Color c1 = color < 0 ? Color.black : Rgb(color), c2 = e.Color2 < 0 ? c1 : Rgb(e.Color2);
                        var c = new Color(Mathf.Lerp(c2.r, c1.r, Random.value), Mathf.Lerp(c2.g, c1.g, Random.value), Mathf.Lerp(c2.b, c1.b, Random.value));
                        var p = New(Kind.Heart, o.Position, 140f + 40f * Random.value, e.Life, c);
                        if (p == null) return;
                        p.Follow = o; p.Angle = -i * 2f * Mathf.PI / e.Amount; p.Speed = 0.97f + 0.06f * Random.value;
                        p.Radius = e.MinRadius; p.Period = e.MaxRadius; p.Rise = e.Rise;
                        p.Z = 0.4f + 0.05f * Mathf.Sin(1.5f * i * 2f * Mathf.PI / e.Amount);
                    }
                    break;
            }
        }

        private static int PerFrame(WorldObject o, float dt, float step, out bool fill)
        {
            fill = !o.EffectStarted;
            if (fill) { o.EffectStarted = true; o.EffectClock = 0f; return Mathf.CeilToInt(0.4f / step - 0.001f); }
            o.EffectClock += dt * 60f;
            int n = (int)o.EffectClock;
            o.EffectClock -= n;
            return n;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
