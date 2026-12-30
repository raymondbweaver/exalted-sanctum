using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Rendering;

namespace ExaltedSanctum.Game
{
    internal sealed class PluginLookMesh
    {
        private static Shader shader;
        private static Material plain;
        private readonly GameObject go;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private Material pictured;
        private Material[] both;
        private readonly List<Vector3> at = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<Vector3> light = new List<Vector3>();
        private readonly List<Color32> colours = new List<Color32>();
        private readonly List<int> under = new List<int>(), over = new List<int>();
        private float[] waveAt = new float[0];

        private readonly Shader own;
        public Material Pictured { get { return pictured; } }

        public PluginLookMesh(Transform root, Shader ownShader = null)
        {
            own = ownShader;
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (plain == null) plain = new Material(shader) { mainTexture = Texture2D.whiteTexture };
            go = new GameObject("plugin look");
            go.transform.SetParent(root, false);
            mesh = new Mesh();
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public bool Shown { get { return renderer.enabled && mesh.vertexCount > 0; } }
        public int Corners { get { return at.Count; } }
        public void Show(bool on) { if (renderer.enabled != on) renderer.enabled = on; }

        public void Destroy()
        {
            if (go != null) Object.Destroy(go);
            Object.Destroy(mesh);
            if (pictured != null) Object.Destroy(pictured);
        }

        public void Begin() { at.Clear(); uv.Clear(); light.Clear(); colours.Clear(); under.Clear(); over.Clear(); }

        public void End(Texture2D picture, int order)
        {
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.SetUVs(0, uv);
            if (own != null) mesh.SetUVs(1, light);
            mesh.SetColors(colours);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(under, 0);
            mesh.SetTriangles(over, 1);
            if (both == null) both = new[] { plain, plain };
            var first = plain;
            if (picture != null)
            {
                if (pictured == null) pictured = new Material(own != null ? own : shader);
                if (pictured.mainTexture != picture) pictured.mainTexture = picture;
                first = pictured;
            }
            if (both[0] != first || renderer.sharedMaterials.Length != 2) { both[0] = first; renderer.sharedMaterials = both; }
            renderer.sortingOrder = order;
        }

        public struct Coat
        {
            public Color Colour, Shine;
            public float Tiles, FlowX, FlowY, Wave, WaveTurn, WavePhase, ShineTurn, ShinePhase, ShineTiles;
            public int Parts;
        }

        public static Coat CoatOf(PluginLook k, double ms, float shown)
        {
            float tiles = k["tiles"];
            var c = new Coat { Tiles = tiles, Wave = k["wave"], WaveTurn = 2f * Mathf.PI / k["waveTiles"], ShineTiles = k["shineTiles"] };
            c.FlowX = (float)(ms / 1000.0 * k["flowX"] % tiles);
            c.FlowY = (float)(ms / 1000.0 * k["flowY"] % tiles);
            c.WavePhase = (float)(ms / k["waveMs"] % 1.0) * 2f * Mathf.PI;
            c.ShinePhase = (float)(ms / k["shineMs"] % 1.0) * 2f * Mathf.PI;
            c.ShineTurn = 2f * Mathf.PI / c.ShineTiles;
            c.Colour = PluginEffectsView.Rgb(k["color"]);
            c.Colour.a = k["opacity"] * k.Pulse(ms) * shown;
            c.Shine = PluginEffectsView.Rgb(k["shineColor"]);
            c.Shine.a = k["shine"] * shown;
            c.Parts = c.Wave > 0f || c.Shine.a > 0f || k["soft"] > 0f ? 3 : 1;
            return c;
        }

        private static Vector2 Read(ref Coat c, Vector2 p, float waveX, float waveY)
        {
            return new Vector2((p.x - c.FlowX + c.Wave * waveX) / c.Tiles, -(p.y - c.FlowY + c.Wave * waveY) / c.Tiles);
        }

        private static float Band(ref Coat c, float along)
        {
            float s = Mathf.Cos(along * c.ShineTurn - c.ShinePhase);
            return s <= 0.6f ? 0f : (s - 0.6f) * (s - 0.6f) * 6.25f;
        }

        public void Squares(ref Coat c, int x0, int y0, int w, int h, bool[] wanted, Vector2 drift, System.Func<float, float, float> fade)
        {
            int n = c.Parts, across = w * n + 1, down = h * n + 1, first = at.Count;
            if (waveAt.Length < across + down) waveAt = new float[across + down];
            for (int i = 0; i < across; i++) waveAt[i] = Mathf.Sin((x0 + (float)i / n) * c.WaveTurn + c.WavePhase);
            for (int j = 0; j < down; j++) waveAt[across + j] = Mathf.Sin((y0 + (float)j / n) * c.WaveTurn + c.WavePhase);
            bool picture = c.Colour.a > 0f, shine = c.Shine.a > 0f;
            for (int layer = 0; layer < 2; layer++)
            {
                if (layer == 0 ? !picture : !shine) continue;
                for (int j = 0; j < down; j++)
                    for (int i = 0; i < across; i++)
                    {
                        float x = x0 + (float)i / n, y = y0 + (float)j / n;
                        var colour = layer == 0 ? c.Colour : c.Shine;
                        if (layer == 1) colour.a *= Band(ref c, x + y * 0.5f);
                        if (fade != null) colour.a *= fade(x, y);
                        at.Add(new Vector3(x, -y, 0f));
                        colours.Add(colour);
                        uv.Add(Read(ref c, new Vector2(x, y) - drift, waveAt[across + j], waveAt[i]));
                    }
                var into = layer == 0 ? under : over;
                for (int sy = 0; sy < h; sy++)
                    for (int sx = 0; sx < w; sx++)
                    {
                        if (!wanted[sy * w + sx]) continue;
                        for (int j = sy * n; j < sy * n + n; j++)
                            for (int i = sx * n; i < sx * n + n; i++) Cell(into, first + j * across + i, across);
                    }
                first = at.Count;
            }
        }

        private static void Cell(List<int> into, int a, int row)
        {
            into.Add(a); into.Add(a + 1); into.Add(a + row);
            into.Add(a + 1); into.Add(a + row + 1); into.Add(a + row);
        }

        public void Face(ref Coat c, Vector3 corner, Vector3 along, Vector3 down, Vector2 from, float height)
        {
            int n = c.Parts, tall = n * Mathf.Max(1, Mathf.RoundToInt(height));
            for (int layer = 0; layer < 2; layer++)
            {
                if ((layer == 0 ? c.Colour.a : c.Shine.a) <= 0f) continue;
                int first = at.Count;
                for (int j = 0; j <= tall; j++)
                    for (int i = 0; i <= n; i++)
                    {
                        float a = (float)i / n, d = (float)j / tall;
                        var p = from + new Vector2(a, d * height);
                        var colour = layer == 0 ? c.Colour : c.Shine;
                        if (layer == 1) colour.a *= Band(ref c, p.x + p.y * 0.5f);
                        at.Add(corner + along * a + down * d);
                        colours.Add(colour);
                        uv.Add(Read(ref c, p, Mathf.Sin(p.y * c.WaveTurn + c.WavePhase), Mathf.Sin(p.x * c.WaveTurn + c.WavePhase)));
                    }
                for (int j = 0; j < tall; j++) for (int i = 0; i < n; i++) Cell(layer == 0 ? under : over, first + j * (n + 1) + i, n + 1);
            }
        }

        public void Piece(List<float> corners, Color colour)
        {
            int first = at.Count, n = corners.Count / 4;
            for (int i = 0; i < n; i++)
            {
                at.Add(new Vector3(corners[4 * i], -corners[4 * i + 1], 0f));
                uv.Add(new Vector2(corners[4 * i + 2], corners[4 * i + 3]));
                colours.Add(colour);
                light.Add(Vector3.zero);
            }
            for (int i = 2; i < n; i++) { under.Add(first); under.Add(first + i - 1); under.Add(first + i); }
        }

        public void Light(List<float> corners, PluginBeneathPicture p, double ms)
        {
            int n = corners.Count / 4, first = light.Count - n;
            for (int i = 0; i < n; i++)
            {
                Color glow;
                float dark = PluginLooksView.DarkAt(corners[4 * i], corners[4 * i + 1], ms, out glow);
                light[first + i] = new Vector3(p.Answer(dark, glow.r), p.Answer(dark, glow.g), p.Answer(dark, glow.b));
            }
        }

        public void Disc(Vector2 middle, float radius, Color colour)
        {
            const int Turns = 32, Rings = 6;
            int first = at.Count;
            for (int r = 0; r <= Rings; r++)
                for (int i = 0; i <= Turns; i++)
                {
                    float part = (float)r / Rings, angle = i * 2f * Mathf.PI / Turns;
                    var c = colour;
                    c.a *= PluginLooksView.Reach(part);
                    at.Add(new Vector3(middle.x + Mathf.Cos(angle) * radius * part, -(middle.y + Mathf.Sin(angle) * radius * part), 0f));
                    colours.Add(c);
                    uv.Add(Vector2.zero);
                }
            for (int r = 0; r < Rings; r++) for (int i = 0; i < Turns; i++) Cell(under, first + r * (Turns + 1) + i, Turns + 1);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
