using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    internal static class PluginBeneathView
    {
        private const int FirstOrder = -31900;
        private const float TurnSpeed = 180f;

        private sealed class Shown
        {
            public PluginBeneathLayer Layer;
            public double Since, Born;
            public float Part, Heading;
            public Texture2D Lines;
            public bool Headed;
            public int[] Order;
            public readonly List<PluginLookMesh> Meshes = new List<PluginLookMesh>();
            public readonly List<PluginStray[]> Strays = new List<PluginStray[]>();
        }

        private static readonly List<Shown> layers = new List<Shown>();
        private static readonly List<float> corners = new List<float>();
        private static SheetLibrary sheets;
        private static Shader shader;
        private static readonly int TintId = Shader.PropertyToID("_Tint"), DepthId = Shader.PropertyToID("_Depth"), SurfaceId = Shader.PropertyToID("_Surface"), RefractId = Shader.PropertyToID("_Refract"),
            TurnId = Shader.PropertyToID("_Turn"), PhaseId = Shader.PropertyToID("_Phase"), BlurId = Shader.PropertyToID("_Blur"), SizeId = Shader.PropertyToID("_Size"), LinesId = Shader.PropertyToID("_Lines");
        private static int world;

        internal static void On(PluginBeneathPacket p, SheetLibrary library)
        {
            var m = p.Message;
            if (m == null) { Debug.LogWarning("[beneath] dropped: " + p.Wrong); return; }
            if (m.All) Set(m, library);
            else if (m.World == world) Change(m.Layers[0]);
        }

        private static double Now { get { return Time.timeAsDouble * 1000.0; } }

        internal static void Set(PluginBeneathMessage m, SheetLibrary library)
        {
            Clear();
            sheets = library;
            world = m.World;
            foreach (var k in m.Layers) layers.Add(Make(k, k.Shown ? 1f : 0f));
        }

        private static Shown Make(PluginBeneathLayer k, float part)
        {
            var s = new Shown { Layer = k, Order = k.Order(), Part = part, Since = Now - k.AgeMs, Born = Now - k.ShownMs };
            foreach (var c in k.Children)
            {
                var all = new PluginStray[c.Count];
                for (int i = 0; i < all.Length; i++) all[i] = new PluginStray(i, all.Length, c.Wander);
                s.Strays.Add(all);
            }
            return s;
        }

        internal static void Change(PluginBeneathLayer k)
        {
            foreach (var s in layers) if (s.Layer.Id == k.Id) { s.Layer = k; s.Since = Now - k.AgeMs; s.Born = Now - k.ShownMs; return; }
        }

        internal static void Clear()
        {
            foreach (var s in layers) { Drop(s); if (s.Lines != null) Object.Destroy(s.Lines); }
            layers.Clear();
            world = 0;
        }

        private static void Drop(Shown s)
        {
            foreach (var m in s.Meshes) m.Destroy();
            s.Meshes.Clear();
        }

        internal static void Draw(WorldView view, Transform root, WorldObject player, float dt)
        {
            if (layers.Count == 0 || player == null) return;
            foreach (var s in layers)
            {
                var k = s.Layer;
                s.Part = Mathf.MoveTowards(s.Part, k.Shown ? 1f : 0f, dt * 1000f / k.FadeMs);
                if (s.Part <= 0f) { Drop(s); continue; }
                if (shader == null) shader = Resources.Load<Shader>("Shaders/Beneath");
                while (s.Meshes.Count <= k.Children.Count) s.Meshes.Add(new PluginLookMesh(root, shader));
                float heading;
                double ms = Now;
                var at = k.At(ms - s.Since, out heading);
                if (!k.Turns) heading = 0f;
                s.Heading = s.Headed ? Mathf.MoveTowardsAngle(s.Heading, heading, TurnSpeed * dt) : heading;
                s.Headed = true;
                for (int n = 0; n < s.Order.Length; n++)
                {
                    int which = s.Order[n];
                    var c = which == 0 ? k.Subject : k.Children[which - 1];
                    var mesh = s.Meshes[which];
                    mesh.Begin();
                    int cell = c.Cell(ms, ms - s.Born);
                    var picture = c.Content.Length > 0 && cell >= 0 ? PluginLooksView.Picture(c.Content, cell, sheets) : null;
                    if (picture != null)
                    {
                        var seen = k.PlaceOf(c, at, s.Heading, player.Position.x, player.Position.y);
                        var place = new Vector2(seen.X, seen.Y);
                        float sway = c.Sway * Mathf.Sin((float)(ms / c.SwayMs % 1.0) * 2f * Mathf.PI);
                        if (which == 0) Lay(view, s, mesh, c, picture, place, s.Heading + c.Angle, player.Position);
                        else foreach (var stray in s.Strays[which - 1]) LayChild(view, s, mesh, c, picture, place, stray, sway, ms, dt, player.Position);
                    }
                    if (s.Lines == null) s.Lines = view.LinesOf(k.Grounds[0]);
                    Close(mesh, s, c, picture, FirstOrder + k.Id * (PluginBeneathRules.MaxChildren + 1) + n, ms);
                }
            }
        }

        private static void LayChild(WorldView view, Shown s, PluginLookMesh mesh, PluginBeneathPicture c, Texture2D picture, Vector2 place, PluginStray stray, float sway, double ms, float dt, Vector2 viewer)
        {
            var k = s.Layer;
            bool strays = c.Wander > 0f || c.Avoid > 0f;
            if (strays) { stray.Step(c, ms, dt, place.x, place.y, viewer.x, viewer.y); place += new Vector2(stray.X, stray.Y); }
            if (c.Follow > 0f) { var near = c.Followed(place.x, place.y, viewer.x, viewer.y); place += new Vector2(near.X, near.Y); }
            var toward = c.Toward == PluginBeneathRules.TowardViewer ? viewer : new Vector2(k.Point.X, k.Point.Y);
            float angle = c.Toward == PluginBeneathRules.TowardViewer || c.Toward == PluginBeneathRules.TowardPoint && k.HasPoint
                ? Mathf.Atan2(toward.y - place.y, toward.x - place.x) * Mathf.Rad2Deg : strays ? stray.Heading : s.Heading;
            Lay(view, s, mesh, c, picture, place, angle + c.Angle + sway, viewer);
        }

        private static float High(PluginBeneathPicture p, Texture2D picture) { return p.Size * picture.height / picture.width; }

        private static void Close(PluginLookMesh m, Shown s, PluginBeneathPicture p, Texture2D picture, int order, double ms)
        {
            var k = s.Layer;
            bool any = m.Corners > 0;
            m.Show(any);
            if (!any) return;
            m.End(picture, order);
            var to = m.Pictured;
            float full = 1f;
            to.SetColor(TintId, PluginEffectsView.Rgb(k.Color));
            to.SetFloat(DepthId, full * PluginBeneathLayer.Share(k.Depth, p, PluginBeneathRules.MaxDepth));
            to.SetFloat(SurfaceId, full * k.Surface);
            to.SetFloat(RefractId, full * k.Refract);
            to.SetFloat(TurnId, 2f * Mathf.PI / k.WaveTiles);
            to.SetFloat(PhaseId, (float)(ms / k.WaveMs % 1.0) * 2f * Mathf.PI);
            to.SetFloat(BlurId, full * k.Blur);
            to.SetTexture(LinesId, s.Lines);
            to.SetVector(SizeId, new Vector4(p.Size, High(p, picture), 0f, 0f));
        }

        private static void Lay(WorldView view, Shown s, PluginLookMesh mesh, PluginBeneathPicture p, Texture2D picture, Vector2 at, float angle, Vector2 player)
        {
            float w = p.Size, h = High(p, picture), more = 2f * (s.Layer.Refract + s.Layer.Blur * w / picture.width), wide = w + more, high = h + more, reach = 0.5f * Mathf.Sqrt(wide * wide + high * high);
            if ((at - player).magnitude > PluginLooksView.Reaches + reach) return;
            var colour = new Color(1f, 1f, 1f, p.Opacity * s.Part);
            int x0 = Mathf.FloorToInt(Mathf.Max(at.x - reach, player.x - PluginLooksView.Reaches)), x1 = Mathf.FloorToInt(Mathf.Min(at.x + reach, player.x + PluginLooksView.Reaches));
            int y0 = Mathf.FloorToInt(Mathf.Max(at.y - reach, player.y - PluginLooksView.Reaches)), y1 = Mathf.FloorToInt(Mathf.Min(at.y + reach, player.y + PluginLooksView.Reaches));
            bool lit = p.Lit > 0f && PluginLooksView.AnyLight;
            double ms = Now;
            for (int ty = y0; ty <= y1; ty++)
                for (int tx = x0; tx <= x1; tx++)
                {
                    if (!s.Layer.Clips(view.GroundTypeAt(tx, ty), tx, ty) || !PluginClip.Square(tx, ty, at.x, at.y, wide, high, angle, corners)) continue;
                    for (int i = 0; i < corners.Count; i += 4) { corners[i + 2] = (corners[i + 2] - 0.5f) * wide / w + 0.5f; corners[i + 3] = (corners[i + 3] - 0.5f) * high / h + 0.5f; }
                    mesh.Piece(corners, colour);
                    if (lit) mesh.Light(corners, p, ms);
                }
        }

    }

    internal static class PluginTrailView
    {
        private const int Order = PluginLooksView.AboveGround;

        private sealed class Mark { public SpriteRenderer Drawn; public PluginTrail Trail; public float Born; }

        private static readonly Queue<Mark> marks = new Queue<Mark>();
        private static readonly Stack<SpriteRenderer> free = new Stack<SpriteRenderer>();
        private static readonly Dictionary<int, Vector2> last = new Dictionary<int, Vector2>();
        private static readonly List<Mark> kept = new List<Mark>();
        private static PluginTrailMessage told;
        private static SheetLibrary sheets;
        private static Transform root;

        internal static void On(PluginTrailPacket p, SheetLibrary library)
        {
            if (p.Message == null) { Debug.LogWarning("[trails] dropped: " + p.Wrong); return; }
            told = p.Message;
            sheets = library;
            var gone = new List<int>();
            foreach (int id in last.Keys) if (!told.Walkers.Exists(w => w.Key == id)) gone.Add(id);
            foreach (int id in gone) last.Remove(id);
        }

        internal static void Clear()
        {
            told = null;
            last.Clear();
            while (marks.Count > 0) Free(marks.Dequeue());
        }

        private static void Free(Mark m)
        {
            if (m.Drawn == null) return;
            m.Drawn.enabled = false;
            free.Push(m.Drawn);
        }

        internal static void Draw(WorldView view, Transform world)
        {
            if (told == null && marks.Count == 0) return;
            if (root == null) { root = new GameObject("Plugin trails").transform; root.SetParent(world, false); }
            if (told != null)
                foreach (var w in told.Walkers)
                {
                    var o = view.Find(w.Key);
                    if (o == null || o.Go == null || o.Dead) { last.Remove(w.Key); continue; }
                    Vector2 from;
                    if (!last.TryGetValue(w.Key, out from)) { last[w.Key] = o.Position; continue; }
                    var t = told.Trails.Find(k => k.Id == w.Value);
                    var step = o.Position - from;
                    if (step.magnitude < t.Every) continue;
                    last[w.Key] = o.Position;
                    if (step.magnitude > 3f) continue;
                    if (t.Grounds.Length == 0 || System.Array.IndexOf(t.Grounds, view.GroundTypeAt(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))) >= 0) Lay(t, o.Position, step);
                }
            kept.Clear();
            while (marks.Count > 0)
            {
                var m = marks.Dequeue();
                float age = (Time.time - m.Born) * 1000f / m.Trail.LifeMs;
                if (age >= 1f || m.Drawn == null) { Free(m); continue; }
                var c = PluginEffectsView.Rgb(m.Trail.Color);
                c.a = m.Trail.Opacity * Mathf.Min(1f, 2f * (1f - age));
                m.Drawn.color = c;
                kept.Add(m);
            }
            foreach (var m in kept) marks.Enqueue(m);
        }

        private static void Lay(PluginTrail t, Vector2 at, Vector2 step)
        {
            var sprite = sheets.Get(t.Content, t.Index, false);
            if (sprite == null) return;
            if (marks.Count >= PluginTrailRules.MaxMarks) Free(marks.Dequeue());
            SpriteRenderer sr = null;
            while (sr == null && free.Count > 0) sr = free.Pop();
            if (sr == null) { sr = new GameObject("plugin mark").AddComponent<SpriteRenderer>(); sr.transform.SetParent(root, false); }
            sr.sprite = sprite;
            sr.enabled = true;
            sr.sortingOrder = Order;
            sr.transform.SetPositionAndRotation(WorldView.ToWorld(at), Quaternion.Euler(0f, 0f, t.Turns ? -Mathf.Atan2(step.y, step.x) * Mathf.Rad2Deg : 0f));
            sr.transform.localScale = Vector3.one * (t.Size / Mathf.Max(0.01f, sprite.bounds.size.x));
            marks.Enqueue(new Mark { Drawn = sr, Trail = t, Born = Time.time });
        }

    }

    public sealed partial class WorldView
    {
        internal Texture2D LinesOf(int type)
        {
            var px = PixelsOfGround(type);
            int side = px == null ? 0 : Mathf.RoundToInt(Mathf.Sqrt(px.Length));
            bool drawn = px != null && side > 0 && side * side == px.Length;
            var lines = new Texture2D(drawn ? side : 1, drawn ? side : 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            float mean = 0f;
            if (drawn) foreach (var c in px) mean += c.grayscale / px.Length;
            for (int i = 0; i < lines.width * lines.height; i++)
            {
                float g = px != null && mean > 0.01f ? Mathf.Clamp01(0.5f * px[i].grayscale / mean) : 0.5f;
                lines.SetPixel(i % lines.width, i / lines.width, new Color(g, g, g, 1f));
            }
            lines.Apply(false, true);
            return lines;
        }

        internal int GroundTypeAt(int x, int y)
        {
            int t;
            return groundAt.TryGetValue(Key(x, y), out t) && t != EmptyGround ? t : 0;
        }

        internal bool ShotSeen(ProjectileInfo kind, float x, float y)
        {
            GroundInfo g;
            return kind.SeenOver == null || data.Grounds.TryGetValue(GroundTypeAt(Mathf.FloorToInt(x), Mathf.FloorToInt(y)), out g) && kind.SeenOver.Contains(g.Id);
        }
    }

    public sealed partial class AudioManager
    {
        private static string ownTrack, ownWorld;

        internal static void PlayWorldMusic(string name, string world)
        {
            ownTrack = name; ownWorld = world;
            fadePerSecond = FadePerSecond;
            PlayMusic(name, world);
        }

        internal static void OnPlugin(PluginMusicPacket p)
        {
            if (p.Message == null) { Debug.LogWarning("[music] dropped: " + p.Wrong); return; }
            fadePerSecond = MusicLevel * 1000f / p.Message.FadeMs;
            if (p.Message.Track.Length > 0) PlayMusic(p.Message.Track); else PlayMusic(ownTrack, ownWorld);
        }
        private static float fadePerSecond = FadePerSecond;
    }

    public sealed partial class Sidebar
    {
        private Texture2D notePicture;

        private void PictureOf(PluginPanelMessage m)
        {
            if (notePicture != null) UnityEngine.Object.Destroy(notePicture);
            notePicture = m.Picture == null ? null : sheets.Together(m.Picture.Content, m.Picture.Index, m.Picture.Count, m.Picture.Across);
            if (m.Picture != null && notePicture == null) Debug.LogWarning("[panels] the note's picture " + m.Picture.Content + " is not here");
        }

    }

    public sealed partial class SheetLibrary
    {
        internal Texture2D Together(string sheet, int index, int count, int across)
        {
            SheetDef def;
            if (!defs.TryGetValue(sheet, out def)) return null;
            var all = GetPixels(def.file);
            int perRow = System.Math.Max(1, all.W / def.cellW), rows = count / across;
            var t = new Texture2D(def.cellW * across, def.cellH * rows, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < count; i++)
            {
                int cell = index + i, x = cell % perRow * def.cellW, y = all.H - (cell / perRow + 1) * def.cellH;
                if (y < 0 || x + def.cellW > all.W) { Object.Destroy(t); return null; }
                t.SetPixels(i % across * def.cellW, (rows - 1 - i / across) * def.cellH, def.cellW, def.cellH, all.GetPixels(x, y, def.cellW, def.cellH));
            }
            t.Apply(false, true);
            return t;
        }
    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
