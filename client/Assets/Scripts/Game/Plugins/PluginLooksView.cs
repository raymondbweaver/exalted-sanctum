using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class PluginLooksView
    {
        private const int BelowOrder = -32600, GroundOrder = -31500, AboveOrder = 29900, LightOrder = GroundOrder + 100, DarkOrder = 31500;
        internal const int Reaches = 24;
        internal const int AboveGround = LightOrder + 100;

        private sealed class Shown
        {
            public PluginLook Look;
            public float Part;
            public PluginLookMesh Mesh;
            public readonly Dictionary<int, PluginLookMesh> Walls = new Dictionary<int, PluginLookMesh>();
            public bool[] Wanted = new bool[0];
        }

        private static readonly List<Shown> looks = new List<Shown>();
        private static readonly List<Shown> lights = new List<Shown>();
        private static readonly List<int> gone = new List<int>();
        private static readonly Dictionary<string, Texture2D> pictures = new Dictionary<string, Texture2D>();
        private static SheetLibrary sheets;
        private static int world;

        internal static void On(PluginLookPacket p, SheetLibrary library)
        {
            var m = p.Message;
            if (m == null) Debug.LogWarning("[looks] dropped: " + p.Wrong);
            else if (m.Kind == PluginLookMessage.Kinds.All) { Set(m.Looks, library); world = m.World; }
            else if (m.World == world) Change(m.Id, m.Shown);
        }

        public static void Set(IEnumerable<PluginLook> all, SheetLibrary library)
        {
            Clear();
            sheets = library;
            foreach (var k in all) looks.Add(new Shown { Look = k, Part = k.Shown ? 1f : 0f });
        }

        public static void Change(int id, bool shown)
        {
            foreach (var s in looks) if (s.Look.Id == id) s.Look.Shown = shown;
        }

        public static void Clear()
        {
            foreach (var s in looks) Drop(s);
            looks.Clear();
            world = 0;
        }

        internal static void SwapPlugins()
        {
            Clear();
            foreach (var t in pictures.Values) if (t != null) Object.Destroy(t);
            pictures.Clear();
        }

        private static void Drop(Shown s)
        {
            if (s.Mesh != null) s.Mesh.Destroy();
            s.Mesh = null;
            foreach (var m in s.Walls.Values) m.Destroy();
            s.Walls.Clear();
        }

        internal static float Reach(float part)
        {
            float v = 1f - part * part;
            return part >= 1f ? 0f : v * v;
        }

        public static void Draw(WorldView world, Transform root, WorldObject player, float dt)
        {
            if (looks.Count == 0 || player == null) return;
            double ms = Time.timeAsDouble * 1000.0;
            lights.Clear();
            foreach (var s in looks)
            {
                s.Part = Mathf.MoveTowards(s.Part, s.Look.Shown ? 1f : 0f, dt * 1000f / s.Look["fadeMs"]);
                if (s.Part > 0f && s.Look.IsLight) lights.Add(s);
            }
            for (int i = 0; i < looks.Count; i++)
            {
                var s = looks[i];
                if (s.Part <= 0f) { Drop(s); continue; }
                if (s.Look.Kind.Id == PluginLookRules.Wall) { DrawWalls(world, root, s, player.Position, ms); continue; }
                if (s.Mesh == null) s.Mesh = new PluginLookMesh(root);
                s.Mesh.Begin();
                bool any = s.Look.IsLight ? DrawLight(s, player.Position, ms) : DrawSquares(world, s, player.Position, ms);
                s.Mesh.Show(any);
                if (any) s.Mesh.End(s.Look.Content.Length > 0 ? Picture(s.Look.Content, s.Look.Cell(ms)) : null, OrderOf(s.Look) + i);
            }
        }

        private static int OrderOf(PluginLook k)
        {
            if (k.IsLight) return LightOrder;
            if (k.Kind.Id == PluginLookRules.Dark) return DarkOrder;
            int depth = k.Kind.Id == PluginLookRules.Layer ? (int)k["depth"] : PluginLookRules.DepthGround;
            return depth == PluginLookRules.DepthBelow ? BelowOrder : depth == PluginLookRules.DepthAbove ? AboveOrder : GroundOrder;
        }

        private static bool DrawLight(Shown s, Vector2 player, double ms)
        {
            var k = s.Look;
            float radius = k["radius"], strength = k["strength"] * k.Pulse(ms) * s.Part;
            var middle = new Vector2(k.X0 + 0.5f, k.Y0 + 0.5f);
            if (strength <= 0f || (middle - player).magnitude > Reaches + radius) return false;
            var c = PluginEffectsView.Rgb(k["color"]);
            c.a = strength;
            s.Mesh.Disc(middle, radius, c);
            return true;
        }

        private static bool DrawSquares(WorldView world, Shown s, Vector2 player, double ms)
        {
            var k = s.Look;
            int px = Mathf.FloorToInt(player.x), py = Mathf.FloorToInt(player.y);
            int x0 = Mathf.Max(k.X0, px - Reaches), y0 = Mathf.Max(k.Y0, py - Reaches), x1 = Mathf.Min(k.X1, px + Reaches), y1 = Mathf.Min(k.Y1, py + Reaches);
            if (x1 < x0 || y1 < y0) return false;
            int w = x1 - x0 + 1, h = y1 - y0 + 1;
            if (s.Wanted.Length < w * h) s.Wanted = new bool[w * h];
            bool dark = k.Kind.Id == PluginLookRules.Dark, any = false;
            int depth = k.Kind.Id == PluginLookRules.Layer ? (int)k["depth"] : -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool on = dark || depth == PluginLookRules.DepthAbove || depth == PluginLookRules.DepthBelow || world.LookGround(x0 + x, y0 + y, k.Target);
                    s.Wanted[y * w + x] = on;
                    any |= on;
                }
            if (!any) return false;
            float soft = k["soft"];
            System.Func<float, float, float> fade = null;
            PluginLookMesh.Coat coat;
            if (dark)
            {
                var c = PluginEffectsView.Rgb(k["color"]);
                c.a = k["strength"] * s.Part;
                coat = new PluginLookMesh.Coat { Colour = c, Tiles = 1f, Parts = 2 };
                fade = (x, y) => Soft(k, soft, x, y) * Unlit(x, y, ms);
            }
            else
            {
                coat = PluginLookMesh.CoatOf(k, ms, s.Part);
                if (soft > 0f) fade = (x, y) => Soft(k, soft, x, y);
            }
            s.Mesh.Squares(ref coat, x0, y0, w, h, s.Wanted, player * k["drift"], fade);
            return true;
        }

        private static float Soft(PluginLook k, float soft, float x, float y)
        {
            if (soft <= 0f) return 1f;
            float inside = Mathf.Min(Mathf.Min(x - k.X0, k.X1 + 1 - x), Mathf.Min(y - k.Y0, k.Y1 + 1 - y));
            return Mathf.Clamp01(inside / soft);
        }

        private static float Unlit(float x, float y, double ms)
        {
            float left = 1f;
            foreach (var s in lights) left *= 1f - s.Look["clears"] * Near(s, x, y, ms);
            return left;
        }

        internal static bool AnyLight { get { foreach (var s in looks) if (s.Part > 0f && (s.Look.IsLight || s.Look.Kind.Id == PluginLookRules.Dark)) return true; return false; } }

        internal static float DarkAt(float x, float y, double ms, out Color glow)
        {
            float open = 1f, unlit = 1f;
            glow = Color.clear;
            foreach (var s in looks)
            {
                var k = s.Look;
                if (s.Part <= 0f) continue;
                if (k.IsLight)
                {
                    float near = Near(s, x, y, ms);
                    if (near <= 0f) continue;
                    unlit *= 1f - k["clears"] * near;
                    glow += PluginEffectsView.Rgb(k["color"]) * (k["strength"] * near);
                }
                else if (k.Kind.Id == PluginLookRules.Dark && x >= k.X0 && x <= k.X1 + 1 && y >= k.Y0 && y <= k.Y1 + 1) open *= 1f - k["strength"] * s.Part * Soft(k, k["soft"], x, y);
            }
            return (1f - open) * unlit;
        }

        private static float Near(Shown s, float x, float y, double ms)
        {
            var k = s.Look;
            float dx = x - k.X0 - 0.5f, dy = y - k.Y0 - 0.5f, r = k["radius"], d = dx * dx + dy * dy;
            return d < r * r ? k.Pulse(ms) * s.Part * Reach(Mathf.Sqrt(d) / r) : 0f;
        }

        private static void DrawWalls(WorldView world, Transform root, Shown s, Vector2 player, double ms)
        {
            var k = s.Look;
            var coat = PluginLookMesh.CoatOf(k, ms, s.Part);
            var picture = k.Content.Length > 0 ? Picture(k.Content, k.Cell(ms)) : null;
            gone.Clear();
            foreach (var pair in s.Walls) gone.Add(pair.Key);
            foreach (var w in world.LookWalls)
            {
                int x = Mathf.FloorToInt(w.Position.x), y = Mathf.FloorToInt(w.Position.y);
                if (w.Culled || w.Info.Type != k.Target || !k.Covers(x, y) || Mathf.Abs(w.Position.x - player.x) > Reaches || Mathf.Abs(w.Position.y - player.y) > Reaches) continue;
                PluginLookMesh m;
                if (!s.Walls.TryGetValue(w.Id, out m)) s.Walls[w.Id] = m = new PluginLookMesh(root);
                gone.Remove(w.Id);
                m.Begin();
                WorldView.CoverWall(w, m, ref coat, (int)k["faces"]);
                m.Show(m.Corners > 0);
                if (m.Corners > 0) m.End(picture, w.Faces[0].sortingOrder + 1);
            }
            foreach (int id in gone) { s.Walls[id].Destroy(); s.Walls.Remove(id); }
        }

        internal static Texture2D Picture(string sheet, int cell, SheetLibrary library)
        {
            sheets = library;
            return Picture(sheet, cell);
        }

        private static Texture2D Picture(string sheet, int cell)
        {
            string key = sheet + "#" + cell;
            Texture2D t;
            if (!pictures.TryGetValue(key, out t)) pictures[key] = t = sheets.Repeating(sheet, cell);
            return t;
        }

    }

    public sealed partial class WorldView
    {
        internal List<WorldObject> LookWalls { get { return walls; } }

        internal bool LookGround(int x, int y, int type)
        {
            int t;
            return groundAt.TryGetValue(Key(x, y), out t) && t != EmptyGround && (type == 0 || t == type);
        }

        internal static void CoverWall(WorldObject w, PluginLookMesh m, ref PluginLookMesh.Coat coat, int faces)
        {
            const float Hair = 0.004f;
            float tall = w.Info.Class == "DoubleWall" ? 2f * WallHeight : WallHeight;
            var c = ToWorld(w.Position);
            if (faces != PluginLookRules.FacesSides && w.Faces[0].enabled)
                m.Face(ref coat, c + new Vector3(-0.5f, 0.5f, -tall - Hair), Vector3.right, Vector3.down, new Vector2(w.Position.x - 0.5f, w.Position.y - 0.5f), 1f);
            if (faces == PluginLookRules.FacesTop) return;
            for (int k = 0; k < 4; k++)
            {
                if (!w.Faces[k + 1].enabled || w.Faces[k + 1].color != Color.white) continue;
                var n = SideNormals[k];
                var along = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.down;
                float first = Mathf.Abs(n.y) > 0.5f ? w.Position.x - 0.5f : w.Position.y - 0.5f;
                var middle = c + new Vector3(n.x, n.y, 0f) * (0.5f + Hair);
                m.Face(ref coat, middle - along * 0.5f + new Vector3(0f, 0f, -tall), along, new Vector3(0f, 0f, tall), new Vector2(first, n.y < -0.5f ? w.Position.y + 0.5f : 0f), tall);
            }
        }
    }

    public sealed partial class SheetLibrary
    {
        internal Texture2D Repeating(string sheet, int index)
        {
            SheetDef def;
            if (!defs.TryGetValue(sheet, out def)) return null;
            var all = GetPixels(def.file);
            int perRow = System.Math.Max(1, all.W / def.cellW), x = index % perRow * def.cellW, y = all.H - (index / perRow + 1) * def.cellH;
            if (y < 0 || x + def.cellW > all.W) return null;
            var t = new Texture2D(def.cellW, def.cellH, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            t.SetPixels(all.GetPixels(x, y, def.cellW, def.cellH));
            t.Apply(false, true);
            return t;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
