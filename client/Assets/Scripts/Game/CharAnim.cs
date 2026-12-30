using System;
using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class CharAnim
    {
        public const int Right = 0, Left = 1, Down = 2, Up = 3;
        public const int Stand = 0, Walk = 1, Attack = 2, PlayerWalk = 3;

        private static readonly int[][] Preference =
        {
            new[] { Left, Up, Down }, new[] { Up, Left, Down }, new[] { Up, Right, Down }, new[] { Right, Up, Down },
            new[] { Right, Down }, new[] { Down, Right }, new[] { Down, Left }, new[] { Left, Down }
        };

        private static readonly Dictionary<string, CharAnim> cache = new Dictionary<string, CharAnim>();
        private static readonly Dictionary<(string, int), CharAnim> plainCache = new Dictionary<(string, int), CharAnim>();

        internal static void DropPlugins()
        {
            foreach (var key in new List<string>(cache.Keys)) if (PluginAssets.IsNamed(key)) cache.Remove(key);
            foreach (var key in new List<(string, int)>(plainCache.Keys)) if (PluginAssets.IsNamed(key.Item1)) plainCache.Remove(key);
        }

        private readonly Sprite[][][] frames = new Sprite[4][][];
        private sealed class Later { public Color[][] Cells, Masks; public int B, W, H; public bool Mirror, DownOrUp, StandFirst; }
        private readonly Later[] later = new Later[4];
        private static readonly List<CharAnim> warming = new List<CharAnim>();
        internal static bool AtOnce;
        private SheetLibrary sheets;
        private int tex1, tex2;
        private bool threeSteps;

        private sealed class Moving
        {
            public Color[] Pixels, Mask;
            public Color[] Dyed, Flipped;
            public int W, H, OriginX, RectW;
            public bool Flip;
            public float Baked;
        }
        private Dictionary<Sprite, Moving> moving;

        public static HashSet<Sprite> MovingFrames { get; } = new HashSet<Sprite>();
        public static Action<Sprite, Color[]> Redyed;

        public static HashSet<Sprite> WideFrames { get; } = new HashSet<Sprite>();

        public static CharAnim Get(SheetLibrary sheets, string sheet, int index, int tex1 = 0, int tex2 = 0)
        {
            CharAnim a;
            bool plain = tex1 == 0 && tex2 == 0;
            if (plain && plainCache.TryGetValue((sheet, index), out a)) return a;
            var key = sheet + "#" + index + "#" + tex1 + "#" + tex2;
            if (cache.TryGetValue(key, out a)) { if (plain) plainCache[(sheet, index)] = a; return a; }
            a = Build(sheets, sheet, index, tex1, tex2);
            cache[key] = a;
            if (plain) plainCache[(sheet, index)] = a;
            return a;
        }

        private static CharAnim Build(SheetLibrary sheets, string sheet, int index, int tex1, int tex2)
        {
            int w, h; bool downFirst, threeSteps;
            var cells = sheets.GetCharCells(sheet, index, out w, out h, out downFirst, out threeSteps);
            if (cells == null || cells.Length < 7) return null;
            var masks = tex1 != 0 || tex2 != 0 ? sheets.GetCharMaskCells(sheet, index) : null;
            if (masks != null && masks.Length != cells.Length) masks = null;
            var a = new CharAnim { sheets = sheets, tex1 = tex1, tex2 = tex2, threeSteps = threeSteps };
            System.Func<int, bool> first = b => sheets.StandFirst(sheet, index, b / 7);
            if (!downFirst)
            {
                a.Plan(Right, cells, masks, 0, false, false, w, h, first(0));
                a.Plan(Left, cells, masks, 0, true, false, w, h, first(0));
                if (HasRow(cells, 7)) a.Plan(Down, cells, masks, 7, false, true, w, h, first(7));
                if (HasRow(cells, 14)) a.Plan(Up, cells, masks, 14, false, true, w, h, first(14));
            }
            else
            {
                a.Plan(Down, cells, masks, 0, false, true, w, h, first(0));
                if (cells.Length >= 14)
                {
                    a.Plan(Right, cells, masks, 7, false, false, w, h, first(7));
                    a.Plan(Left, cells, masks, 7, true, false, w, h, first(7));
                }
                if (HasRow(cells, 14)) a.Plan(Up, cells, masks, 14, false, true, w, h, first(14));
            }
            if (!AtOnce) warming.Add(a);
            return a;
        }

        private void Plan(int direction, Color[][] cells, Color[][] masks, int b, bool mirror, bool downOrUp, int w, int h, bool standFirst)
        {
            if (AtOnce) frames[direction] = Group(cells, masks, b, mirror, downOrUp, w, h, standFirst);
            else later[direction] = new Later { Cells = cells, Masks = masks, B = b, Mirror = mirror, DownOrUp = downOrUp, W = w, H = h, StandFirst = standFirst };
        }

        private bool Has(int direction) { return frames[direction] != null || later[direction] != null; }

        private Sprite[][] Dir(int direction)
        {
            var l = later[direction];
            if (l != null)
            {
                later[direction] = null;
                frames[direction] = Group(l.Cells, l.Masks, l.B, l.Mirror, l.DownOrUp, l.W, l.H, l.StandFirst);
            }
            return frames[direction];
        }

        public static bool Warming { get { return warming.Count > 0; } }

        public static void Warm(long budget)
        {
            if (warming.Count == 0) return;
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            while (warming.Count > 0)
            {
                var a = warming[warming.Count - 1];
                int d = 0;
                while (d < 4 && a.later[d] == null) d++;
                if (d == 4) { warming.RemoveAt(warming.Count - 1); continue; }
                a.Dir(d);
                if (System.Diagnostics.Stopwatch.GetTimestamp() - began > budget) return;
            }
        }

        private static bool HasRow(Color[][] cells, int b)
        {
            if (cells.Length < b + 7) return false;
            for (int i = 0; i < 7; i++) if (!IsEmpty(cells[b + i])) return true;
            return false;
        }

        private static bool IsEmpty(Color[] px)
        {
            if (px == null) return true;
            foreach (var c in px) if (c.a > 0f) return false;
            return true;
        }

        private static Color[] Flip(Color[] px, int w, int h) { return FlipInto(null, px, w, h); }

        private Sprite Make(Color[] px, Color[] mask, int w, int h, bool flip, int originX = 0, int rectW = 0)
        {
            var source = px;
            int scale = 1;
            if (mask != null)
            {
                px = Dye.Apply(sheets, px, mask, w, h, tex1, tex2, Time.time, originX, rectW);
                scale = Dye.Scale;
            }
            if (flip) px = Flip(px, w * scale, h * scale);
            var t = new Texture2D(w * scale, h * scale, TextureFormat.RGBA32, false, false, !SheetLibrary.OldCells) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(false, false);
            var sprite = Sprite.Create(t, new Rect(0, 0, w * scale, h * scale), new Vector2(0.5f, 0f), 8 * scale, 0, SpriteMeshType.FullRect);
            if (rectW > 0 && rectW < w) WideFrames.Add(sprite);
            if (mask != null && (Dye.Moves(tex1) || Dye.Moves(tex2)))
            {
                if (moving == null) moving = new Dictionary<Sprite, Moving>();
                moving[sprite] = new Moving { Pixels = source, Mask = mask, W = w, H = h, OriginX = originX, RectW = rectW, Flip = flip, Baked = Time.time };
                MovingFrames.Add(sprite);
            }
            else GuiAtlas.Allow(t);
            return sprite;
        }

        private void Animate(Sprite s)
        {
            Moving m;
            if (s == null || !moving.TryGetValue(s, out m) || m.Baked.CompareTo(Time.time) == 0) return;
            m.Baked = Time.time;
            var px = m.Dyed = Dye.ApplyInto(m.Dyed, sheets, m.Pixels, m.Mask, m.W, m.H, tex1, tex2, Time.time, m.OriginX, m.RectW);
            if (m.Flip) px = m.Flipped = FlipInto(m.Flipped, px, m.W * Dye.Scale, m.H * Dye.Scale);
            s.texture.SetPixels(px);
            if (s == Portrait) s.texture.Apply(false, false);
            if (Redyed != null) Redyed(s, px);
        }

        private static Color[] FlipInto(Color[] r, Color[] px, int w, int h)
        {
            if (r == null || r.Length != px.Length) r = new Color[px.Length];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) r[y * w + x] = px[y * w + (w - 1 - x)];
            return r;
        }

        private static Color[] Widen(Color[] body, Color[] extension, int w, int h)
        {
            var wide = new Color[w * 3 * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    wide[y * w * 3 + w + x] = body[y * w + x];
                    wide[y * w * 3 + 2 * w + x] = extension[y * w + x];
                }
            return wide;
        }

        private Sprite[][] Group(Color[][] cells, Color[][] masks, int b, bool mirror, bool downOrUp, int w, int h, bool standFirst)
        {
            Color[] stand = cells[b];
            Color[] walkA = IsEmpty(cells[b + 1]) ? null : cells[b + 1];
            Color[] walkB = walkA == null || IsEmpty(cells[b + 2]) ? null : cells[b + 2];
            Color[] walkC = threeSteps && walkB != null && !IsEmpty(cells[b + 3]) ? cells[b + 3] : null;
            Color[] attackA = IsEmpty(cells[b + 4]) ? null : cells[b + 4];
            Color[] attackB = IsEmpty(cells[b + 5]) ? null : cells[b + 5];
            Color[] extension = cells[b + 6];
            System.Func<int, Color[]> mask = i => masks != null ? masks[b + i] : null;
            Color[] attackBMask = mask(5);
            int attackBWidth = w;
            if (attackB != null && !IsEmpty(extension))
            {
                attackB = Widen(attackB, extension, w, h);
                if (attackBMask != null) attackBMask = Widen(attackBMask, mask(6), w, h);
                attackBWidth = w * 3;
            }

            var result = new Sprite[4][];
            result[Stand] = new[] { Make(stand, mask(0), w, h, mirror) };
            var walk = new List<Sprite>();
            if (standFirst || walkA == null) walk.Add(result[Stand][0]);
            if (walkA != null) walk.Add(Make(walkA, mask(1), w, h, mirror));
            Sprite second = null;
            if (walkB != null)
            {
                walk.Add(second = Make(walkB, mask(2), w, h, mirror));
                if (walkC != null) walk.Add(Make(walkC, mask(3), w, h, mirror));
            }
            else if (walkA != null && !threeSteps)
            {
                if (downOrUp) walk.Add(Make(walkA, mask(1), w, h, !mirror));
                else walk.Add(result[Stand][0]);
            }
            result[Walk] = walk.ToArray();
            result[PlayerWalk] = threeSteps || walkA == null ? result[Walk] : new[] { result[Stand][0], walk[0], second ?? result[Stand][0] };

            if (attackA == null && attackB == null) result[Attack] = result[Walk];
            else
            {
                var attack = new List<Sprite>();
                if (attackA != null) attack.Add(Make(attackA, mask(4), w, h, mirror));
                if (attackB != null) attack.Add(Make(attackB, attackBMask, attackBWidth, h, mirror, attackBWidth > w ? w : 0, attackBWidth > w ? 2 * w : w));
                result[Attack] = attack.ToArray();
            }
            return result;
        }

        public const int EnemyAttackMs = 300;

        public static float WalkPeriodMs(float tilesPerMs)
        {
            float p = 0.5f / Mathf.Max(tilesPerMs, 1e-6f);
            return p + (400f - p % 400f);
        }

        public static float PlayerWalkPeriodMs(float tilesPerMs) { return 3.5f / Mathf.Max(tilesPerMs, 1e-6f); }

        public static int PlayerAttackMs(float attacksPerSecond, float rateOfFire)
        {
            return Mathf.Max(1, (int)(1000f / Mathf.Max(0.0001f, attacksPerSecond * rateOfFire)));
        }

        public Sprite Portrait
        {
            get
            {
                foreach (int d in PortraitSides) if (Has(d)) return Dir(d)[Stand][0];
                return null;
            }
        }
        private static readonly int[] PortraitSides = { Right, Down, Up, Left };

        public Sprite PortraitNow
        {
            get { var s = Portrait; if (moving != null) Animate(s); return s; }
        }

        public Sprite[] Frames(int direction, int action) { return Has(direction) ? Dir(direction)[action] : null; }

        public static Sprite PortraitFor(SheetLibrary sheets, GameData data, ObjectInfo cls, int skin, int tex1, int tex2)
        {
            ObjectInfo look = cls, worn;
            if (skin > 0 && data.Objects.TryGetValue(skin, out worn) && worn.Texture.IsValid) look = worn;
            if (look == null || !look.Texture.IsValid) return null;
            var anim = look.Texture.Animated ? Get(sheets, look.Texture.Sheet, look.Texture.Index, tex1, tex2) : null;
            return anim != null ? anim.Portrait : sheets.Picture(look);
        }

        public Sprite Pick(float facing, int action, float p, ref int sector)
        {
            float a = Mathf.Repeat(facing + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
            float u = a / (Mathf.PI / 4f) + 4f;
            float away = Mathf.Abs(Mathf.Repeat(u - (sector + 0.5f) + 4f, 8f) - 4f);
            if (sector < 0 || away > 0.75f) sector = ((int)u) % 8;
            Sprite[][] dir = null;
            foreach (var d in Preference[sector]) if (Has(d)) { dir = Dir(d); break; }
            if (dir == null) return null;
            var list = dir[action];
            int i = Mathf.Clamp((int)(Mathf.Clamp(p, 0f, 0.99999f) * list.Length), 0, list.Length - 1);
            if (moving != null) Animate(list[i]);
            return list[i];
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
