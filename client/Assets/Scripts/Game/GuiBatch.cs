using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class GuiBatch
    {
        private struct Quad
        {
            public float X0, Y0, X1, Y1, U0, V0, U1, V1, Z; public Color C;
            public bool Turned; public float X2, Y2, X3, Y3;
        }

        private sealed class Run
        {
            public bool Text;
            public Texture Tex;
            public int Key;
            public bool Solo;
            public readonly List<int> Items = new List<int>();
            public Rect Bounds;
        }

        private static readonly List<Quad> quads = new List<Quad>();
        private static readonly List<Rect> boxes = new List<Rect>();
        private static readonly List<int> refs = new List<int>();
        private static readonly List<Run> runs = new List<Run>();
        private static readonly List<Run> spare = new List<Run>();
        private static readonly List<int> handles = new List<int>();
        private static Material material;
        private static bool looked;
        private const int Look = 32;
        private const float SnapX = 0.48f, SnapY = 0.52f, TieBand = 0.0005f;

        private static bool Tie(float v, float snap)
        {
            float s = (float)(v + snap);
            return Mathf.Abs(s - Mathf.Round(s)) < TieBand;
        }
        private static int frame;

        private static bool inPass;
        private static int passFrame;
        private static float passW, passH;
        internal static void BeginPass() { passFrame = Time.frameCount; passW = UnityEngine.Screen.width; passH = UnityEngine.Screen.height; inPass = true; }
        internal static void EndPass() { inPass = false; }
        private static int FrameNow { get { return inPass ? passFrame : Time.frameCount; } }
        private static float ScreenW { get { return inPass ? passW : UnityEngine.Screen.width; } }
        private static float ScreenH { get { return inPass ? passH : UnityEngine.Screen.height; } }

        public static int Draws, Batched, Direct, Skipped;

        public static bool Keeping { get { return true; } }

        private static Material Material()
        {
            if (looked) return material;
            looked = true;
            try
            {
                var p = typeof(GUI).GetProperty("blendMaterial", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                var m = p != null ? p.GetValue(null, null) as Material : null;
                if (m != null) material = new Material(m) { hideFlags = HideFlags.HideAndDontSave };
            }
            catch (System.Exception e) { Debug.LogWarning("GuiBatch: " + e.Message); }
            if (material == null) Debug.LogWarning("GuiBatch: no GUI.blendMaterial, every texture is drawn on its own");
            return material;
        }

        private static readonly Rect Whole = new Rect(0f, 0f, 1f, 1f);

        public static void DrawTexture(Rect r, Texture t) { Add(r, t, Whole); }

        public static void DrawTexture(Rect r, Texture t, ScaleMode mode)
        {
            if (t == null) return;
            if (mode == ScaleMode.StretchToFill) { Add(r, t, Whole); return; }
            if (mode == ScaleMode.ScaleToFit)
            {
                float image = (float)t.width / t.height, dest = r.width / r.height;
                if (dest > image)
                {
                    float s = image / dest;
                    Add(new Rect(r.xMin + r.width * (1.0f - s) * .5f, r.yMin, s * r.width, r.height), t, Whole);
                }
                else
                {
                    float s = dest / image;
                    Add(new Rect(r.xMin, r.yMin + r.height * (1.0f - s) * .5f, r.width, s * r.height), t, Whole);
                }
                return;
            }
            Flush();
            GUI.DrawTexture(r, t, mode);
            Direct++;
        }

        public static void DrawTexture(Rect r, Texture t, ScaleMode mode, bool alphaBlend, float imageAspect, Color color, float borderWidth, float borderRadius)
        {
            if (mode == ScaleMode.StretchToFill && alphaBlend && imageAspect == 0f && borderWidth == 0f && borderRadius == 0f)
            {
                var was = GUI.color;
                GUI.color = color;
                Add(r, t, Whole);
                GUI.color = was;
                return;
            }
            Flush();
            GUI.DrawTexture(r, t, mode, alphaBlend, imageAspect, color, borderWidth, borderRadius);
            Direct++;
        }

        public static void DrawTextureWithTexCoords(Rect r, Texture t, Rect uv) { Add(r, t, uv); }

        private static readonly Vector2[] corners = new Vector2[4];
        public static void DrawTextureRotated(Rect r, Texture t, float angle, Vector2 pivot)
        {
            if (t == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            Stale();
            var m = GUI.matrix;
            bool keep = Keeping && m.m01 == 0f && m.m10 == 0f && m.m00 > 0f && m.m11 > 0f && r.width >= 0f && r.height >= 0f && GUI.enabled && ClipDepth() == 0 && Material() != null
                && !NoCamera();
            float rad = angle * Mathf.Deg2Rad, cos = Mathf.Cos(rad), sin = Mathf.Sin(rad);
            var c = corners;
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                float lx = i == 0 || i == 3 ? r.xMin : r.xMax, ly = i < 2 ? r.yMin : r.yMax;
                float sx = m.m00 * lx + m.m03 - pivot.x, sy = m.m11 * ly + m.m13 - pivot.y;
                c[i] = new Vector2(pivot.x + sx * cos - sy * sin, pivot.y + sx * sin + sy * cos);
                xMin = Mathf.Min(xMin, c[i].x); yMin = Mathf.Min(yMin, c[i].y); xMax = Mathf.Max(xMax, c[i].x); yMax = Mathf.Max(yMax, c[i].y);
            }
            float sw = ScreenW, sh = ScreenH;
            if (keep && (xMax <= 0f || yMax <= 0f || xMin >= sw || yMin >= sh)) { Skipped++; return; }
            if (!keep || xMin < 0f || yMin < 0f || xMax > sw || yMax > sh)
            {
                Flush();
                GUIUtility.RotateAroundPivot(angle, pivot);
                GUI.DrawTexture(r, t);
                GUI.matrix = m;
                Direct++;
                return;
            }
            var q = new Quad { Turned = true, X0 = c[0].x, Y0 = c[0].y, X1 = c[1].x, Y1 = c[1].y, X2 = c[2].x, Y2 = c[2].y, X3 = c[3].x, Y3 = c[3].y,
                U0 = 0f, U1 = 1f, V0 = 0f, V1 = 1f, C = Bytes(GUI.color) };
            var array = GuiAtlas.Map(t, LastTexture(), out q.Z);
            if (array != null) t = array;
            refs.Add(quads.Count);
            quads.Add(q);
            if (Place(Rect.MinMaxRect(Mathf.Floor(xMin), Mathf.Floor(yMin), Mathf.Ceil(xMax), Mathf.Ceil(yMax)), false, t, 0, false)) Batched++;
        }

        private static void Add(Rect r, Texture t, Rect uv)
        {
            if (t == null || Event.current == null || Event.current.type != EventType.Repaint) return;
            Stale();
            var m = GUI.matrix;
            bool keep = Keeping && m.m01 == 0f && m.m10 == 0f && m.m00 > 0f && m.m11 > 0f && r.width >= 0f && r.height >= 0f && GUI.enabled && ClipDepth() == 0 && Material() != null
                && !NoCamera();
            if (!keep)
            {
                Flush();
                GUI.DrawTextureWithTexCoords(r, t, uv);
                Direct++;
                return;
            }
            float x = (float)((float)(m.m00 * r.x) + m.m03), y = (float)((float)(m.m11 * r.y) + m.m13), w = (float)(m.m00 * r.width), h = (float)(m.m11 * r.height);
            float x0 = Mathf.Floor((float)(x + SnapX)), y0 = Mathf.Floor((float)(y + SnapY)), x1 = x0 + Mathf.Floor((float)(w + SnapX)), y1 = y0 + Mathf.Floor((float)(h + SnapY));
            if (Tie(x, SnapX) || Tie(w, SnapX) || Tie(y, SnapY) || Tie(h, SnapY))
            {
                Flush();
                GUI.DrawTextureWithTexCoords(r, t, uv);
                Direct++;
                return;
            }
            if (x1 <= x0 || y1 <= y0) return;
            float sw = ScreenW, sh = ScreenH;
            if (x1 <= 0f || y1 <= 0f || x0 >= sw || y0 >= sh) { Skipped++; return; }
            if (x0 < 0f || y0 < 0f || x1 > sw || y1 > sh)
            {
                Flush();
                GUI.DrawTextureWithTexCoords(r, t, uv);
                Direct++;
                return;
            }
            var q = new Quad { X0 = x0, Y0 = y0, X1 = x1, Y1 = y1, U0 = uv.xMin, U1 = uv.xMax, V0 = uv.yMin, V1 = uv.yMax, C = Bytes(GUI.color) };
            var array = GuiAtlas.Map(t, LastTexture(), out q.Z);
            if (array != null) t = array;
            refs.Add(quads.Count);
            quads.Add(q);
            if (Place(Rect.MinMaxRect(x0, y0, x1, y1), false, t, 0, false)) Batched++;
        }

        private static Texture LastTexture()
        {
            for (int i = runs.Count - 1, seen = 0; i >= 0 && seen < Look; i--, seen++) if (!runs[i].Text) return runs[i].Tex;
            return null;
        }

        internal static void AddText(int handle, Rect box, int key, bool solo)
        {
            refs.Add(handle);
            Place(box, true, null, key, solo);
        }

        private static bool Place(Rect box, bool text, Texture t, int key, bool solo)
        {
            int item = boxes.Count;
            boxes.Add(box);
            frame = FrameNow;
            Run join = null;
            if (!solo)
                for (int i = runs.Count - 1, seen = 0; i >= 0 && seen < Look; i--, seen++)
                {
                    var run = runs[i];
                    if (run.Text == text && !run.Solo && run.Tex == t && run.Key == key) { join = run; break; }
                    if (Overlaps(run, box)) break;
                }
            if (join == null)
            {
                join = spare.Count > 0 ? spare[spare.Count - 1] : new Run();
                if (spare.Count > 0) spare.RemoveAt(spare.Count - 1);
                join.Text = text; join.Tex = t; join.Key = key; join.Solo = solo; join.Items.Clear(); join.Bounds = box;
                join.Items.Add(item);
                runs.Add(join);
                return false;
            }
            join.Bounds = Rect.MinMaxRect(Mathf.Min(join.Bounds.xMin, box.xMin), Mathf.Min(join.Bounds.yMin, box.yMin), Mathf.Max(join.Bounds.xMax, box.xMax), Mathf.Max(join.Bounds.yMax, box.yMax));
            join.Items.Add(item);
            return true;
        }

        private static Color Bytes(Color c)
        {
            return new Color(Byte(c.r), Byte(c.g), Byte(c.b), Byte(c.a));
        }

        private static float Byte(float v)
        {
            float p = (float)(Mathf.Clamp01(v) * 255f);
            return (int)(float)(p + 0.5f) / 255f;
        }

        private static bool Overlaps(Run run, Rect box)
        {
            if (!run.Bounds.Overlaps(box)) return false;
            for (int i = 0; i < run.Items.Count; i++) if (boxes[run.Items[i]].Overlaps(box)) return true;
            return false;
        }

        internal static void Stale()
        {
            if (boxes.Count == 0 || frame == FrameNow) return;
            Debug.LogWarning("GuiBatch: " + boxes.Count + " draws were kept and never drawn (an OnGUI without GuiBatch.Flush at its end)");
            Clear();
        }

        private static readonly int ClipTextureId = Shader.PropertyToID("_GUIClipTexture");

        public static void Flush()
        {
            if (boxes.Count == 0) return;
            Stale();
            if (boxes.Count == 0) return;
            GuiAtlas.Upload();
            Texture clipWas = null;
            bool unclip = ClipDepth() != 0;
            if (unclip) { clipWas = Shader.GetGlobalTexture(ClipTextureId); Shader.SetGlobalTexture(ClipTextureId, Texture2D.whiteTexture); }
            float H = ScreenH;
            for (int r = 0; r < runs.Count; r++)
            {
                var run = runs[r];
                if (run.Text)
                {
                    handles.Clear();
                    for (int i = 0; i < run.Items.Count; i++) handles.Add(refs[run.Items[i]]);
                    TmpGui.DrawRun(handles);
                    continue;
                }
                var mat = GuiAtlas.MaterialFor(run.Tex);
                bool slices = mat != null;
                if (!slices) mat = material;
                mat.mainTexture = run.Tex;
                mat.SetPass(0);
                GL.PushMatrix();
                GL.LoadPixelMatrix();
                GL.Begin(GL.QUADS);
                for (int i = 0; i < run.Items.Count; i++) Emit(quads[refs[run.Items[i]]], H, slices);
                GL.End();
                GL.PopMatrix();
                Draws++;
            }
            if (unclip) Shader.SetGlobalTexture(ClipTextureId, clipWas);
            Clear();
        }

        private static void Emit(Quad q, float H, bool slice)
        {
            GL.Color(q.C);
            if (q.Turned)
            {
                if (slice)
                {
                    GL.TexCoord3(q.U0, q.V1, q.Z); GL.Vertex3(q.X0, H - q.Y0, 0f);
                    GL.TexCoord3(q.U1, q.V1, q.Z); GL.Vertex3(q.X1, H - q.Y1, 0f);
                    GL.TexCoord3(q.U1, q.V0, q.Z); GL.Vertex3(q.X2, H - q.Y2, 0f);
                    GL.TexCoord3(q.U0, q.V0, q.Z); GL.Vertex3(q.X3, H - q.Y3, 0f);
                    return;
                }
                GL.TexCoord2(q.U0, q.V1); GL.Vertex3(q.X0, H - q.Y0, 0f);
                GL.TexCoord2(q.U1, q.V1); GL.Vertex3(q.X1, H - q.Y1, 0f);
                GL.TexCoord2(q.U1, q.V0); GL.Vertex3(q.X2, H - q.Y2, 0f);
                GL.TexCoord2(q.U0, q.V0); GL.Vertex3(q.X3, H - q.Y3, 0f);
                return;
            }
            if (slice)
            {
                GL.TexCoord3(q.U0, q.V1, q.Z); GL.Vertex3(q.X0, H - q.Y0, 0f);
                GL.TexCoord3(q.U1, q.V1, q.Z); GL.Vertex3(q.X1, H - q.Y0, 0f);
                GL.TexCoord3(q.U1, q.V0, q.Z); GL.Vertex3(q.X1, H - q.Y1, 0f);
                GL.TexCoord3(q.U0, q.V0, q.Z); GL.Vertex3(q.X0, H - q.Y1, 0f);
                return;
            }
            GL.TexCoord2(q.U0, q.V1); GL.Vertex3(q.X0, H - q.Y0, 0f);
            GL.TexCoord2(q.U1, q.V1); GL.Vertex3(q.X1, H - q.Y0, 0f);
            GL.TexCoord2(q.U1, q.V0); GL.Vertex3(q.X1, H - q.Y1, 0f);
            GL.TexCoord2(q.U0, q.V0); GL.Vertex3(q.X0, H - q.Y1, 0f);
        }

        private static void Clear()
        {
            for (int r = 0; r < runs.Count; r++) { runs[r].Tex = null; spare.Add(runs[r]); }
            runs.Clear();
            quads.Clear();
            boxes.Clear();
            refs.Clear();
            TmpGui.ClearKept();
        }

        internal static int ClipDepth()
        {
            if (!depthLooked)
            {
                depthLooked = true;
                try
                {
                    var t = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
                    var mi = t != null ? t.GetMethod("Internal_GetCount", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) : null;
                    if (mi != null && mi.ReturnType == typeof(int)) count = (System.Func<int>)System.Delegate.CreateDelegate(typeof(System.Func<int>), mi);
                }
                catch (System.Exception e) { Debug.LogWarning("GuiBatch: " + e.Message); }
                if (count == null) Debug.LogWarning("GuiBatch: no GUIClip.Internal_GetCount, every texture is drawn on its own");
            }
            return count != null ? count() : -1;
        }

        private static System.Func<int> count;
        private static bool depthLooked;

        private static int cameraFrame = -1;
        private static bool noCamera;

        private static bool NoCamera()
        {
            int now = FrameNow;
            if (cameraFrame != now) { cameraFrame = now; noCamera = Camera.allCamerasCount == 0; }
            return noCamera;
        }
    }

    internal static class GuiAtlas
    {
        private const int MaxSide = 256;

        private sealed class Spot { public Shelf Shelf; public int Slice; public uint Update; public bool Refused; }
        private sealed class Shelf
        {
            public Texture2DArray Tex; public int W, H, Count; public FilterMode Filter; public int Aniso; public bool Dirty;
            public readonly List<Color32[]> Slices = new List<Color32[]>();
        }

        private sealed class Same : IEqualityComparer<Texture>
        {
            public bool Equals(Texture a, Texture b) { return ReferenceEquals(a, b); }
            public int GetHashCode(Texture t) { return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(t); }
        }
        private static readonly Dictionary<Texture, Spot> spots = new Dictionary<Texture, Spot>(new Same());
        private static readonly List<Shelf> shelves = new List<Shelf>();
        private static readonly List<Texture2DArray> retired = new List<Texture2DArray>();
        private static int retiredFrame;
        private static bool dirty, looked;
        private static int copied;
        private static Texture white;
        private static Material material;

        public static void Allow(Texture2D t)
        {
            if (t == null) return;
            if (!spots.ContainsKey(t)) spots[t] = new Spot();
        }

        public static Texture Map(Texture t, Texture prefer, out float slice)
        {
            slice = 0f;
            if (white == null) white = Texture2D.whiteTexture;
            if (ReferenceEquals(t, white))
            {
                for (int i = 0; i < shelves.Count; i++) if (ReferenceEquals(shelves[i].Tex, prefer)) return prefer;
                return null;
            }
            Spot s;
            if (spots.Count == 0 || !spots.TryGetValue(t, out s) || s.Refused) return null;
            if (s.Shelf == null) { if (!Copy(t as Texture2D, s)) { s.Refused = true; return null; } }
            else if (t.updateCount != s.Update) { s.Refused = true; return null; }
            slice = s.Slice;
            return s.Shelf.Tex;
        }

        public static Material MaterialFor(Texture t)
        {
            return t != null && t.dimension == UnityEngine.Rendering.TextureDimension.Tex2DArray ? material : null;
        }

        private static bool Copy(Texture2D t, Spot s)
        {
            if (!looked)
            {
                looked = true;
                var shader = Shader.Find("Hidden/ExaltedSanctum/GUI Array");
                if (shader != null && shader.isSupported && SystemInfo.supports2DArrayTextures) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
                else Debug.LogWarning("GuiAtlas: no texture arrays here (shader " + (shader != null) + "), every picture is drawn from its own texture");
            }
            if (material == null || t == null || !t.isReadable || t.mipmapCount != 1 || t.wrapModeU != TextureWrapMode.Clamp || t.wrapModeV != TextureWrapMode.Clamp) return false;
            if (t.format != TextureFormat.RGBA32 && t.format != TextureFormat.ARGB32 && t.format != TextureFormat.RGB24) return false;
            if (t.filterMode != FilterMode.Point && t.filterMode != FilterMode.Bilinear) return false;
            int w = t.width, h = t.height;
            if (w > MaxSide || h > MaxSide || w < 1 || h < 1) return false;
            Shelf shelf = null;
            int most = MostSlices();
            for (int i = 0; i < shelves.Count; i++)
            {
                var c = shelves[i];
                if (c.W == w && c.H == h && c.Filter == t.filterMode && c.Aniso == t.anisoLevel && c.Slices.Count < most) { shelf = c; break; }
            }
            if (shelf == null)
            {
                shelf = new Shelf { W = w, H = h, Filter = t.filterMode, Aniso = t.anisoLevel };
                var fill = new Color32[w * h];
                for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(255, 255, 255, 255);
                shelf.Slices.Add(fill);
                shelves.Add(shelf);
            }
            shelf.Slices.Add(t.GetPixels32());
            int depth = shelf.Tex != null ? shelf.Tex.depth : 0;
            if (shelf.Slices.Count > depth)
            {
                if (shelf.Tex != null) { retired.Add(shelf.Tex); retiredFrame = Time.frameCount; }
                depth = Mathf.Min(Mathf.Max(depth * 2, w * h <= 1024 ? 64 : 8), most);
                shelf.Tex = new Texture2DArray(w, h, depth, TextureFormat.RGBA32, false)
                {
                    filterMode = t.filterMode, wrapMode = TextureWrapMode.Clamp, anisoLevel = t.anisoLevel, hideFlags = HideFlags.HideAndDontSave,
                    name = "GUI atlas " + w + "x" + h + (t.filterMode == FilterMode.Point ? " point" : " bilinear")
                };
                for (int i = 0; i < shelf.Slices.Count; i++) shelf.Tex.SetPixels32(shelf.Slices[i], i);
            }
            else shelf.Tex.SetPixels32(shelf.Slices[shelf.Slices.Count - 1], shelf.Slices.Count - 1);
            s.Shelf = shelf; s.Slice = shelf.Slices.Count - 1; s.Update = t.updateCount;
            shelf.Dirty = dirty = true;
            copied++;
            return true;
        }

        private static int MostSlices()
        {
            int device = SystemInfo.maxTextureArraySlices;
            return Mathf.Clamp(device > 0 ? device : 256, 8, 2048);
        }

        public static void Upload()
        {
            if (retired.Count > 0 && Time.frameCount > retiredFrame)
            {
                foreach (var r in retired) UnityEngine.Object.Destroy(r);
                retired.Clear();
            }
            if (!dirty) return;
            dirty = false;
            for (int i = 0; i < shelves.Count; i++)
                if (shelves[i].Dirty) { shelves[i].Dirty = false; shelves[i].Tex.Apply(false, false); }
        }

        public static string Report()
        {
            return copied + " pictures on " + shelves.Count + " arrays";
        }

        public static int DeepestForCheck(out int most, int w, int h, out int ofSize)
        {
            most = MostSlices();
            int deepest = 0; ofSize = 0;
            foreach (var c in shelves)
            {
                if (c.Tex != null) deepest = Mathf.Max(deepest, c.Tex.depth);
                if (c.W == w && c.H == h) ofSize++;
            }
            return deepest;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
