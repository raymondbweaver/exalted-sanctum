using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Particles
    {
        private const float Border = 0.02f;
        public const int MaxLive = 6000;

        private enum Kind : byte { Free, Dot, Heal, Stream, Flow, Helix, Picture, Swirl, Spring, Heart, Sheet }

        private enum Motion : byte { Still, Line, OutExpo, Meteor, Skull, Shrink, OutQuad }

        private const float SummonLife = 0.35f, SummonPull = 4f * 0.0008f * 1000f, SummonSink = 0.75f * 2.5f * 0.0008f * 1000f;

        private sealed class Emitter
        {
            public int Type;
            public WorldObject Target;
            public Vector2 At;
            public float Next, Step, End;
            public int Left;
            public float Phase, Radius;
            public Color C1, C2, C3;
        }

        private sealed class P
        {
            public GameObject Go; public Transform T; public SpriteRenderer Sr;
            public Kind Kind;
            public Vector2 Pos, Vel, A, B;
            public float Z, Rise, RiseAcc;
            public float Born, Life, Size, Growth, FadeIn, FadeOut;
            public bool Shrink, Arc, Land, Attached;
            public float Angle, Radius, Period, Speed, Dist, TrailLife, Spin;
            public int Index, Shown;
            public int[] Frames;
            public string Sheet;
            public int First, Count;
            public float FrameTime, Rot;
            public Motion Move;
            public bool Standing;
            public WorldObject Follow;
            public Color Color;
            public float LastSize;
            public float SizeCap;
            public float Owed;
            public bool Square;
        }

        private readonly SheetLibrary sheets;
        private readonly GameData data;
        private readonly Transform root;
        private readonly List<P> live = new List<P>();
        private readonly Stack<P> free = new Stack<P>();
        private readonly List<Emitter> emitters = new List<Emitter>();
        private bool off;

        public const string QualityOption = "particleQuality";
        public static readonly string[] QualityNames = { "Low", "Medium", "High" };
        public const int QualityDefault = 1;
        public static bool LowQuality { get { return Options.Int(QualityOption, QualityDefault) == 0; } }

        public sealed class Dash { public Vector2 From, To; public float Speed; public Color Color; }
        public static Dash PendingDash;

        public static Color ScreenTint;
        public static float ScreenTintEnd = -1f;
        public const float ScreenTintMax = 0.28f;

        public static Color ScreenMultiplier
        {
            get { var c = Color.Lerp(Color.white, new Color(ScreenTint.r, ScreenTint.g, ScreenTint.b, 1f), ScreenTint.a); c.a = 1f; return c; }
        }

        public Particles(SheetLibrary sheets, Transform parent, GameData data)
        {
            this.sheets = sheets; this.data = data;
            root = new GameObject("Particles").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < WarmParticles; i++) free.Push(new P());
            live.Capacity = WarmParticles;
        }

        private const int WarmParticles = 1024;

        public int Count { get { return live.Count; } }

        private P New(Kind kind, Vector2 at, float size, float life, Color c, bool always = false)
        {
            if ((off && !always) || live.Count >= MaxLive) return null;
            P p = free.Count > 0 ? free.Pop() : new P();
            p.Square = true;
            p.Kind = kind; p.Pos = at; p.Vel = Vector2.zero; p.A = p.B = at;
            p.Z = 0f; p.Rise = 0f; p.RiseAcc = 0f;
            p.Born = Time.time; p.Life = life; p.Size = size; p.Growth = 0f; p.SizeCap = 0f; p.FadeIn = -1f; p.FadeOut = -1f;
            p.Shrink = p.Arc = p.Land = p.Attached = false;
            p.Angle = p.Radius = p.Period = p.Speed = p.Dist = p.TrailLife = p.Spin = 0f;
            p.Index = 0; p.Shown = -1; p.Frames = null; p.Follow = null;
            p.Sheet = null; p.First = p.Count = 0; p.FrameTime = p.Rot = 0f; p.Move = Motion.Still; p.Standing = false;
            p.Color = c; p.LastSize = -1f; p.Owed = 1f;
            live.Add(p);
            return p;
        }

        internal const float ThrowSpin = -750f * Mathf.Deg2Rad;

        private readonly Dictionary<Sprite, Sprite> centred = new Dictionary<Sprite, Sprite>();
        private Sprite Centred(Sprite sp)
        {
            if (sp == null) return null;
            Sprite c;
            if (!centred.TryGetValue(sp, out c))
                centred[sp] = c = Sprite.Create(sp.texture, sp.rect, new Vector2(0.5f, 0.5f), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            return c;
        }

        private void Picture(P p, Sprite sp, float sizePercent)
        {
            GiveRenderer(p);
            p.Sr.sprite = sp; p.Sr.color = Color.white; p.Color = Color.white;
            p.T.localScale = Vector3.one * (sizePercent / 100f * WorldView.SpriteUnit);
        }

        private P SheetSprite(string sheet, int first, int count, Vector2 at, float size, float life, Color tint, bool standing = false)
        {
            var q = New(Kind.Sheet, at, size, life, tint);
            if (q == null) return null;
            q.Sheet = sheet; q.First = first; q.Count = Mathf.Max(1, count); q.Standing = standing;
            GiveRenderer(q);
            q.T.localScale = Vector3.one * (size / 100f * WorldView.SpriteUnit);
            return q;
        }

        private static float OutQuad(float t) { return t * (2f - t); }
        private static float OutExpo(float t) { return t >= 1f ? 1f : 1f - Mathf.Pow(2f, -10f * t); }
        private static float InOutQuart(float t)
        {
            float u = 2f * t;
            return u < 1f ? 0.5f * u * u * u * u : -0.5f * ((u - 2f) * (u - 2f) * (u - 2f) * (u - 2f) - 2f);
        }

        public void Clear()
        {
            for (int i = live.Count - 1; i >= 0; i--) Release(i);
            DrawSquares();
            emitters.Clear();
            entrances.Clear();
            foreach (var r in entranceSprites) if (r.enabled) r.enabled = false;
            WorldView.QuakeStart = -1f; ScreenTintEnd = -1f; PendingDash = null;
            PluginEffectsView.Clear();
            PluginLooksView.Clear();
            PluginBeneathView.Clear();
            PluginTrailView.Clear();
        }

        private void Release(int i)
        {
            var p = live[i];
            if (p.Go != null && p.Go.activeSelf) p.Go.SetActive(false);
            p.Follow = null;
            free.Push(p);
            int last = live.Count - 1;
            live[i] = live[last]; live.RemoveAt(last);
        }

        private static float Age(WorldObject o, bool fill, int n, int k, float step)
        {
            return fill ? (n - k) * step : (n - 1 - k + o.EffectClock) / 60f;
        }

        public void Healing(WorldObject o, float dt)
        {
            if (off) return;
            o.HealingClock -= dt;
            if (o.HealingClock > 0f) return;
            o.HealingClock = 0.5f;
            float an = 2f * Mathf.PI * Random.value;
            var q = New(Kind.Heal, o.Position, (3f + 5f * Random.value) * 20f, 1f, Color.white);
            if (q == null) return;
            q.Follow = o; q.Angle = an; q.Radius = 0.3f + 0.4f * Random.value;
            q.Z = Random.value * 0.3f; q.Rise = (0.1f + 0.1f * Random.value) * 8f;
        }

        private const float WaitForTargetSeconds = 1.5f;
        private readonly List<KeyValuePair<ShowEffectPacket, float>> waiting = new List<KeyValuePair<ShowEffectPacket, float>>();

        private void WaitForTarget(ShowEffectPacket p)
        {
            if (waiting.Count < 64) waiting.Add(new KeyValuePair<ShowEffectPacket, float>(p, Time.time + WaitForTargetSeconds));
        }

        private void DrawWaiting(float now)
        {
            for (int i = waiting.Count - 1; i >= 0; i--)
            {
                var w = waiting[i];
                var t = WorldView.Current != null ? WorldView.Current.Find(w.Key.TargetId) : null;
                if (t == null && now < w.Value) continue;
                waiting.RemoveAt(i);
                if (t != null) ShowEffect(w.Key, t);
            }
        }

        public void Update(float dt)
        {
            FightPerf.Begin(FightPerf.Particles);
            off = Options.Bool("noParticles", false);
            float now = Time.time;
            DrawWaiting(now);
            FrameLog.Site("fx:waiting");
            var rot = WorldView.CamRotation;
            Vector3 rotR = rot * Vector3.right, rotU = rot * Vector3.up;
            RunEmitters(now);
            FrameLog.Site("fx:emitters");
            DrawEntrances(now, rot);
            FrameLog.Site("fx:entrances");
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                float age = now - p.Born, t = p.Life > 0f ? age / p.Life : 1f;
                if (t >= 1f) { Release(i); continue; }
                if (age < 0f) { if (!p.Square && p.Sr.enabled) p.Sr.enabled = false; continue; }
                float size = p.Size, alpha = 1f;
                bool show = true;
                switch (p.Kind)
                {
                    case Kind.Free:
                        if (p.Attached)
                        {
                            if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                            p.A += p.Vel * dt; p.Pos = p.Follow.Position + p.A;
                        }
                        else p.Pos += p.Vel * dt;
                        p.Rise += p.RiseAcc * dt;
                        p.Z += p.Rise * dt;
                        if ((p.Land && p.Z < 0f) || (p.Dist > 0f && p.Z >= p.Dist)) { Release(i); continue; }
                        if (p.Shrink) size *= 1f - t;
                        if (p.Growth != 0f) { p.Size = Mathf.Max(0f, p.Size + p.Growth * dt); if (p.SizeCap > 0f) p.Size = Mathf.Min(p.Size, p.SizeCap); size = p.Size; }
                        if (p.FadeIn > 0f && age <= p.FadeIn) alpha = age / p.FadeIn;
                        if (p.FadeOut >= 0f && age >= p.FadeOut) alpha = Mathf.Clamp01((p.Life - age) / Mathf.Max(0.001f, p.Life - p.FadeOut));
                        break;
                    case Kind.Dot:
                        p.Pos = Vector2.Lerp(p.A, p.B, p.Move == Motion.OutQuad ? 1f - (1f - t) * (1f - t) : t);
                        p.Z = p.Arc ? Mathf.Sin(t * Mathf.PI) * 2f : 0f;
                        p.Owed += dt * 60f;
                        if (p.TrailLife > 0f && p.Owed >= 1f)
                        {
                            p.Owed = Mathf.Min(p.Owed - 1f, 1f);
                            Spark(p.Pos, 100f * (p.Z + 1f), p.TrailLife, p.Color, p.Z, 1f);
                        }
                        break;
                    case Kind.Heal:
                        if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                        p.Pos = p.Follow.Position + new Vector2(Mathf.Cos(p.Angle), Mathf.Sin(p.Angle)) * p.Radius;
                        p.Z += p.Rise * dt;
                        break;
                    case Kind.Stream:
                        {
                            var d = p.B - p.A; float len = d.magnitude;
                            var side = len > 0.0001f ? new Vector2(d.y, -d.x) / len * 0.25f : Vector2.zero;
                            p.Pos = p.A + d * t + side * Mathf.Sin((p.Life - age) / p.Period);
                        }
                        break;
                    case Kind.Flow:
                        {
                            if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                            var goal = p.Follow.Position; float d = Vector2.Distance(p.Pos, goal);
                            if (d < 0.5f) { Release(i); continue; }
                            p.Speed += 8f * dt; p.Dist -= p.Speed * dt;
                            float nd = Mathf.Min(d - p.Speed * dt, p.Dist);
                            if (nd <= 0f) { Release(i); continue; }
                            p.Pos = goal - (goal - p.Pos) * (nd / d);
                        }
                        break;
                    case Kind.Helix:
                        {
                            if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                            float tt = age / 2f;
                            p.Z = tt * 2f - 1f + p.Index / 20f;
                            if (p.Z > 1f) { Release(i); continue; }
                            show = p.Z >= 0f;
                            float an = 2f * Mathf.PI * (p.Index / 20f + tt) + p.Angle;
                            p.Pos = p.Follow.Position + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 0.5f;
                        }
                        break;
                    case Kind.Spring:
                        {
                            if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                            float u = t - 1f, e = 1f + 2.70158f * u * u * u + 1.70158f * u * u;
                            p.Z = 2f * e - 1f + p.Index / 5f;
                            show = p.Z >= 0f && p.Z <= 1f;
                            float an = 2f * Mathf.PI * e + 2f * Mathf.PI * p.Index / 5f + p.Angle;
                            p.Pos = p.Follow.Position + new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * 0.5f;
                        }
                        break;
                    case Kind.Heart:
                        {
                            if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                            float r = Mathf.Min(p.Period, p.Radius + p.Rise * age), left = p.Life - age;
                            if (left < 0.5f) r = Mathf.Max(0f, r - 2f * p.Period * (0.5f - left));
                            float a = p.Angle + age, s = Mathf.Sin(a);
                            p.Pos = p.Follow.Position + new Vector2(p.Speed * r * s * s * s,
                                -p.Speed * r * (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) / 16f);
                        }
                        break;
                    case Kind.Picture:
                        if (p.Frames != null)
                        {
                            int f = (int)(age / 0.2f);
                            show = f < p.Frames.Length;
                            if (show && f != p.Shown)
                            {
                                p.Shown = f;
                                var sp = sheets.Get("lofiParts", p.Frames[f], standing: true);
                                if (sp != null) p.Sr.sprite = WorldView.OutlinedPicture(sp); else show = false;
                            }
                            p.Pos += p.Vel * dt;
                        }
                        else if (p.Arc)
                        {
                            p.Pos = Vector2.Lerp(p.A, p.B, t);
                            p.Z = Mathf.Sin(t * Mathf.PI) * 2f;
                        }
                        else p.Pos += p.Vel * dt;
                        break;
                    case Kind.Sheet:
                        {
                            Vector2 origin = Vector2.zero;
                            if (p.Follow != null)
                            {
                                if (p.Follow.Go == null) { Release(i); continue; }
                                origin = p.Follow.Position;
                            }
                            switch (p.Move)
                            {
                                case Motion.Line: p.Pos = origin + Vector2.Lerp(p.A, p.B, t); break;
                                case Motion.OutExpo: { float e = OutExpo(t); p.Pos = origin + Vector2.Lerp(p.A, p.B, e); p.Z = p.Rise * e; } break;
                                case Motion.Meteor: p.Z = 3f * (1f - OutExpo(t)) - 0.5f; break;
                                case Motion.Skull: p.Z = 1.618f * InOutQuart(t); break;
                                case Motion.Shrink:
                                    {
                                        int steps = p.Index, k = Mathf.Min(steps - 1, (int)((1f - t * t) * steps));
                                        float s = p.Size * Mathf.Max(0, k) / steps;
                                        if (s.CompareTo(p.LastSize) != 0) { p.LastSize = s; p.T.localScale = Vector3.one * (s / 100f * WorldView.SpriteUnit); }
                                        show = s > 0f;
                                    }
                                    break;
                            }
                            if (p.Follow != null && (p.Move == Motion.Still || p.Move == Motion.Shrink)) p.Pos = origin;
                            int f = p.FrameTime > 0f ? (int)(Mathf.Repeat(now, p.FrameTime * p.Count) / p.FrameTime) : (int)(OutQuad(t) * p.Count);
                            f = Mathf.Clamp(f, 0, p.Count - 1);
                            if (f != p.Shown)
                            {
                                p.Shown = f;
                                p.Sr.sprite = sheets.Get(p.Sheet, p.First + f, p.Standing);
                            }
                            if (p.Sr.sprite == null) show = false;
                            alpha = p.Color.a;
                        }
                        break;
                    case Kind.Swirl:
                        if (p.Follow == null || p.Follow.Go == null) { Release(i); continue; }
                        p.Angle += p.Speed * dt; p.Radius = Mathf.Max(0f, p.Radius - p.Dist * dt);
                        if (p.Period > 0f) p.Radius = Mathf.Min(p.Radius, p.Period);
                        p.Pos = p.Follow.Position + new Vector2(Mathf.Cos(p.Angle), Mathf.Sin(p.Angle)) * p.Radius;
                        p.Z += p.Rise * dt;
                        if (p.Shrink) size *= 1f - t;
                        break;
                }

                if (p.Square && size <= 0f) show = false;
                if (!p.Square && p.Sr.enabled != show) p.Sr.enabled = show;
                if (!show) continue;
                var w = WorldView.ToWorld(p.Pos); w.z = -p.Z;
                var turn = p.Spin != 0f || p.Rot != 0f ? rot * Quaternion.Euler(0f, 0f, p.Rot - age * p.Spin * Mathf.Rad2Deg) : rot;
                int order = WorldView.DepthOrder(w) + 2;
                if (p.Square)
                {
                    var c = p.Color; c.a = alpha;
                    if (p.Spin != 0f || p.Rot != 0f) Square(w, turn * Vector3.right, turn * Vector3.up, size, c, order);
                    else Square(w, rotR, rotU, size, c, order);
                    continue;
                }
                p.T.SetPositionAndRotation(w, turn);
                p.Sr.sortingOrder = order;
                if (alpha < 1f || p.Sr.color.a < 1f) { var c = p.Color; c.a = alpha; p.Sr.color = c; }
            }
            FightPerf.Count(live.Count, usedBatches.Count);
            FrameLog.Site("fx:particles");
            FightPerf.Begin(FightPerf.Squares);
            DrawSquares();
            FightPerf.End(FightPerf.Squares);
            FrameLog.Site("fx:squares");
            FightPerf.End(FightPerf.Particles);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
