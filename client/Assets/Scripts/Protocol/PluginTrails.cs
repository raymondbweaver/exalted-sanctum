using System;
using System.Collections.Generic;

namespace ExaltedSanctum.Protocol
{
    public static class PluginTrailRules
    {
        public const string Feature = "effects.3";
        public const int MaxTrails = 8, MinLife = 500, MaxLife = 20000, MinFade = 300, MaxFade = 10000, MaxTrack = 100;
        public const float MinSize = 0.1f, MaxSize = 3, MinEvery = 0.2f, MaxEvery = 4;
        public const int MaxMarks = 300;
        public const int MaxWalkers = 255;
    }

    public sealed class PluginTrail
    {
        public int Id;
        public string Content = "";
        public int Index, Color = 0xFFFFFF, LifeMs = 4000;
        public float Size = 0.5f, Opacity = 0.6f, Every = 0.6f;
        public bool Turns = true;
        public int[] Grounds = new int[0];

        internal void Write(PluginBytes b)
        {
            b.Byte(Id); b.Text(Content); b.Short(Index); b.Int(Color); b.Int(LifeMs); b.Real(Size); b.Real(Opacity); b.Real(Every); b.Flag(Turns); b.Grounds(Grounds);
        }

        internal static PluginTrail Read(PluginBytes b)
        {
            var t = new PluginTrail { Id = b.Byte(), Content = b.Content(), Index = b.Short(), Color = b.Whole(0, 0xFFFFFF) };
            t.LifeMs = b.Whole(PluginTrailRules.MinLife, PluginTrailRules.MaxLife);
            t.Size = b.Real(PluginTrailRules.MinSize, PluginTrailRules.MaxSize);
            t.Opacity = b.Real(0.05f, 1);
            t.Every = b.Real(PluginTrailRules.MinEvery, PluginTrailRules.MaxEvery);
            t.Turns = b.Flag();
            t.Grounds = b.Grounds(0);
            if (t.Id < 1 || t.Id > PluginTrailRules.MaxTrails || t.Content.Length == 0) throw new ArgumentException("a trail is out of range");
            return t;
        }
    }

    public sealed class PluginTrailMessage
    {
        public int World;
        public List<PluginTrail> Trails = new List<PluginTrail>();
        public List<KeyValuePair<int, int>> Walkers = new List<KeyValuePair<int, int>>();

        public byte[] ToBytes()
        {
            var b = new PluginBytes();
            b.Int(World); b.Byte(Trails.Count);
            foreach (var t in Trails) t.Write(b);
            b.Byte(Walkers.Count);
            foreach (var w in Walkers) { b.Int(w.Key); b.Byte(w.Value); }
            return b.ToArray();
        }

        public static PluginTrailMessage Read(byte[] body, out string wrong)
        {
            wrong = null;
            try
            {
                var b = new PluginBytes(body);
                var m = new PluginTrailMessage { World = b.Int() };
                int n = b.Byte();
                if (n > PluginTrailRules.MaxTrails) throw new ArgumentException("there are " + n);
                for (int i = 0; i < n; i++)
                {
                    var t = PluginTrail.Read(b);
                    if (m.Trails.Exists(o => o.Id == t.Id)) throw new ArgumentException("two have one number");
                    m.Trails.Add(t);
                }
                n = b.Byte();
                for (int i = 0; i < n; i++)
                {
                    int who = b.Int(), trail = b.Byte();
                    if (!m.Trails.Exists(o => o.Id == trail)) throw new ArgumentException("someone leaves a trail that is not there");
                    m.Walkers.Add(new KeyValuePair<int, int>(who, trail));
                }
                if (!b.AtEnd) throw new ArgumentException("there is more after its end");
                return m;
            }
            catch (ArgumentException e) { wrong = e.Message; return null; }
        }
    }

    public sealed class PluginMusicMessage
    {
        public int World, FadeMs;
        public string Track = "";

        public byte[] ToBytes()
        {
            var b = new PluginBytes();
            b.Int(World); b.Int(FadeMs); b.Text(Track);
            return b.ToArray();
        }

        public static PluginMusicMessage Read(byte[] body, out string wrong)
        {
            wrong = null;
            try
            {
                var b = new PluginBytes(body);
                var m = new PluginMusicMessage { World = b.Int(), FadeMs = b.Whole(PluginTrailRules.MinFade, PluginTrailRules.MaxFade), Track = b.Text() };
                if (m.Track.Length > PluginTrailRules.MaxTrack || !b.AtEnd) throw new ArgumentException("it is too long");
                return m;
            }
            catch (ArgumentException e) { wrong = e.Message; return null; }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
