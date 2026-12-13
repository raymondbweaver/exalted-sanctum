using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class Particles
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

        private sealed class Batch
        {
            public GameObject Go; public Mesh Mesh; public MeshRenderer R;
            public Vert[] Data = new Vert[100];
            public int N, NI;
            public int Room = -1, RoomI;
            public int Order = int.MinValue;
            public int Idle;
            public bool Used;
        }

        private readonly Dictionary<int, Batch> batches = new Dictionary<int, Batch>();
        private readonly List<Batch> allBatches = new List<Batch>();
        private readonly List<Batch> usedBatches = new List<Batch>();
        private readonly Stack<Batch> freeBatches = new Stack<Batch>();
        private Batch lastBatch;
        private const int IdleFrames = 120;
        private static readonly bool OldFrameUpload = CombatSystem.OldFight;
        private Material squareMat;
        private static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 100000f);

        private Batch BatchFor(int order)
        {
            if (lastBatch != null && lastBatch.Order == order) return lastBatch;
            Batch b;
            if (!batches.TryGetValue(order, out b))
            {
                b = freeBatches.Count > 0 ? freeBatches.Pop() : null;
                if (b == null)
                {
                    if (squareMat == null) squareMat = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
                    b = new Batch { Go = new GameObject("particle") };
                    b.Go.transform.SetParent(root, false);
                    b.Mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    b.Mesh.MarkDynamic();
                    b.Go.AddComponent<MeshFilter>().sharedMesh = b.Mesh;
                    b.R = b.Go.AddComponent<MeshRenderer>();
                    b.R.sharedMaterial = squareMat;
                    b.R.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; b.R.receiveShadows = false;
                    allBatches.Add(b);
                }
                b.Order = order;
                b.R.sortingOrder = order;
                batches[order] = b;
            }
            if (!b.Used) { b.Used = true; usedBatches.Add(b); }
            lastBatch = b;
            return b;
        }

        private static void Quad(Batch b, Vector3 c, Vector3 r, Vector3 u, float x0, float y0, float x1, float y1, Color32 col)
        {
            if (b.N + 4 > b.Data.Length) System.Array.Resize(ref b.Data, b.Data.Length * 2);
            int n = b.N;
            var d = b.Data;
            d[n].P = c + r * x0 + u * y0; d[n + 1].P = c + r * x0 + u * y1; d[n + 2].P = c + r * x1 + u * y1; d[n + 3].P = c + r * x1 + u * y0;
            d[n].C = d[n + 1].C = d[n + 2].C = d[n + 3].C = col;
            b.N = n + 4; b.NI += 6;
        }

        private void Square(Vector3 w, Vector3 r, Vector3 u, float size, Color c, int order)
        {
            var b = BatchFor(order);
            float h = size / 2000f, o = h + Border;
            var edge = new Color32(0, 0, 0, (byte)(0xCC * c.a));
            Color32 mid = c;
            if (b.N + 20 > b.Data.Length) System.Array.Resize(ref b.Data, b.Data.Length * 2);
            Vector3 a0 = w + r * -o, a1 = w + r * -h, a2 = w + r * h, a3 = w + r * o;
            Vector3 u0 = u * -o, u1 = u * -h, u2 = u * h, u3 = u * o;
            var v = b.Data;
            int n = b.N;
            v[n].P = a0 + u2; v[n + 1].P = a0 + u3; v[n + 2].P = a3 + u3; v[n + 3].P = a3 + u2;
            v[n + 4].P = a0 + u0; v[n + 5].P = a0 + u1; v[n + 6].P = a3 + u1; v[n + 7].P = a3 + u0;
            v[n + 8].P = a0 + u1; v[n + 9].P = a0 + u2; v[n + 10].P = a1 + u2; v[n + 11].P = a1 + u1;
            v[n + 12].P = a2 + u1; v[n + 13].P = a2 + u2; v[n + 14].P = a3 + u2; v[n + 15].P = a3 + u1;
            v[n + 16].P = a1 + u1; v[n + 17].P = a1 + u2; v[n + 18].P = a2 + u2; v[n + 19].P = a2 + u1;
            for (int k = 0; k < 16; k++) v[n + k].C = edge;
            v[n + 16].C = v[n + 17].C = v[n + 18].C = v[n + 19].C = mid;
            b.N = n + 20; b.NI += 30;
        }

        private struct Vert { public Vector3 P; public Color32 C; }
        private static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] VertLayout =
        {
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position, UnityEngine.Rendering.VertexAttributeFormat.Float32, 3),
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4),
        };
        private const UnityEngine.Rendering.MeshUpdateFlags Quiet = UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices
            | UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontNotifyMeshUsers
            | UnityEngine.Rendering.MeshUpdateFlags.DontResetBoneBounds;

        private static void Upload(Batch b)
        {
            var m = b.Mesh;
            if (b.N > b.Room)
            {
                b.Room = Mathf.Max(b.N, b.Data.Length);
                m.SetVertexBufferParams(b.Room, VertLayout);
            }
            if (b.NI > b.RoomI)
            {
                b.RoomI = Mathf.Max(b.NI, b.Data.Length / 4 * 6);
                m.SetIndexBufferParams(b.RoomI, UnityEngine.Rendering.IndexFormat.UInt32);
                m.subMeshCount = 1;
                m.SetIndexBufferData(QuadIndices(b.RoomI), 0, 0, b.RoomI, Quiet);
            }
            m.SetVertexBufferData(b.Data, 0, 0, b.N, 0, Quiet);
            m.SetSubMesh(0, new UnityEngine.Rendering.SubMeshDescriptor(0, b.NI) { vertexCount = b.N }, Quiet);
            m.bounds = Everywhere;
        }

        private static int[] quadIndices = new int[0];
        private static int[] QuadIndices(int count)
        {
            if (quadIndices.Length >= count) return quadIndices;
            var a = new int[Mathf.Max(count, quadIndices.Length * 2 + 6) / 6 * 6 + 6];
            for (int t = 0, q = 0; t + 5 < a.Length; t += 6, q += 4) { a[t] = q; a[t + 1] = q + 1; a[t + 2] = q + 2; a[t + 3] = q; a[t + 4] = q + 2; a[t + 5] = q + 3; }
            return quadIndices = a;
        }

        private void DrawSquares()
        {
            foreach (var b in usedBatches)
            {
                if (OldFrameUpload)
                {
                    b.Mesh.Clear(); b.Room = -1; b.RoomI = 0;
                    var vs = new Vector3[b.N]; var cs = new Color32[b.N];
                    for (int i = 0; i < b.N; i++) { vs[i] = b.Data[i].P; cs[i] = b.Data[i].C; }
                    b.Mesh.SetVertices(vs, 0, b.N); b.Mesh.SetColors(cs, 0, b.N); b.Mesh.SetTriangles(QuadIndices(b.NI), 0, b.NI, 0, false);
                    b.Mesh.bounds = Everywhere;
                }
                else Upload(b);
                if (!b.R.enabled) b.R.enabled = true;
                b.N = b.NI = 0;
            }
            foreach (var b in allBatches)
            {
                if (b.Used) { b.Used = false; b.Idle = 0; continue; }
                if (b.R.enabled) { b.R.enabled = false; if (OldFrameUpload) b.Mesh.Clear(); }
                if (b.Order != int.MinValue && ++b.Idle > IdleFrames) { batches.Remove(b.Order); b.Order = int.MinValue; freeBatches.Push(b); }
            }
            usedBatches.Clear();
            lastBatch = null;
        }

        private static Color Rgb(int c) { return new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f); }
        private static float Spread(float v) { return v * (2f * Random.value - 1f); }

        private void GiveRenderer(P p)
        {
            if (p.Go == null)
            {
                p.Go = new GameObject("particle");
                p.T = p.Go.transform; p.T.SetParent(root, false);
                p.Sr = p.Go.AddComponent<SpriteRenderer>();
            }
            if (!p.Go.activeSelf) p.Go.SetActive(true);
            p.Square = false;
            p.Sr.drawMode = SpriteDrawMode.Simple; p.Sr.color = p.Color;
            p.Sr.enabled = false;
            p.T.localScale = Vector3.one;
        }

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
                        ObjectInfo info;
                        Sprite sp = null;
                        int objType = (p.R << 16) | (p.G << 8) | p.B;
                        if (objType != 0 && data != null && data.Objects.TryGetValue(objType, out info) && info.Texture.IsValid) sp = sheets.Picture(info);
                        if (sp == null) sp = sheets.Get("lofiObj3", 411);
                        var q = sp != null ? New(Kind.Picture, b, 100f, p.Duration > 0f ? p.Duration : 1.5f, Color.white) : null;
                        if (q == null) break;
                        Picture(q, Centred(WorldView.OutlinedPicture(sp)), 100f);
                        q.A = b; q.B = a; q.Arc = true;
                        q.Spin = ThrowSpin;
                    }
                    break;
                case 17:
                    if (target == null) return;
                    {
                        bool big = Big(target);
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
                    for (int pass = 0; pass < 2; pass++)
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

        private sealed class Entrance { public EntranceDef Def; public Vector2 At; public float Start; public WorldObject Target; }
        private readonly List<Entrance> entrances = new List<Entrance>();
        private Entrance ownEntrance;
        private WorldObject ownTarget;
        private WorldObject shownTarget;
        private float shownAt = -100f;
        private readonly List<SpriteRenderer> entranceSprites = new List<SpriteRenderer>();
        private readonly List<EntranceFx.Piece> pieces = new List<EntranceFx.Piece>();

        public void PlayEntrance(EntranceDef def, WorldObject target, Vector2 at)
        {
            if (def == null || off) return;
            var en = new Entrance { Def = def, At = target != null ? target.Position : at, Start = Time.time, Target = target };
            entrances.Add(en);
            if (target != null && target.IsSelf)
            {
                if (target == shownTarget && Time.time - shownAt < 5f) FromFirstFrame(en);
                else { ownEntrance = en; ownTarget = target; }
            }
            else if (target != null) AudioManager.PlayAfter("other_warp_done", EntranceFx.SoundAt(def), 0.05f);
            HideFor(en, target);
        }

        private static void HideFor(Entrance en, WorldObject target)
        {
            if (target == null) return;
            target.Entrance = en.Def; target.EntranceStart = en.Start;
            FlashOn(target, Color.white, EntranceRules.WhiteTime, 1f, en.Start + en.Def.ReturnAt, true);
        }

        private static void FromFirstFrame(Entrance en)
        {
            en.Start = Time.time - (en.Def.BeamColor >= 0 ? EntranceRules.BeamFall - 0.33f : 0f);
        }

        public void EntranceAtLift(WorldObject me)
        {
            shownTarget = me; shownAt = Time.time;
            var en = ownEntrance;
            ownEntrance = null;
            if (en == null || me == null || ownTarget != me || Time.time - en.Start > 5f) return;
            entrances.Remove(en);
            FromFirstFrame(en);
            en.At = me.Position;
            entrances.Add(en);
            HideFor(en, me);
        }

        private void DrawEntrances(float now, Quaternion rot)
        {
            int used = 0;
            for (int i = entrances.Count - 1; i >= 0; i--)
            {
                var en = entrances[i];
                float t = now - en.Start;
                if (t > en.Def.Length) { entrances.RemoveAt(i); continue; }
                if (en.Target != null) en.At = en.Target.Position;
                pieces.Clear();
                EntranceFx.Sample(en.Def, t, pieces);
                foreach (var pc in pieces)
                {
                    var w = WorldView.ToWorld(en.At + pc.Ground); w.z = -pc.Z;
                    int order = WorldView.DepthOrder(w) + 2;
                    if (pc.Square) { Square(w, rot * Vector3.right, rot * Vector3.up, pc.Size, pc.Color, order); continue; }
                    if (pc.Bar)
                    {
                        w.z = 0f;
                        Quad(BatchFor(order), w, rot * Vector3.right, rot * Vector3.up, pc.Across - pc.BarWidth / 2f, pc.Z, pc.Across + pc.BarWidth / 2f, pc.Z + pc.BarHeight, pc.Color);
                        continue;
                    }
                    var sp = EntranceFx.Picture(sheets, pc.Sheet, pc.Cell, pc.Width, pc.Height);
                    if (sp == null) continue;
                    if (used == entranceSprites.Count)
                    {
                        var go = new GameObject("entrance");
                        go.transform.SetParent(root, false);
                        entranceSprites.Add(go.AddComponent<SpriteRenderer>());
                    }
                    var r = entranceSprites[used++];
                    r.sprite = sp; r.color = pc.Color; r.sortingOrder = order;
                    r.transform.SetPositionAndRotation(w, rot);
                    r.transform.localScale = Vector3.one * (pc.Size / 100f * WorldView.SpriteUnit);
                    if (!r.enabled) r.enabled = true;
                }
            }
            for (int i = used; i < entranceSprites.Count; i++) if (entranceSprites[i].enabled) entranceSprites[i].enabled = false;
        }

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
// Last modified by raymond at 9:22 AM EST December 13th, 2026
