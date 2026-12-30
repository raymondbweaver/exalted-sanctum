using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal sealed class PluginEffectShape
    {
        private const float Edge = 0.07f;
        private const float BeamHeight = 0.4f;

        private static Material material;
        private readonly GameObject go;
        private readonly Mesh mesh;
        private readonly MeshRenderer renderer;
        private readonly List<Vector3> at = new List<Vector3>();
        private readonly List<Color32> colours = new List<Color32>();
        private readonly List<int> triangles = new List<int>();

        public PluginEffectShape(Transform root)
        {
            if (material == null) material = new Material(Shader.Find("Sprites/Default")) { mainTexture = Texture2D.whiteTexture };
            go = new GameObject("plugin shape");
            go.transform.SetParent(root, false);
            mesh = new Mesh();
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public bool Shown { get { return renderer.enabled && mesh.vertexCount > 0; } }
        public void Show(bool on) { if (renderer.enabled != on) renderer.enabled = on; }

        public void Draw(PluginEffect e, float age, Vector2 place, Vector2 end, int order)
        {
            at.Clear(); colours.Clear(); triangles.Clear();
            if (e.Kind.Id == PluginEffectRules.Beam) Beam(e, age, place, end);
            else Warning(e, age, place);
            mesh.Clear();
            mesh.SetVertices(at);
            mesh.SetColors(colours);
            mesh.SetTriangles(triangles, 0);
            renderer.sortingOrder = order;
        }

        private void Warning(PluginEffect e, float age, Vector2 c)
        {
            float full = e["opacity"], filled = e.Filled(age);
            Color ground = PluginEffectsView.Rgb(e["color"]), fill = ground, edge = ground;
            ground.a = full * 0.4f; fill.a = full * 0.8f; edge.a = Mathf.Min(1f, full + 0.4f);
            switch (e.Kind.Id)
            {
                case PluginEffectRules.Circle:
                    float r = e["radius"], hole = e["inner"];
                    Sector(c, hole, r, 0f, 360f, ground);
                    if (filled > 0f) Sector(c, hole, hole + (r - hole) * filled, 0f, 360f, fill);
                    Sector(c, Mathf.Max(0f, r - Edge), r, 0f, 360f, edge);
                    if (hole > Edge) Sector(c, hole, Mathf.Min(r, hole + Edge), 0f, 360f, edge);
                    break;
                case PluginEffectRules.Cone:
                    float reach = e["radius"], half = e["arc"] / 2f, from = e["angle"] - half, to = e["angle"] + half;
                    Sector(c, 0f, reach, from, to, ground);
                    if (filled > 0f) Sector(c, 0f, reach * filled, from, to, fill);
                    Sector(c, Mathf.Max(0f, reach - Edge), reach, from, to, edge);
                    Box(c, from, 0f, reach, 0f, Edge, edge);
                    Box(c, to, 0f, reach, -Edge, 0f, edge);
                    break;
                case PluginEffectRules.Line:
                    float w = e["width"] / 2f, length = e["length"];
                    Box(c, e["angle"], 0f, length, -w, w, ground);
                    if (filled > 0f) Box(c, e["angle"], 0f, length * filled, -w, w, fill);
                    Frame(c, e["angle"], 0f, length, -w, w, edge);
                    break;
                default:
                    float x = e["width"] / 2f, y = e["height"] / 2f;
                    Box(c, e["angle"], -x, x, -y, y, ground);
                    if (filled > 0f) Box(c, e["angle"], -x * filled, x * filled, -y * filled, y * filled, fill);
                    Frame(c, e["angle"], -x, x, -y, y, edge);
                    break;
            }
        }

        private void Sector(Vector2 c, float inner, float outer, float from, float to, Color colour)
        {
            int steps = Mathf.Max(2, Mathf.CeilToInt((to - from) / 6f));
            for (int i = 0; i <= steps; i++)
            {
                float a = Mathf.Lerp(from, to, (float)i / steps) * Mathf.Deg2Rad;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Point(c + d * inner, 0f, colour);
                Point(c + d * outer, 0f, colour);
                if (i > 0) Quad(at.Count - 4);
            }
        }

        private void Box(Vector2 c, float angle, float x0, float x1, float y0, float y1, Color colour)
        {
            float a = angle * Mathf.Deg2Rad;
            Vector2 along = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), across = new Vector2(-along.y, along.x);
            Point(c + along * x0 + across * y0, 0f, colour);
            Point(c + along * x0 + across * y1, 0f, colour);
            Point(c + along * x1 + across * y0, 0f, colour);
            Point(c + along * x1 + across * y1, 0f, colour);
            Quad(at.Count - 4);
        }

        private void Frame(Vector2 c, float angle, float x0, float x1, float y0, float y1, Color colour)
        {
            float t = Mathf.Min(Edge, Mathf.Min(x1 - x0, y1 - y0) / 2f);
            Box(c, angle, x0, x1, y0, y0 + t, colour);
            Box(c, angle, x0, x1, y1 - t, y1, colour);
            Box(c, angle, x0, x0 + t, y0 + t, y1 - t, colour);
            Box(c, angle, x1 - t, x1, y0 + t, y1 - t, colour);
        }

        private void Beam(PluginEffect e, float age, Vector2 from, Vector2 to)
        {
            var way = to - from;
            if (way.magnitude > PluginEffectRules.MaxBeam) way = way.normalized * PluginEffectRules.MaxBeam;
            float grow = e["growMs"], here = e.On != 0 ? BeamHeight : 0f, there = e.EndOn != 0 ? BeamHeight : 0f;
            float part = grow > 0f ? Mathf.Clamp01(age / grow) : 1f, alpha = e["opacity"] * e.Faded(age), wide = e["width"] * (1f + 0.12f * Mathf.Sin(age / 45f));
            if (part <= 0f || way.sqrMagnitude < 0.0001f) return;
            Color body = PluginEffectsView.Rgb(e["color"]), glow = body, core = PluginEffectsView.Rgb(e["core"]);
            glow.a = alpha * 0.35f; body.a = alpha * 0.8f; core.a = alpha;
            Vector2 end = from + way * part;
            float top = Mathf.Lerp(here, there, part);
            Strip(from, here, end, top, wide, glow);
            Strip(from, here, end, top, wide * 0.6f, body);
            Strip(from, here, end, top, wide * 0.25f, core);
        }

        private void Strip(Vector2 from, float z0, Vector2 to, float z1, float width, Color colour)
        {
            Vector2 up = WorldView.Up;
            Vector3 a = WorldView.ToWorld(from), b = WorldView.ToWorld(to);
            var way = (Vector2)(b - a) + up * (z1 - z0);
            if (way.sqrMagnitude < 0.000001f) way = Vector2.right;
            way.Normalize();
            var across = new Vector3(-way.y, way.x, 0f) * (width / 2f);
            a.z = -z0; b.z = -z1;
            at.Add(a - across); at.Add(a + across); at.Add(b - across); at.Add(b + across);
            Color32 c = colour;
            for (int i = 0; i < 4; i++) colours.Add(c);
            Quad(at.Count - 4);
        }

        private void Point(Vector2 server, float height, Color colour)
        {
            var w = WorldView.ToWorld(server);
            w.z = -height;
            at.Add(w);
            colours.Add(colour);
        }

        private void Quad(int n)
        {
            triangles.Add(n); triangles.Add(n + 1); triangles.Add(n + 2);
            triangles.Add(n + 2); triangles.Add(n + 1); triangles.Add(n + 3);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
