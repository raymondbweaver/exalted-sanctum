using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class Weather
    {
        public const int SnowId = 2;

        private const float Box = 1400f, OriginalHeight = 600f, TicksPerSecond = 60f;
        private const int BehindMap = -32100, OverMap = 32000;

        private const float Rate = 125f, Life = 1.9f, LineLength = 18f, SpeedMin = 8f, SpeedMax = 12f, Sideways = 2f, SizeMin = 0.1f, SizeMax = 0.4f;
        private const float FadeIn = 2699f / 65535f, FadeOut = 57247f / 65535f, SpinMax = 0.0872665f, AngleDegrees = 315f;
        private const int Flakes = 5, MaxFlakes = 400;
        private const float BaseViewRadius = 7f;
        private float snowScale = 1f;

        private struct Kind
        {
            public string Sheet; public int Count; public float Scale, SpeedMin, SpeedMax, Jitter;
        }
        private static readonly Kind Stars = new Kind { Sheet = "stars", Count = 100, Scale = 4f };

        private sealed class Layer
        {
            public Kind Kind;
            public Vector2[] Pos, Speed;
            public float[] Size;
            public Vector2[] Cell;
            public Vector2 CellUv;
            public Vector3[] Verts;
            public Mesh Mesh;
            public GameObject Go;
        }

        private struct Flake { public Vector2 Pos, Velocity; public float Age, Size, Rotation, Spin; public int Cell; }

        private readonly SheetLibrary sheets;
        private readonly GameData data;
        private readonly Transform root;
        private Layer behind;
        private bool snowing;
        private Flake[] flakes;
        private int alive;
        private float spawnDebt;
        private Vector3[] snowVerts;
        private Vector2[] snowUvs;
        private Color32[] snowColors;
        private Mesh snowMesh;
        private GameObject snowGo;

        public Weather(SheetLibrary sheets, GameData data, Transform root) { this.sheets = sheets; this.data = data; this.root = root; }

        public void Set(int weather, int background)
        {
            Clear();
            if (weather == SnowId) StartSnow();
            if (background == 1) behind = Make(Stars, BehindMap);
            if (background == CubesId) MakeCubesAndPillars();
            if (background == SpaceId) MakeSpace();
        }

        public static Color ClearColor(int background)
        {
            if (background == SpaceId) return new Color32(0x08, 0x0A, 0x17, 255);
            if (background == CubesId) return new Color32(16, 3, 22, 255);
            return Color.black;
        }

        public void Clear()
        {
            if (space != null) Object.Destroy(space);
            space = null; spaceStars = null; spinners = null;
            if (behind != null) { Object.Destroy(behind.Mesh); Object.Destroy(behind.Go); }
            behind = null;
            if (snowGo != null) { Object.Destroy(snowMesh); Object.Destroy(snowGo); }
            snowGo = null; snowMesh = null; snowing = false; alive = 0;
        }

        private void StartSnow()
        {
            int cellW, cellH;
            var sheet = sheets.GetSheet("snowflakes", out cellW, out cellH);
            if (sheet == null) return;
            snowing = true;
            flakes = new Flake[MaxFlakes];
            snowVerts = new Vector3[MaxFlakes * 4];
            snowColors = new Color32[MaxFlakes * 4];
            snowUvs = new Vector2[MaxFlakes * 4];
            var tris = new int[MaxFlakes * 6];
            for (int i = 0; i < MaxFlakes; i++)
            {
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            snowMesh = new Mesh();
            snowMesh.MarkDynamic();
            snowMesh.vertices = snowVerts;
            snowMesh.uv = snowUvs;
            snowMesh.colors32 = snowColors;
            snowMesh.triangles = tris;
            snowGo = new GameObject("weather snow");
            snowGo.transform.SetParent(root, false);
            snowGo.AddComponent<MeshFilter>().sharedMesh = snowMesh;
            var r = snowGo.AddComponent<MeshRenderer>();
            r.sharedMaterial = ModelData.MaterialFor(sheet);
            r.sortingOrder = OverMap;
            for (float t = 0f; t < Life; t += 1f / 30f) StepSnow(1f / 30f);
        }

        private void Spawn()
        {
            if (alive >= MaxFlakes) return;
            float speed = Random.Range(SpeedMin, SpeedMax), side = Random.Range(-Sideways, Sideways);
            float a = AngleDegrees * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            var local = new Vector2(-speed * Life / 2f, Random.Range(-LineLength / 2f, LineLength / 2f));
            flakes[alive++] = new Flake
            {
                Pos = new Vector2(local.x * c - local.y * s, local.x * s + local.y * c),
                Velocity = new Vector2(speed * c - side * s, speed * s + side * c),
                Size = Random.Range(SizeMin, SizeMax), Rotation = Random.Range(0f, 1.9914f), Spin = Random.Range(-SpinMax, SpinMax), Cell = Random.Range(0, Flakes)
            };
        }

        private void StepSnow(float dt)
        {
            spawnDebt += Rate * dt;
            for (; spawnDebt >= 1f; spawnDebt -= 1f) Spawn();
            for (int i = alive - 1; i >= 0; i--)
            {
                flakes[i].Age += dt;
                if (flakes[i].Age >= Life) { flakes[i] = flakes[--alive]; continue; }
                flakes[i].Pos += flakes[i].Velocity * dt;
                flakes[i].Rotation += flakes[i].Spin * dt;
            }
        }

        private void DrawSnow(Vector3 center)
        {
            for (int i = 0; i < MaxFlakes; i++)
            {
                int v = i * 4;
                if (i >= alive) { snowVerts[v] = snowVerts[v + 1] = snowVerts[v + 2] = snowVerts[v + 3] = Vector3.zero; continue; }
                var f = flakes[i];
                float life = f.Age / Life, alpha = life < FadeIn ? life / FadeIn : life > FadeOut ? (1f - life) / (1f - FadeOut) : 1f;
                byte a = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(alpha));
                float h = f.Size / 2f, cr = Mathf.Cos(f.Rotation) * h, sr = Mathf.Sin(f.Rotation) * h;
                snowVerts[v] = new Vector3(f.Pos.x - cr + sr, f.Pos.y - sr - cr, 0f); snowVerts[v + 1] = new Vector3(f.Pos.x + cr + sr, f.Pos.y + sr - cr, 0f);
                snowVerts[v + 2] = new Vector3(f.Pos.x + cr - sr, f.Pos.y + sr + cr, 0f); snowVerts[v + 3] = new Vector3(f.Pos.x - cr - sr, f.Pos.y - sr + cr, 0f);
                for (int k = 0; k < 4; k++) snowColors[v + k] = new Color32(255, 255, 255, a);
                float u0 = f.Cell / (float)Flakes, u1 = (f.Cell + 1) / (float)Flakes;
                snowUvs[v] = new Vector2(u0, 0f); snowUvs[v + 1] = new Vector2(u1, 0f); snowUvs[v + 2] = new Vector2(u1, 1f); snowUvs[v + 3] = new Vector2(u0, 1f);
            }
            snowMesh.vertices = snowVerts;
            snowMesh.colors32 = snowColors;
            snowMesh.uv = snowUvs;
            snowMesh.bounds = new Bounds(Vector3.zero, new Vector3(80f, 80f, 2f));
            snowGo.transform.position = new Vector3(center.x, center.y, 0f);
        }

        private Layer Make(Kind kind, int order)
        {
            int cellW, cellH;
            var sheet = sheets.GetSheet(kind.Sheet, out cellW, out cellH);
            if (sheet == null) return null;
            int cols = Mathf.Max(1, sheet.width / cellW), rows = Mathf.Max(1, sheet.height / cellH);
            int n = kind.Count;
            var l = new Layer
            {
                Kind = kind, Pos = new Vector2[n], Speed = new Vector2[n], Size = new float[n], Cell = new Vector2[n], Verts = new Vector3[n * 4],
                CellUv = new Vector2(1f / cols, 1f / rows)
            };
            var uvs = new Vector2[n * 4];
            var tris = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                l.Pos[i] = new Vector2(Random.value * Box - Box / 2f, Random.value * Box - Box / 2f);
                l.Speed[i] = new Vector2(Random.Range(kind.SpeedMin, kind.SpeedMax), Random.Range(kind.SpeedMin, kind.SpeedMax));
                l.Size[i] = cellW * kind.Scale * (0.5f + 0.5f * Random.value);
                var cell = new Vector2(Random.Range(0, cols) * l.CellUv.x, Random.Range(0, rows) * l.CellUv.y);
                uvs[i * 4] = cell; uvs[i * 4 + 1] = cell + new Vector2(l.CellUv.x, 0f);
                uvs[i * 4 + 2] = cell + l.CellUv; uvs[i * 4 + 3] = cell + new Vector2(0f, l.CellUv.y);
                int v = i * 4, t = i * 6;
                tris[t] = v; tris[t + 1] = v + 2; tris[t + 2] = v + 1; tris[t + 3] = v; tris[t + 4] = v + 3; tris[t + 5] = v + 2;
            }
            l.Mesh = new Mesh();
            l.Mesh.MarkDynamic();
            l.Mesh.vertices = l.Verts;
            l.Mesh.uv = uvs;
            var white = new Color32[n * 4];
            for (int i = 0; i < white.Length; i++) white[i] = new Color32(255, 255, 255, 255);
            l.Mesh.colors32 = white;
            l.Mesh.triangles = tris;
            l.Go = new GameObject("weather " + kind.Sheet);
            l.Go.transform.SetParent(root, false);
            l.Go.AddComponent<MeshFilter>().sharedMesh = l.Mesh;
            var r = l.Go.AddComponent<MeshRenderer>();
            r.sharedMaterial = ModelData.MaterialFor(sheet);
            r.sortingOrder = order;
            return l;
        }

        public void Tick(Vector3 center, float tilesHigh, float dt)
        {
            if (snowing)
            {
                StepSnow(Mathf.Min(dt, 0.1f));
                DrawSnow(center);
                snowScale = Mathf.Max(1f, tilesHigh / 2f / BaseViewRadius);
                snowGo.transform.localScale = new Vector3(snowScale, snowScale, 1f);
            }
            if (behind != null) Step(behind, center, tilesHigh, dt);
            if (space != null) StepSpace(center);
        }

        public const int SpaceId = 4;
        private const int SpaceTries = 100;
        private const float SpaceHalf = 10f, SpaceGap = 2f;

        private sealed class SpaceStar
        {
            public SpriteRenderer Renderer;
            public ObjectInfo Info;
            public int Next = -1, Running = -1, FrameStart;
        }

        private GameObject space;
        private SpaceStar[] spaceStars;

        private void MakeSpace()
        {
            var kinds = new System.Collections.Generic.List<ObjectInfo>();
            foreach (var o in data.Objects.Values) if (o.BgObject && o.Texture.IsValid) kinds.Add(o);
            if (kinds.Count == 0) return;
            space = new GameObject("weather space");
            space.transform.SetParent(root, false);
            var placed = new System.Collections.Generic.List<Vector2>();
            var stars = new System.Collections.Generic.List<SpaceStar>();
            for (int i = 0; i < SpaceTries; i++)
            {
                var at = new Vector2(Random.Range(-SpaceHalf, SpaceHalf), Random.Range(-SpaceHalf, SpaceHalf));
                float scale = Random.Range(0.5f, 1f) * 2f;
                bool near = false;
                foreach (var p in placed) if ((p - at).sqrMagnitude < SpaceGap * SpaceGap) { near = true; break; }
                if (near) continue;
                placed.Add(at);
                var info = kinds[Random.Range(0, kinds.Count)];
                var go = new GameObject("space " + info.Id);
                go.transform.SetParent(space.transform, false);
                go.transform.localPosition = new Vector3(at.x, -at.y, 0f);
                go.transform.localScale = new Vector3(scale, scale, 1f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sprite = sheets.Get(info.Texture);
                r.sortingOrder = BehindMap;
                stars.Add(new SpaceStar { Renderer = r, Info = info });
            }
            spaceStars = stars.ToArray();
        }

        public const int CubesId = 3;
        private const float CubesHalfW = 20f, CubesHalfH = 15f, SpinFps = 6.666f, SpinPhaseStep = 0.025f;
        private const float TexelsPerTile = 8f, ExaltPixelsPerUnit = 100f, PillarContent = 1.5f, ShapeContent = 4f;
        private const int CubesSpots = 10;

        private sealed class Spinner { public SpriteRenderer Renderer; public Sprite[] Frames; public float Phase; }
        private Spinner[] spinners;

        private void MakeCubesAndPillars()
        {
            var pillars = new System.Collections.Generic.List<Sprite>();
            for (int i = 0; i < 8; i++) { var p = sheets.Get("thirdDimensionPillars", i); if (p != null) pillars.Add(p); }
            var strips = new System.Collections.Generic.List<Sprite[]>();
            for (int k = 0; k < 3; k++) strips.Add(Strip("thirdDimensionShapes16x16", k * 6, 6));
            for (int k = 0; k < 3; k++) strips.Add(Strip("thirdDimensionShapes8x8", k * 4, 4));
            strips.RemoveAll(s => s == null);
            if (pillars.Count == 0 || strips.Count == 0) return;
            space = new GameObject("weather third dimension");
            space.transform.SetParent(root, false);
            var placed = new System.Collections.Generic.List<Vector3>();
            var spin = new System.Collections.Generic.List<Spinner>();
            for (int i = 0; i < SpaceTries; i++)
            {
                bool pillar = Random.value < 0.5f;
                float scale = pillar ? Random.Range(2f, 4f) : Random.Range(0.7f, 1.5f);
                var at = Vector2.zero;
                bool free = false;
                for (int t = 0; t < CubesSpots && !free; t++)
                {
                    at = new Vector2(Random.Range(-CubesHalfW, CubesHalfW), Random.Range(-CubesHalfH, CubesHalfH));
                    free = true;
                    foreach (var p in placed) if ((new Vector2(p.x, p.y) - at).sqrMagnitude < p.z * p.z) { free = false; break; }
                }
                if (!free) continue;
                placed.Add(new Vector3(at.x, at.y, scale));
                var go = new GameObject(pillar ? "pillar" : "shape");
                go.transform.SetParent(space.transform, false);
                go.transform.localPosition = new Vector3(at.x, -at.y, 0f);
                float size = scale * (pillar ? PillarContent : ShapeContent) * TexelsPerTile / ExaltPixelsPerUnit;
                go.transform.localScale = new Vector3(size, size, 1f);
                var r = go.AddComponent<SpriteRenderer>();
                r.sortingOrder = BehindMap;
                if (pillar) { r.sprite = pillars[Random.Range(0, pillars.Count)]; continue; }
                var strip = strips[Random.Range(0, strips.Count)];
                r.sprite = strip[0];
                spin.Add(new Spinner { Renderer = r, Frames = strip, Phase = Random.Range(0, 20) * SpinPhaseStep });
            }
            spinners = spin.ToArray();
        }

        private Sprite[] Strip(string sheet, int first, int count)
        {
            var frames = new Sprite[count];
            for (int i = 0; i < count; i++) if ((frames[i] = sheets.Get(sheet, first + i)) == null) return null;
            return frames;
        }

        private void StepSpace(Vector3 center)
        {
            space.transform.SetPositionAndRotation(new Vector3(center.x, center.y, 0f), WorldView.CamRotation);
            if (spinners != null)
                foreach (var s in spinners)
                {
                    var frame = s.Frames[(int)((Time.time + s.Phase) * SpinFps) % s.Frames.Length];
                    if (s.Renderer.sprite != frame) s.Renderer.sprite = frame;
                }
            if (spaceStars == null) return;
            int now = (int)(Time.time * 1000f);
            foreach (var s in spaceStars)
            {
                if (s.Info.Animations.Count == 0) continue;
                var a = s.Info.Animations[0];
                if (s.Next < 0) s.Next = now + (int)(a.PeriodMs * Random.value);
                if (s.Running < 0 && now >= s.Next)
                {
                    s.Next = now + Mathf.Max(1, a.PeriodMs);
                    if (Random.value <= a.Prob) { s.Running = 0; s.FrameStart = now; }
                }
                TextureRef picture = s.Info.Texture;
                if (s.Running >= 0)
                {
                    int t = now - s.FrameStart, k = 0;
                    while (k < a.Frames.Count && t >= a.Frames[k].TimeMs) { t -= a.Frames[k].TimeMs; k++; }
                    if (k >= a.Frames.Count) s.Running = -1;
                    else if (a.Frames[k].Textures.Count > 0) picture = a.Frames[k].Textures[0];
                }
                var sprite = sheets.Get(picture);
                if (sprite != null && s.Renderer.sprite != sprite) s.Renderer.sprite = sprite;
            }
        }

        private static void Step(Layer l, Vector3 center, float tilesHigh, float dt)
        {
            float ticks = dt * TicksPerSecond, half = Box / 2f, unit = tilesHigh / OriginalHeight;
            float jitter = l.Kind.Jitter;
            for (int i = 0; i < l.Pos.Length; i++)
            {
                var p = l.Pos[i];
                p.x += (l.Speed[i].x + Random.value * jitter) * ticks;
                p.y += (l.Speed[i].y + Random.value * jitter) * ticks;
                if (p.x > half) p.x -= Box; else if (p.x < -half) p.x += Box;
                if (p.y > half) p.y -= Box; else if (p.y < -half) p.y += Box;
                l.Pos[i] = p;
                float s = l.Size[i] / 2f * unit, x = p.x * unit, y = -p.y * unit;
                int v = i * 4;
                l.Verts[v] = new Vector3(x - s, y - s, 0f); l.Verts[v + 1] = new Vector3(x + s, y - s, 0f);
                l.Verts[v + 2] = new Vector3(x + s, y + s, 0f); l.Verts[v + 3] = new Vector3(x - s, y + s, 0f);
            }
            l.Mesh.vertices = l.Verts;
            float reach = half * unit * 1.5f;
            l.Mesh.bounds = new Bounds(Vector3.zero, new Vector3(reach * 2f, reach * 2f, 2f));
            l.Go.transform.position = new Vector3(center.x, center.y, 0f);
        }
    }
}
// Last modified by raymond at 6:35 PM EST December 17th, 2026
