using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace ExaltedSanctum.Game
{
    public static class TmpGui
    {
        public static bool Enabled = Array.IndexOf(Environment.GetCommandLineArgs(), "-legacytext") < 0;
        private static UnityEngine.Rendering.CommandBuffer cb;

        private static TMP_FontAsset chrono, liberation;
        private static readonly Dictionary<Font, TMP_FontAsset> fontAssets = new Dictionary<Font, TMP_FontAsset>();
        private static Shader sdf;
        private static readonly Dictionary<Material, Material> drawMaterials = new Dictionary<Material, Material>();

        private static TMP_FontAsset FontFor(Font f)
        {
            if (chrono == null) chrono = Resources.Load<TMP_FontAsset>("Fonts & Materials/ChronoType SDF");
            if (f == null) return Liberation();
            TMP_FontAsset a;
            if (fontAssets.TryGetValue(f, out a) && (a != null || !wasMade.Contains(f))) return a;
            string name = f.name;
            if (name.StartsWith("LegacyRuntime", StringComparison.Ordinal) || name == "Arial") a = Liberation();
            else if (name == "ChronoType") a = chrono;
            else
            {
                try { a = TMP_FontAsset.CreateFontAsset(f, 97, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic); }
                catch (Exception e) { Debug.LogWarning("TmpGui: no SDF for " + name + ": " + e.Message); a = null; }
                if (a != null && chrono != null) a.fallbackFontAssetTable = new List<TMP_FontAsset> { chrono };
                wasMade.Add(f);
            }
            fontAssets[f] = a;
            return a;
        }

        private static readonly HashSet<Font> wasMade = new HashSet<Font>();

        private static TMP_FontAsset Liberation()
        {
            if (liberation == null) liberation = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            return liberation;
        }

        private static Material DrawMaterial(Material source)
        {
            Material m;
            if (source == null) return null;
            if (drawMaterials.TryGetValue(source, out m) && m != null) return m;
            if (sdf == null)
            {
                var plain = Resources.Load<Material>("TmpGuiSdf");
                Resources.Load<Material>("TmpGuiSdfUnderlay");
                sdf = plain != null ? plain.shader : Shader.Find("TextMeshPro/Distance Field");
            }
            m = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            bool sprite = source.shader != null && source.shader.name.IndexOf("Sprite", StringComparison.Ordinal) >= 0;
            if (!sprite && sdf != null) m.shader = sdf;
            m.EnableKeyword("UNITY_UI_CLIP_RECT");
            m.SetFloat("unity_GUIZTestMode", (float)UnityEngine.Rendering.CompareFunction.Always);
            m.SetFloat("_CullMode", 0f);
            drawMaterials[source] = m;
            return m;
        }

        private static TextMeshPro gen;
        private static int genChildren;

        private static TextMeshPro Gen()
        {
            if (gen != null) return gen;
            var go = new GameObject("TmpGui text") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.position = new Vector3(0f, -100000f, 0f);
            gen = go.AddComponent<TextMeshPro>();
            go.GetComponent<MeshRenderer>().enabled = false;
            gen.isOrthographic = true;
            gen.parseCtrlCharacters = false;
            gen.extraPadding = false;
            gen.overflowMode = TextOverflowModes.Overflow;
            gen.margin = Vector4.zero;
            gen.rectTransform.pivot = new Vector2(0f, 1f);
            return gen;
        }

        private struct Key : IEquatable<Key>
        {
            public string Text; public int Font, Px, W, H, Flags, Fx; public Color32 Color;
            public bool Equals(Key o)
            {
                return Font == o.Font && Px == o.Px && W == o.W && H == o.H && Flags == o.Flags && Fx == o.Fx && Color.r == o.Color.r && Color.g == o.Color.g
                    && Color.b == o.Color.b && Color.a == o.Color.a && string.Equals(Text, o.Text, StringComparison.Ordinal);
            }
            public override bool Equals(object o) { return o is Key && Equals((Key)o); }
            public override int GetHashCode()
            {
                unchecked
                {
                    int h = Text.GetHashCode();
                    h = h * 31 + Font; h = h * 31 + Px; h = h * 31 + W; h = h * 31 + H; h = h * 31 + Flags; h = h * 31 + Fx;
                    return h * 31 + (Color.r | Color.g << 8 | Color.b << 16 | Color.a << 24);
                }
            }
        }

        private sealed class Built
        {
            public Mesh[] Meshes; public Material[] Materials; public int Used; public float Dx;
            public int Version;
            public Vector3[][] Verts; public Vector4[][] Uv0; public Vector2[][] Uv1; public Color32[][] Colors; public int[][] Tris;
        }

        private static readonly Dictionary<TMP_FontAsset, Dictionary<UiText.Material, Material>> padByFont = new Dictionary<TMP_FontAsset, Dictionary<UiText.Material, Material>>();

        private static Material PadMaterial(TMP_FontAsset font, UiText.Material fx)
        {
            if (fx == null || font.material == null) return font.material;
            Dictionary<UiText.Material, Material> mats;
            if (!padByFont.TryGetValue(font, out mats)) padByFont[font] = mats = new Dictionary<UiText.Material, Material>();
            Material m;
            if (!mats.TryGetValue(fx, out m) || m == null)
            {
                m = new Material(font.material) { hideFlags = HideFlags.HideAndDontSave };
                Effect(m, fx, 1f);
                mats[fx] = m;
            }
            return m;
        }
        private static readonly Dictionary<Key, Built> built = new Dictionary<Key, Built>();
        private static readonly Dictionary<Key, Vector2> measured = new Dictionary<Key, Vector2>();
        private static int purgedAt;

        private static TextAlignmentOptions Align(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAlignmentOptions.TopLeft;
                case TextAnchor.UpperCenter: return TextAlignmentOptions.Top;
                case TextAnchor.UpperRight: return TextAlignmentOptions.TopRight;
                case TextAnchor.MiddleLeft: return TextAlignmentOptions.Left;
                case TextAnchor.MiddleCenter: return TextAlignmentOptions.Center;
                case TextAnchor.MiddleRight: return TextAlignmentOptions.Right;
                case TextAnchor.LowerLeft: return TextAlignmentOptions.BottomLeft;
                case TextAnchor.LowerCenter: return TextAlignmentOptions.Bottom;
                default: return TextAlignmentOptions.BottomRight;
            }
        }

        private static float FontPx(GUIStyle s)
        {
            if (s.fontSize > 0) return s.fontSize;
            var f = s.font != null ? s.font : GUI.skin.font;
            return f != null && f.fontSize > 0 ? f.fontSize : 13f;
        }

        private static int Flags(GUIStyle s, bool wrap, float spacing)
        {
            return (int)s.alignment | (wrap ? 16 : 0) | (s.richText ? 32 : 0) | ((s.fontStyle == FontStyle.Bold || s.fontStyle == FontStyle.BoldAndItalic) ? 64 : 0)
                | ((s.fontStyle == FontStyle.Italic || s.fontStyle == FontStyle.BoldAndItalic) ? 128 : 0) | (Mathf.RoundToInt(spacing * 4f) << 8);
        }

        private static void Setup(TMP_FontAsset font, float px, int flags, Color32 color, float w, float h, UiText.Material fx = null)
        {
            var g = Gen();
            g.font = font;
            var pad = PadMaterial(font, fx);
            if (g.fontSharedMaterial != pad) g.fontSharedMaterial = pad;
            g.fontSize = px;
            g.alignment = Align((TextAnchor)(flags & 15));
            g.textWrappingMode = (flags & 16) != 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            g.richText = (flags & 32) != 0;
            g.fontStyle = ((flags & 64) != 0 ? FontStyles.Bold : FontStyles.Normal) | ((flags & 128) != 0 ? FontStyles.Italic : FontStyles.Normal);
            g.characterSpacing = (flags >> 8) / 4f;
            g.color = color;
            g.rectTransform.sizeDelta = new Vector2(Mathf.Max(0f, w), Mathf.Max(0f, h));
        }

        private static Built Build(Key k, TMP_FontAsset font, UiText.Material fx)
        {
            Setup(font, k.Px / 100f, k.Flags, k.Color, k.W / 10f, k.H / 10f, fx);
            var g = gen;
            g.text = k.Text;
            g.ForceMeshUpdate(true, true);
            if (g.transform.childCount != genChildren)
            {
                genChildren = g.transform.childCount;
                foreach (var r in g.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            }
            var info = g.textInfo;
            int n = Mathf.Min(info.materialCount, info.meshInfo.Length);
            Built b = null;
            Stack<Built> spares;
            if (n == 1 && info.meshInfo[0].vertexCount > 0 && spare.TryGetValue(info.meshInfo[0].vertexCount, out spares) && spares.Count > 0) { b = spares.Pop(); spareCount--; }
            if (b != null)
            {
                var mi = info.meshInfo[0];
                int verts = mi.vertexCount;
                var mesh = b.Meshes[0];
                b.Version++;
                mesh.Clear();
                mesh.SetVertices(mi.vertices, 0, verts);
                mesh.SetUVs(0, mi.uvs0, 0, verts);
                mesh.SetUVs(1, mi.uvs2, 0, verts);
                mesh.SetColors(mi.colors32, 0, verts);
                mesh.SetTriangles(mi.triangles, 0, verts / 4 * 6, 0, false);
                Array.Copy(mi.vertices, b.Verts[0], verts); Array.Copy(mi.uvs0, b.Uv0[0], verts); Array.Copy(mi.uvs2, b.Uv1[0], verts);
                Array.Copy(mi.colors32, b.Colors[0], verts); Array.Copy(mi.triangles, b.Tris[0], verts / 4 * 6);
                b.Materials[0] = font.material;
                b.Dx = 0f;
                if (info.characterCount > 0) { float ox0 = info.characterInfo[0].origin; b.Dx = Mathf.Round(ox0) - ox0; }
                return b;
            }
            b = new Built { Meshes = new Mesh[n], Materials = new Material[n], Verts = new Vector3[n][], Uv0 = new Vector4[n][], Uv1 = new Vector2[n][], Colors = new Color32[n][], Tris = new int[n][] };
            if (info.characterCount > 0)
            {
                float ox = info.characterInfo[0].origin;
                b.Dx = Mathf.Round(ox) - ox;
            }
            for (int i = 0; i < n; i++)
            {
                var mi = info.meshInfo[i];
                int verts = mi.vertexCount;
                if (verts <= 0) continue;
                var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(mi.vertices, 0, verts);
                mesh.SetUVs(0, mi.uvs0, 0, verts);
                mesh.SetUVs(1, mi.uvs2, 0, verts);
                mesh.SetColors(mi.colors32, 0, verts);
                mesh.SetTriangles(mi.triangles, 0, verts / 4 * 6, 0, false);
                b.Meshes[i] = mesh;
                b.Verts[i] = Copy(mi.vertices, verts); b.Uv0[i] = Copy(mi.uvs0, verts); b.Uv1[i] = Copy(mi.uvs2, verts);
                b.Colors[i] = Copy(mi.colors32, verts); b.Tris[i] = Copy(mi.triangles, verts / 4 * 6);
                b.Materials[i] = i == 0 ? font.material : mi.material;
            }
            return b;
        }

        private static T[] Copy<T>(T[] from, int n) { var a = new T[n]; Array.Copy(from, a, n); return a; }

        private const int MaxSpares = 512;
        private static readonly Dictionary<int, Stack<Built>> spare = new Dictionary<int, Stack<Built>>();
        private static int spareCount;
        private static readonly List<Key> purged = new List<Key>();

        private static void Purge()
        {
            int now = Time.frameCount;
            if (now - purgedAt < 300 && built.Count < 4000) return;
            purgedAt = now;
            var old = purged;
            old.Clear();
            foreach (var kv in built) if (now - kv.Value.Used > 120) old.Add(kv.Key);
            foreach (var k in old)
            {
                var b = built[k];
                built.Remove(k);
                if (b.Meshes.Length == 1 && b.Meshes[0] != null && spareCount < MaxSpares)
                {
                    Stack<Built> spares;
                    int verts = b.Verts[0].Length;
                    if (!spare.TryGetValue(verts, out spares)) spare[verts] = spares = new Stack<Built>();
                    spares.Push(b); spareCount++;
                    continue;
                }
                foreach (var m in b.Meshes) if (m != null) UnityEngine.Object.Destroy(m);
            }
            old.Clear();
            if (measured.Count > 8000) measured.Clear();
        }

        private static Func<Rect> visibleRect;
        private static Func<Vector2, Vector2> unclip;
        private static Func<Rect> topRect;
        private static bool clipLooked;

        private static Vector2 ToScreen(Vector2 p)
        {
            if (!clipLooked) VisibleRect(out _);
            if (unclip == null) return GUIUtility.GUIToScreenPoint(p);
            var q = unclip(p);
            if (topRect != null)
            {
                var t = topRect();
                if (t.width < 30000f)
                {
                    var m = GUI.matrix;
                    q += new Vector2((m.m00 - 1f) * t.x + m.m01 * t.y, m.m10 * t.x + (m.m11 - 1f) * t.y);
                }
            }
            return q;
        }

        private static bool VisibleRect(out Rect r)
        {
            if (!clipLooked)
            {
                clipLooked = true;
                try
                {
                    var t = typeof(GUI).Assembly.GetType("UnityEngine.GUIClip");
                    var p = t != null ? t.GetProperty("visibleRect", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic) : null;
                    if (p != null) visibleRect = (Func<Rect>)Delegate.CreateDelegate(typeof(Func<Rect>), p.GetGetMethod(true));
                    var u = t != null ? t.GetMethod("Unclip", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, new[] { typeof(Vector2) }, null) : null;
                    if (u != null && u.ReturnType == typeof(Vector2)) unclip = (Func<Vector2, Vector2>)Delegate.CreateDelegate(typeof(Func<Vector2, Vector2>), u);
                    var g = t != null ? t.GetMethod("GetTopRect", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic, null, Type.EmptyTypes, null) : null;
                    if (g != null && g.ReturnType == typeof(Rect)) topRect = (Func<Rect>)Delegate.CreateDelegate(typeof(Func<Rect>), g);
                    if (visibleRect == null || unclip == null || topRect == null)
                        Debug.LogWarning("TmpGui: GUIClip members missing (visibleRect " + (visibleRect != null) + ", Unclip " + (unclip != null) + ", GetTopRect " + (topRect != null)
                            + "): text inside groups and scroll views is misplaced and unclipped");
                }
                catch (Exception e) { Debug.LogWarning("TmpGui: no GUIClip.visibleRect, text is not clipped to groups: " + e.Message); }
            }
            if (visibleRect == null) { r = default(Rect); return false; }
            r = visibleRect();
            return true;
        }

        private static float popScale = 1f;
        private static Vector2 popPivot;

        public static void Pop(float s, Vector2 pivot) { popScale = s; popPivot = pivot; }
        public static void EndPop() { popScale = 1f; }

        public static void Label(Rect r, string text, GUIStyle style, UiText.Material fx = null, float spacing = 0f)
        {
            DrawLabel(r, text, style, fx, spacing);
        }

        private static void DrawLabel(Rect r, string text, GUIStyle style, UiText.Material fx, float spacing)
        {
            if (string.IsNullOrEmpty(text) || Event.current == null || Event.current.type != EventType.Repaint) return;
            var font = Enabled ? FontFor(style.font) : null;
            if (font == null)
            {
                GuiBatch.Flush();
                GUI.Label(r, text, style); return;
            }

            var c = style.padding.Remove(r);
            Vector2 p0 = ToScreen(new Vector2(c.x, c.y));
            float k = Mathf.Max(0.01f, (ToScreen(new Vector2(c.x, c.y + 100f)) - p0).y / 100f);
            float px = FontPx(style) * k;
            var key = new Key
            {
                Text = text, Font = font.GetHashCode(), Px = Mathf.RoundToInt(px * 100f), W = Mathf.RoundToInt(c.width * k * 10f),
                H = Mathf.RoundToInt(c.height * k * 10f), Flags = Flags(style, style.wordWrap, spacing), Color = style.normal.textColor,
                Fx = fx != null ? fx.GetHashCode() : 0,
            };
            Built b;
            if (!built.TryGetValue(key, out b)) { Purge(); built[key] = b = Build(key, font, fx); }
            b.Used = Time.frameCount;

            float x = Mathf.Round(p0.x), y = Mathf.Round(p0.y), H = UnityEngine.Screen.height, oy = H - y;
            var clip = new Vector4(-1e6f, -1e6f, 1e6f, 1e6f);
            Rect vis;
            if (VisibleRect(out vis))
            {
                Vector2 a = ToScreen(vis.min), z = ToScreen(vis.max);
                clip = new Vector4(a.x, H - z.y, z.x, H - a.y);
            }
            float s = popScale, pvx = 0f, pvy = 0f;
            if (s.CompareTo(1f) != 0) { var pv = ToScreen(popPivot); pvx = pv.x; pvy = H - pv.y; }
            if (style.clipping == TextClipping.Clip)
            {
                var box = new Vector4(x, oy - c.height * k, x + c.width * k, oy);
                if (s.CompareTo(1f) != 0) box = new Vector4(pvx + (box.x - pvx) * s, pvy + (box.y - pvy) * s, pvx + (box.z - pvx) * s, pvy + (box.w - pvy) * s);
                clip = new Vector4(Mathf.Max(clip.x, box.x), Mathf.Max(clip.y, box.y), Mathf.Min(clip.z, box.z), Mathf.Min(clip.w, box.w));
            }
            if (clip.z <= clip.x || clip.w <= clip.y) return;

            Color tint = GUI.color * GUI.contentColor;
            if (!GUI.enabled) tint.a *= 0.5f;
            float mx = x + b.Dx, my = oy;
            if (s.CompareTo(1f) != 0) { mx = pvx + (mx - pvx) * s; my = pvy + (my - pvy) * s; }
            bool keep = GuiBatch.Keeping;
            if (keep) GuiBatch.Stale();
            for (int i = 0; i < b.Meshes.Length; i++)
            {
                if (b.Meshes[i] == null) continue;
                var m = DrawMaterial(b.Materials[i]);
                if (m == null) continue;
                var kk = new Kept { B = b, Mesh = i, Mat = m, X = mx, Y = my, S = s, Clip = clip, Tint = tint, Fx = i == 0 ? fx : null };
                if (!keep) { handles1[0] = kept.Count; kept.Add(kk); DrawRun(handles1); kept.RemoveAt(kept.Count - 1); continue; }
                var bo = b.Meshes[i].bounds;
                float gx0 = mx + bo.min.x * s, gx1 = mx + bo.max.x * s, gy0 = my + bo.min.y * s, gy1 = my + bo.max.y * s;
                var box = Rect.MinMaxRect(Mathf.Floor(gx0) - 1f, Mathf.Floor(H - gy1) - 1f, Mathf.Ceil(gx1) + 1f, Mathf.Ceil(H - gy0) + 1f);
                bool free = gx0 - 4f >= clip.x && gy0 - 4f >= clip.y && gx1 + 4f <= clip.z && gy1 + 4f <= clip.w;
                kept.Add(kk);
                GuiBatch.AddText(kept.Count - 1, box, KeyOf(m, kk.Fx, tint), !free);
            }
        }

        private struct Kept { public Built B; public int Mesh; public Material Mat; public float X, Y, S; public Vector4 Clip; public Color Tint; public UiText.Material Fx; }
        private static readonly List<Kept> kept = new List<Kept>();
        private static readonly List<int> handles1 = new List<int> { 0 };
        private static readonly Dictionary<KeptKey, int> keys = new Dictionary<KeptKey, int>();
        private struct KeptKey : IEquatable<KeptKey>
        {
            public Material Mat; public UiText.Material Fx; public Color Tint;
            public bool Equals(KeptKey o) { return ReferenceEquals(Mat, o.Mat) && ReferenceEquals(Fx, o.Fx) && Tint.Equals(o.Tint); }
            public override bool Equals(object o) { return o is KeptKey && Equals((KeptKey)o); }
            public override int GetHashCode() { unchecked { return ((Mat != null ? Mat.GetHashCode() : 0) * 31 + (Fx != null ? Fx.GetHashCode() : 0)) * 31 + Tint.GetHashCode(); } }
        }

        private static int KeyOf(Material m, UiText.Material fx, Color tint)
        {
            var k = new KeptKey { Mat = m, Fx = fx, Tint = tint };
            int id;
            if (!keys.TryGetValue(k, out id)) keys[k] = id = keys.Count + 1;
            return id;
        }

        internal static void ClearKept() { kept.Clear(); keys.Clear(); }

        private static readonly List<Mesh> mergedMeshes = new List<Mesh>();
        private static int mergedUsed, mergedFrame;
        private static readonly List<Vector3> mv = new List<Vector3>();
        private static readonly List<Vector4> mu0 = new List<Vector4>();
        private static readonly List<Vector2> mu1 = new List<Vector2>();
        private static readonly List<Color32> mc = new List<Color32>();
        private static readonly List<int> mt = new List<int>();

        internal static void DrawRun(List<int> run)
        {
            if (cb == null) cb = new UnityEngine.Rendering.CommandBuffer { name = "TmpGui" };
            cb.Clear();
            cb.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(0f, UnityEngine.Screen.width, 0f, UnityEngine.Screen.height, -1f, 1f));
            var first = kept[run[0]];
            var m = first.Mat;
            m.SetColor(FaceColorId, first.Tint);
            Effect(m, first.Fx, first.Tint.a);
            bool scaled = false;
            for (int r = 0; r < run.Count; r++) if (kept[run[r]].S.CompareTo(1f) != 0) scaled = true;
            if (run.Count == 1 && !scaled)
            {
                m.SetVector(ClipRectId, new Vector4(first.Clip.x - first.X, first.Clip.y - first.Y, first.Clip.z - first.X, first.Clip.w - first.Y));
                cb.DrawMesh(first.B.Meshes[first.Mesh], Matrix4x4.Translate(new Vector3(first.X, first.Y, 0f)), m, 0, 0);
            }
            else
            {
                if (mergedFrame != Time.frameCount) { mergedFrame = Time.frameCount; mergedUsed = 0; }
                if (mergedUsed == mergedMeshes.Count) { var nm = new Mesh { hideFlags = HideFlags.HideAndDontSave }; nm.MarkDynamic(); mergedMeshes.Add(nm); mergedOf.Add(new List<Merged>()); }
                int slot = mergedUsed++;
                var mesh = mergedMeshes[slot];
                if (!SameMerged(mergedOf[slot], run) || NoMergedReuse)
                {
                    BuildMerged(run, mesh);
                    var of = mergedOf[slot];
                    of.Clear();
                    for (int r = 0; r < run.Count; r++) { var k = kept[run[r]]; of.Add(new Merged { B = k.B, V = k.B.Version, Mesh = k.Mesh, X = k.X, Y = k.Y, S = k.S }); }
                }
                m.SetVector(ClipRectId, run.Count == 1 ? first.Clip : new Vector4(-1e6f, -1e6f, 1e6f, 1e6f));
                cb.DrawMesh(mesh, Matrix4x4.identity, m, 0, 0);
            }
            GL.PushMatrix();
            Graphics.ExecuteCommandBuffer(cb);
            GL.PopMatrix();
        }

        private struct Merged { public Built B; public int V, Mesh; public float X, Y, S; }
        private static readonly List<List<Merged>> mergedOf = new List<List<Merged>>();
        private const bool NoMergedReuse = false;

        private static bool SameMerged(List<Merged> was, List<int> run)
        {
            if (was.Count != run.Count) return false;
            for (int r = 0; r < run.Count; r++)
            {
                var k = kept[run[r]]; var w = was[r];
                if (!ReferenceEquals(w.B, k.B) || w.V != k.B.Version || w.Mesh != k.Mesh || !Mathf.Approximately(w.X, k.X) || !Mathf.Approximately(w.Y, k.Y) || !Mathf.Approximately(w.S, k.S)) return false;
            }
            return true;
        }

        private static void BuildMerged(List<int> run, Mesh mesh)
        {
            mv.Clear(); mu0.Clear(); mu1.Clear(); mc.Clear(); mt.Clear();
            for (int r = 0; r < run.Count; r++)
            {
                var k = kept[run[r]];
                int bas = mv.Count;
                var v = k.B.Verts[k.Mesh];
                if (k.S.CompareTo(1f) == 0)
                {
                    for (int i = 0; i < v.Length; i++) mv.Add(new Vector3((float)(v[i].x + k.X), (float)(v[i].y + k.Y), v[i].z));
                    mu0.AddRange(k.B.Uv0[k.Mesh]);
                }
                else
                {
                    var u = k.B.Uv0[k.Mesh];
                    for (int i = 0; i < v.Length; i++) mv.Add(new Vector3(v[i].x * k.S + k.X, v[i].y * k.S + k.Y, v[i].z));
                    for (int i = 0; i < u.Length; i++) mu0.Add(new Vector4(u[i].x, u[i].y, u[i].z, u[i].w * k.S));
                }
                mu1.AddRange(k.B.Uv1[k.Mesh]); mc.AddRange(k.B.Colors[k.Mesh]);
                var t = k.B.Tris[k.Mesh];
                for (int i = 0; i < t.Length; i++) mt.Add(bas + t[i]);
            }
            mesh.Clear();
            mesh.indexFormat = mv.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(mv); mesh.SetUVs(0, mu0); mesh.SetUVs(1, mu1); mesh.SetColors(mc);
            mesh.SetTriangles(mt, 0, false);
        }

        public static void Label(Rect r, string text) { Label(r, text, GUI.skin.label); }

        private static void Effect(Material m, UiText.Material fx, float alpha)
        {
            if (fx == null)
            {
                m.SetFloat(FaceDilateId, 0f); m.SetFloat(OutlineWidthId, 0f); m.SetFloat(OutlineSoftnessId, 0f);
                m.DisableKeyword("UNDERLAY_ON");
                return;
            }
            m.SetFloat(ScaleRatioAId, fx.RatioA); m.SetFloat(ScaleRatioBId, fx.RatioB); m.SetFloat(ScaleRatioCId, fx.RatioC);
            m.SetFloat(FaceDilateId, fx.FaceDilate);
            m.SetFloat(OutlineWidthId, fx.OutlineWidth);
            m.SetFloat(OutlineSoftnessId, 0f);
            var oc = fx.OutlineColor; oc.a *= alpha; m.SetColor(OutlineColorId, oc);
            if (fx.UnderlayOn)
            {
                m.EnableKeyword("UNDERLAY_ON");
                var uc = fx.UnderlayColor; uc.a *= alpha; m.SetColor(UnderlayColorId, uc);
                m.SetFloat(UnderlayDilateId, fx.UnderlayDilate);
                m.SetFloat(UnderlaySoftnessId, fx.UnderlaySoftness);
                m.SetFloat(UnderlayOffsetXId, fx.UnderlayOffset.x);
                m.SetFloat(UnderlayOffsetYId, fx.UnderlayOffset.y);
            }
            else m.DisableKeyword("UNDERLAY_ON");
        }

        private static readonly int FaceColorId = Shader.PropertyToID("_FaceColor"), ClipRectId = Shader.PropertyToID("_ClipRect"),
            FaceDilateId = Shader.PropertyToID("_FaceDilate"), OutlineWidthId = Shader.PropertyToID("_OutlineWidth"), OutlineSoftnessId = Shader.PropertyToID("_OutlineSoftness"),
            ScaleRatioAId = Shader.PropertyToID("_ScaleRatioA"), ScaleRatioBId = Shader.PropertyToID("_ScaleRatioB"), ScaleRatioCId = Shader.PropertyToID("_ScaleRatioC"),
            OutlineColorId = Shader.PropertyToID("_OutlineColor"), UnderlayColorId = Shader.PropertyToID("_UnderlayColor"),
            UnderlayDilateId = Shader.PropertyToID("_UnderlayDilate"), UnderlaySoftnessId = Shader.PropertyToID("_UnderlaySoftness"),
            UnderlayOffsetXId = Shader.PropertyToID("_UnderlayOffsetX"), UnderlayOffsetYId = Shader.PropertyToID("_UnderlayOffsetY");

        private static Vector2 Preferred(GUIStyle style, string text, bool wrap, float width, float spacing)
        {
            var font = FontFor(style.font);
            float px = FontPx(style);
            var key = new Key { Text = text, Font = font.GetHashCode(), Px = Mathf.RoundToInt(px * 100f), W = wrap ? Mathf.RoundToInt(width * 10f) : -1, Flags = Flags(style, wrap, spacing) };
            Vector2 v;
            if (measured.TryGetValue(key, out v)) return v;
            Setup(font, px, key.Flags, Color.white, wrap ? width : 0f, 0f);
            v = wrap ? gen.GetPreferredValues(text, Mathf.Max(1f, width), 0f) : gen.GetPreferredValues(text);
            measured[key] = v;
            return v;
        }

        public static Vector2 CalcSize(GUIStyle style, string text, float spacing = 0f)
        {
            if (!Enabled || FontFor(style.font) == null) return style.CalcSize(new GUIContent(text));
            if (string.IsNullOrEmpty(text)) return new Vector2(style.padding.horizontal, LineHeight(style) + style.padding.vertical);
            var v = Preferred(style, text, false, 0f, spacing);
            if (char.IsWhiteSpace(text[text.Length - 1])) v.x = Preferred(style, text + ".", false, 0f, spacing).x - Preferred(style, ".", false, 0f, spacing).x;
            return new Vector2(v.x + style.padding.horizontal, Mathf.Max(v.y, LineHeight(style)) + style.padding.vertical);
        }

        public static float CalcHeight(GUIStyle style, string text, float width)
        {
            if (!Enabled || FontFor(style.font) == null) return style.CalcHeight(new GUIContent(text), width);
            if (string.IsNullOrEmpty(text)) return LineHeight(style) + style.padding.vertical;
            var v = Preferred(style, text, style.wordWrap, width - style.padding.horizontal, 0f);
            return Mathf.Max(v.y, LineHeight(style)) + style.padding.vertical;
        }

        public static float LineHeight(GUIStyle style)
        {
            var font = Enabled ? FontFor(style.font) : null;
            if (font == null) return style.lineHeight;
            var f = font.faceInfo;
            return f.lineHeight / f.pointSize * f.scale * FontPx(style);
        }

        private static readonly Dictionary<GUIStyle, GUIStyle> hiddenText = new Dictionary<GUIStyle, GUIStyle>();

        public static string TextField(Rect r, string value, int maxLength, GUIStyle style, char mask = '\0')
        {
            value = value ?? "";
            string shown = mask != '\0' ? new string(mask, value.Length) : value;
            bool over = Enabled && FontFor(style.font) != null && CalcSize(style, shown).x <= r.width - 2f;
            GUIStyle use = style;
            if (over)
            {
                if (!hiddenText.TryGetValue(style, out use)) hiddenText[style] = use = new GUIStyle(style);
                use.font = style.font; use.fontSize = style.fontSize; use.alignment = style.alignment; use.padding = style.padding;
                var clear = new Color(0f, 0f, 0f, 0f);
                use.normal.textColor = use.focused.textColor = use.hover.textColor = use.active.textColor = clear;
                use.normal.background = style.normal.background; use.focused.background = style.focused.background;
                use.hover.background = style.hover.background; use.active.background = style.active.background;
            }
            GuiBatch.Flush();
            string result = mask != '\0' ? GUI.PasswordField(r, value, mask, maxLength, use) : GUI.TextField(r, value, maxLength, use);
            if (over)
            {
                var label = LabelStyle(style);
                Label(r, mask != '\0' ? new string(mask, result.Length) : result, label);
            }
            return result;
        }

        private static readonly Dictionary<GUIStyle, GUIStyle> fieldLabels = new Dictionary<GUIStyle, GUIStyle>();

        private static GUIStyle LabelStyle(GUIStyle field)
        {
            GUIStyle l;
            if (!fieldLabels.TryGetValue(field, out l)) fieldLabels[field] = l = new GUIStyle(GUI.skin.label);
            l.font = field.font; l.fontSize = field.fontSize; l.fontStyle = field.fontStyle; l.alignment = field.alignment;
            l.padding = field.padding; l.wordWrap = false; l.richText = false; l.clipping = TextClipping.Clip;
            l.normal.textColor = GUI.GetNameOfFocusedControl() != "" ? field.focused.textColor : field.normal.textColor;
            return l;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
