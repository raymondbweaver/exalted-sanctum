using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public static class PluginBeneathRules
    {
        public const string Feature = "looks.2";
        public const string MoreFeature = "looks.3";
        public const int MaxLayers = 8, MaxChildren = 8, MaxMembers = 24, MaxGrounds = 8, MaxPoints = 16, MaxFrames = 64;
        public const float MinSize = 0.25f, MaxPlainSize = 16, MaxSize = 32, MaxOffset = 16, MaxDepth = 0.9f, MinSpeed = 0.1f, MaxSpeed = 10, MaxWander = 4, MaxAvoid = 6;
        public const float MaxSurface = 0.8f, MaxRefract = 0.5f, MinWaveTiles = 1, MaxWaveTiles = 16, MaxBlur = 2, MaxParallax = 0.5f, MaxSway = 90;
        public const int MinWaveMs = 1000, MaxWaveMs = 60000, MinSwayMs = 300, MaxSwayMs = 60000;
        public const int MinFrameMs = 50, MaxFrameMs = 10000, MinFade = 300, MaxFade = 10000;
        public const int MaxCoordinate = 2047;
        public const float MaxFollow = 4, MinFollowTiles = 1, MaxFollowTiles = 24;
        public const int PlayClock = 0, PlayLoop = 1, PlayOnce = 2, PlayHold = 3;
        public static readonly string[] Plays = { "clock", "loop", "once", "hold" };
        public const int TowardNone = 0, TowardPoint = 1, TowardViewer = 2;
        public static readonly string[] Towards = { "none", "point", "viewer" };
    }

    public sealed class PluginBeneathPicture
    {
        public string Content = "";
        public int Index, Frames = 1, FrameMs = 200;
        public float Size = 1, Angle, Opacity = 1;
        public float X, Y;
        public int Count = 1;
        public int Toward;
        public float Below;
        public float Sway;
        public int SwayMs = 2000;
        public float Wander, Avoid;
        public int Play;
        public float Follow, FollowTiles = 6;
        public float Lit;

        public bool More { get { return Play != PluginBeneathRules.PlayClock || Follow > 0f || Lit > 0f || Size > PluginBeneathRules.MaxPlainSize; } }

        public int Cell(double ms, double age)
        {
            long n = (long)((Play == PluginBeneathRules.PlayClock ? ms : Math.Max(0, age)) / FrameMs);
            if (Play == PluginBeneathRules.PlayOnce && n >= Frames) return -1;
            return Index + (int)(Play == PluginBeneathRules.PlayHold ? Math.Min(n, Frames - 1) : n % Frames);
        }

        public PluginPoint Followed(float placeX, float placeY, float viewerX, float viewerY)
        {
            float x = (viewerX - placeX) / FollowTiles, y = (viewerY - placeY) / FollowTiles, far = (float)Math.Sqrt(x * x + y * y), k = far > 1f ? Follow / far : Follow;
            return new PluginPoint(x * k, y * k);
        }

        public float Answer(float dark, float glow)
        {
            return (1f - Lit * Math.Min(1f, dark / PluginLookRules.MaxCover)) * (1f + Lit * Math.Min(1f, 2f * glow)) - 1f;
        }

        internal void WriteMore(PluginBytes b) { b.Byte(Play); b.Real(Follow); b.Real(FollowTiles); b.Real(Lit); }

        internal void ReadMore(PluginBytes b)
        {
            Play = b.Byte();
            if (Play > PluginBeneathRules.PlayHold) throw new ArgumentException("its frames go in no known way");
            Follow = b.Real(0, PluginBeneathRules.MaxFollow);
            FollowTiles = b.Real(PluginBeneathRules.MinFollowTiles, PluginBeneathRules.MaxFollowTiles);
            if (Follow > FollowTiles) throw new ArgumentException("it would go past who it follows");
            Lit = b.Real(0, 1);
        }

        internal void Write(PluginBytes b, bool more)
        {
            b.Text(Content); b.Short(Index); b.Byte(Frames); b.Short(FrameMs);
            b.Real(Size); b.Real(Angle); b.Real(Opacity); b.Real(X); b.Real(Y); b.Byte(Count); b.Byte(Toward); b.Real(Wander); b.Real(Avoid);
            b.Real(Below); b.Real(Sway); b.Int(SwayMs);
            if (more) WriteMore(b);
        }

        internal static PluginBeneathPicture Read(PluginBytes b, bool child, bool more)
        {
            var p = new PluginBeneathPicture { Content = b.Content(), Index = b.Short(), Frames = b.Byte(), FrameMs = b.Short() };
            p.Size = b.Real(PluginBeneathRules.MinSize, more ? PluginBeneathRules.MaxSize : PluginBeneathRules.MaxPlainSize);
            p.Angle = b.Real(-360, 360);
            p.Opacity = b.Real(0.05f, 1);
            p.X = b.Real(-PluginBeneathRules.MaxOffset, PluginBeneathRules.MaxOffset);
            p.Y = b.Real(-PluginBeneathRules.MaxOffset, PluginBeneathRules.MaxOffset);
            p.Count = b.Byte();
            p.Toward = b.Byte();
            p.Wander = b.Real(0, PluginBeneathRules.MaxWander);
            p.Avoid = b.Real(0, PluginBeneathRules.MaxAvoid);
            p.Below = b.Real(-1, 1);
            p.Sway = b.Real(0, PluginBeneathRules.MaxSway);
            p.SwayMs = b.Whole(PluginBeneathRules.MinSwayMs, PluginBeneathRules.MaxSwayMs);
            if (p.Frames < 1 || p.Frames > PluginBeneathRules.MaxFrames || p.FrameMs < PluginBeneathRules.MinFrameMs || p.FrameMs > PluginBeneathRules.MaxFrameMs) throw new ArgumentException("its frames are out of range");
            if (p.Count < 1 || p.Count > PluginBeneathRules.MaxMembers || p.Toward > PluginBeneathRules.TowardViewer) throw new ArgumentException("a child is out of range");
            if (child && p.Content.Length == 0) throw new ArgumentException("a child has no sheet");
            if (more) p.ReadMore(b);
            return p;
        }
    }

    public struct PluginPoint { public float X, Y; public PluginPoint(float x, float y) { X = x; Y = y; } }

    public sealed class PluginBeneathLayer
    {
        public int Id;
        public bool Shown, Loop, Turns;
        public int FadeMs = 500, Color = 0xFFFFFF, AgeMs, ShownMs;
        public float Surface = 0.4f, Refract = 0.06f, WaveTiles = 3, Blur, Parallax;
        public int WaveMs = 4000;
        public float Depth, Speed = 1;
        public int[] Grounds = new int[0];
        public int X0, Y0, X1 = PluginBeneathRules.MaxCoordinate, Y1 = PluginBeneathRules.MaxCoordinate;
        public PluginPoint[] Path = new PluginPoint[0];
        public bool HasPoint;
        public PluginPoint Point;
        public PluginBeneathPicture Subject = new PluginBeneathPicture();
        public List<PluginBeneathPicture> Children = new List<PluginBeneathPicture>();

        private const int MoreBit = 0x80;
        public bool More { get { return Subject.More || Children.Exists(c => c.More); } }

        public PluginBeneathLayer Copy() { return (PluginBeneathLayer)MemberwiseClone(); }

        public bool Clips(int ground, int x, int y) { return x >= X0 && x <= X1 && y >= Y0 && y <= Y1 && Array.IndexOf(Grounds, ground) >= 0; }

        public PluginPoint At(double ms, out float heading)
        {
            heading = 0f;
            int legs = Path.Length < 2 ? 0 : Loop ? Path.Length : Path.Length - 1;
            double all = 0;
            for (int i = 0; i < legs; i++) all += Leg(i);
            if (all < 0.001) return Path[0];
            double left = Math.Max(0, ms) / 1000.0 * Speed;
            if (Loop) left %= all;
            for (int i = 0; i < legs; i++)
            {
                double leg = Leg(i);
                if (leg < 0.001) continue;
                PluginPoint a = Path[i], b = Path[(i + 1) % Path.Length];
                heading = (float)(Math.Atan2(b.Y - a.Y, b.X - a.X) * 180 / Math.PI);
                if (left <= leg) return new PluginPoint((float)(a.X + (b.X - a.X) * left / leg), (float)(a.Y + (b.Y - a.Y) * left / leg));
                left -= leg;
            }
            return Path[Loop ? 0 : Path.Length - 1];
        }

        public static float Share(float of, PluginBeneathPicture p, float most) { return Math.Min(most, of * (1f + p.Below)); }

        public PluginPoint PlaceOf(PluginBeneathPicture p, PluginPoint at, float heading, float viewerX, float viewerY)
        {
            double turn = heading * Math.PI / 180, cos = Math.Cos(turn), sin = Math.Sin(turn);
            float along = Share(Parallax, p, PluginBeneathRules.MaxParallax);
            float x = at.X + (float)(p.X * cos - p.Y * sin), y = at.Y + (float)(p.X * sin + p.Y * cos);
            return new PluginPoint(x + (viewerX - x) * along, y + (viewerY - y) * along);
        }

        public int[] Order()
        {
            var all = new int[Children.Count + 1];
            var key = new double[all.Length];
            for (int i = 0; i < all.Length; i++) { all[i] = i; key[i] = i * 1e-4 - (i == 0 ? 0 : Children[i - 1].Below); }
            Array.Sort(key, all);
            return all;
        }

        private double Leg(int i)
        {
            PluginPoint a = Path[i], b = Path[(i + 1) % Path.Length];
            double x = b.X - a.X, y = b.Y - a.Y;
            return Math.Sqrt(x * x + y * y);
        }

        internal void Write(PluginBytes b)
        {
            bool more = More;
            b.Byte(more ? Id | MoreBit : Id); b.Flag(Shown); b.Flag(Loop); b.Flag(Turns); b.Flag(HasPoint);
            b.Int(FadeMs); b.Int(Color); b.Int(AgeMs); b.Real(Depth); b.Real(Speed);
            b.Real(Surface); b.Real(Refract); b.Real(WaveTiles); b.Real(Blur); b.Real(Parallax); b.Int(WaveMs);
            b.Grounds(Grounds);
            b.Short(X0); b.Short(Y0); b.Short(X1); b.Short(Y1);
            b.Byte(Path.Length);
            foreach (var p in Path) { b.Real(p.X); b.Real(p.Y); }
            b.Real(Point.X); b.Real(Point.Y);
            Subject.Write(b, more);
            b.Byte(Children.Count);
            foreach (var c in Children) c.Write(b, more);
            if (more) b.Int(ShownMs);
        }

        internal static PluginBeneathLayer Read(PluginBytes b)
        {
            int id = b.Byte();
            bool more = (id & MoreBit) != 0;
            var k = new PluginBeneathLayer { Id = id & ~MoreBit, Shown = b.Flag(), Loop = b.Flag(), Turns = b.Flag(), HasPoint = b.Flag() };
            if (k.Id < 1 || k.Id > PluginBeneathRules.MaxLayers) throw new ArgumentException("its number is out of range");
            k.FadeMs = b.Whole(PluginBeneathRules.MinFade, PluginBeneathRules.MaxFade);
            k.Color = b.Whole(0, 0xFFFFFF);
            k.AgeMs = b.Whole(0, int.MaxValue);
            k.Depth = b.Real(0, PluginBeneathRules.MaxDepth);
            k.Speed = b.Real(PluginBeneathRules.MinSpeed, PluginBeneathRules.MaxSpeed);
            k.Surface = b.Real(0, PluginBeneathRules.MaxSurface);
            k.Refract = b.Real(0, PluginBeneathRules.MaxRefract);
            k.WaveTiles = b.Real(PluginBeneathRules.MinWaveTiles, PluginBeneathRules.MaxWaveTiles);
            k.Blur = b.Real(0, PluginBeneathRules.MaxBlur);
            k.Parallax = b.Real(0, PluginBeneathRules.MaxParallax);
            k.WaveMs = b.Whole(PluginBeneathRules.MinWaveMs, PluginBeneathRules.MaxWaveMs);
            k.Grounds = b.Grounds(1);
            k.X0 = b.Short(); k.Y0 = b.Short(); k.X1 = b.Short(); k.Y1 = b.Short();
            if (k.X1 < k.X0 || k.Y1 < k.Y0 || k.X1 > PluginBeneathRules.MaxCoordinate || k.Y1 > PluginBeneathRules.MaxCoordinate) throw new ArgumentException("its area is outside every map");
            int points = b.Byte();
            if (points < 1 || points > PluginBeneathRules.MaxPoints) throw new ArgumentException("so many points do not go");
            k.Path = new PluginPoint[points];
            for (int i = 0; i < points; i++) k.Path[i] = Place(b);
            k.Point = Place(b);
            k.Subject = PluginBeneathPicture.Read(b, false, more);
            int children = b.Byte(), members = 0;
            if (children > PluginBeneathRules.MaxChildren) throw new ArgumentException("so many children do not go");
            for (int i = 0; i < children; i++) { var c = PluginBeneathPicture.Read(b, true, more); members += c.Count; k.Children.Add(c); }
            if (members > PluginBeneathRules.MaxMembers) throw new ArgumentException("so many children do not go");
            if (members == 0 && k.Subject.Content.Length == 0) throw new ArgumentException("it shows nothing");
            if (more) k.ShownMs = b.Whole(0, int.MaxValue);
            return k;
        }

        private static PluginPoint Place(PluginBytes b)
        {
            float x = b.Real(0, PluginBeneathRules.MaxCoordinate + 1);
            return new PluginPoint(x, b.Real(0, PluginBeneathRules.MaxCoordinate + 1));
        }
    }

    public sealed class PluginBeneathMessage
    {
        public bool All;
        public int World;
        public List<PluginBeneathLayer> Layers = new List<PluginBeneathLayer>();

        public byte[] ToBytes()
        {
            var b = new PluginBytes();
            b.Flag(All); b.Int(World); b.Byte(Layers.Count);
            foreach (var k in Layers) k.Write(b);
            return b.ToArray();
        }

        public static PluginBeneathMessage Read(byte[] body, out string wrong)
        {
            wrong = null;
            try
            {
                var b = new PluginBytes(body);
                var m = new PluginBeneathMessage { All = b.Flag(), World = b.Int() };
                int n = b.Byte();
                if (n > PluginBeneathRules.MaxLayers || !m.All && n != 1) throw new ArgumentException("there are " + n);
                for (int i = 0; i < n; i++)
                {
                    var k = PluginBeneathLayer.Read(b);
                    if (m.Layers.Exists(o => o.Id == k.Id)) throw new ArgumentException("two have one number");
                    m.Layers.Add(k);
                }
                if (!b.AtEnd) throw new ArgumentException("there is more after its end");
                return m;
            }
            catch (ArgumentException e) { wrong = e.Message; return null; }
        }
    }

    public static class PluginClip
    {
        [ThreadStatic] private static List<double> one, other;

        public static bool Square(int x, int y, float middleX, float middleY, float width, float height, float angle, List<float> corners)
        {
            corners.Clear();
            double turn = angle * Math.PI / 180, cos = Math.Cos(turn), sin = Math.Sin(turn);
            double mx = x + 0.5 - middleX, my = y + 0.5 - middleY;
            if (Math.Abs(mx * cos + my * sin) > width / 2.0 + 0.7072 || Math.Abs(my * cos - mx * sin) > height / 2.0 + 0.7072) return false;
            List<double> from = one ?? (one = new List<double>(16)), to = other ?? (other = new List<double>(16));
            from.Clear();
            for (int i = 0; i < 4; i++)
            {
                double dx = x + (i == 1 || i == 2 ? 1 : 0) - middleX, dy = y + (i > 1 ? 1 : 0) - middleY;
                from.Add(dx * cos + dy * sin); from.Add(dy * cos - dx * sin);
            }
            for (int side = 0; side < 4 && from.Count > 0; side++)
            {
                Half(from, to, side / 2, side % 2 == 0 ? 1 : -1, (side < 2 ? width : height) / 2.0);
                var was = from; from = to; to = was;
            }
            if (from.Count < 6) return false;
            double area = 0;
            for (int i = 0; i < from.Count; i += 2)
            {
                int n = (i + 2) % from.Count;
                area += from[i] * from[n + 1] - from[n] * from[i + 1];
            }
            if (Math.Abs(area) < 1e-6) return false;
            for (int i = 0; i < from.Count; i += 2)
            {
                double a = from[i], b = from[i + 1];
                corners.Add((float)(middleX + a * cos - b * sin)); corners.Add((float)(middleY + a * sin + b * cos));
                corners.Add((float)(a / width + 0.5)); corners.Add((float)(0.5 - b / height));
            }
            return true;
        }

        private static void Half(List<double> p, List<double> kept, int axis, int sign, double most)
        {
            kept.Clear();
            for (int i = 0; i < p.Count; i += 2)
            {
                int n = (i + 2) % p.Count;
                double a = most - sign * p[i + axis], b = most - sign * p[n + axis];
                if (a >= 0) { kept.Add(p[i]); kept.Add(p[i + 1]); }
                if (a >= 0 == b >= 0) continue;
                double t = a / (a - b);
                kept.Add(p[i] + (p[n] - p[i]) * t); kept.Add(p[i + 1] + (p[n + 1] - p[i + 1]) * t);
            }
        }
    }

    public sealed class PluginStray
    {
        private readonly double seed;
        private readonly float homeX, homeY;
        private float awayX, awayY, lastX, lastY;
        private bool moved;
        public float X, Y;
        public float Heading;

        public PluginStray(int number, int of, float wander)
        {
            seed = number * 2.399963;
            float r = of < 2 ? 0f : wander * (float)Math.Sqrt((number + 0.5) / of);
            homeX = r * (float)Math.Cos(seed);
            homeY = r * (float)Math.Sin(seed);
        }

        public void Step(PluginBeneathPicture c, double ms, float dt, float placeX, float placeY, float viewerX, float viewerY)
        {
            double t = ms / 1000.0;
            float wantX = homeX + c.Wander * 0.5f * (float)(Math.Sin(t * 0.31 + seed) + Math.Sin(t * 0.83 + seed * 3)) * 0.5f;
            float wantY = homeY + c.Wander * 0.5f * (float)(Math.Cos(t * 0.37 + seed * 2) + Math.Sin(t * 0.71 + seed * 5)) * 0.5f;
            float goX = 0f, goY = 0f;
            if (c.Avoid > 0f)
            {
                float dx = placeX + wantX + awayX - viewerX, dy = placeY + wantY + awayY - viewerY, far = (float)Math.Sqrt(dx * dx + dy * dy);
                if (far < 0.01f) { dx = (float)Math.Cos(seed); dy = (float)Math.Sin(seed); far = 1f; }
                float hx = placeX + wantX - viewerX, hy = placeY + wantY - viewerY, home = (float)Math.Sqrt(hx * hx + hy * hy);
                if (home < c.Avoid) { goX = dx / far * (c.Avoid - home); goY = dy / far * (c.Avoid - home); }
            }
            float k = 1f - (float)Math.Exp(-(goX * goX + goY * goY > 0f ? 5f : 1.2f) * dt);
            awayX += (goX - awayX) * k; awayY += (goY - awayY) * k;
            X = wantX + awayX; Y = wantY + awayY;
            float mx = placeX + X - lastX, my = placeY + Y - lastY;
            if (moved && mx * mx + my * my > 1e-8f) Heading = (float)(Math.Atan2(my, mx) * 180 / Math.PI);
            moved = true;
            lastX = placeX + X; lastY = placeY + Y;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
