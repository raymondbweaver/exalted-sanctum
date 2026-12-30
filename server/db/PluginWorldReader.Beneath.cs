using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{

    public sealed partial class PluginWorldDef
    {
        public Dictionary<string, PluginWorldBeneath> Beneath;
        public Dictionary<string, PluginWorldTrail> Trails;
    }

    public sealed class PluginWorldBeneath
    {
        public PluginBeneathLayer Layer;
        public List<string> Grounds;
    }

    public sealed class PluginWorldTrail
    {
        public PluginTrail Trail;
        public List<string> Grounds;
    }

    public sealed partial class PluginAction
    {
        public bool? Shows;
        public PluginPoint[] Path;
        public PluginPoint? Point;
        public float Speed;
        public bool Loop;
    }

    internal sealed partial class PluginWorldReader
    {
        internal partial interface IPlugin
        {
            void Asks(string feature, string at);
            string Sheet(string name, int lastPicture, string at);
        }

        private static float Num(PluginJson o, string field, float min, float max, float normal) { return o.Has(field) ? o.Real(o.Take(field), min, max, field) : normal; }

        private static int Colour(PluginJson o, int normal)
        {
            return o.Has("color") ? (int)PluginEffectReader.Value(o.Take("color"), new EffectParam { Name = "color", Type = EffectParamType.Colour, Max = 0xFFFFFF }, o.At) : normal;
        }

        private List<string> GroundNames(PluginJson o, bool needed)
        {
            var all = new List<string>();
            foreach (var g in o.List("grounds", PluginBeneathRules.MaxGrounds))
            {
                if (g.Type != JTokenType.String) throw o.Refuse("a ground is not a name");
                string full = plugin.Full((string)g, true, o.At, "it names");
                if (all.Contains(full)) throw o.Refuse("the ground \"" + full + "\" is in it twice");
                all.Add(full);
            }
            if (needed && all.Count == 0) throw o.Refuse("it names no grounds");
            return all;
        }

        private static PluginPoint Point(PluginSpot s) { return new PluginPoint(s.X, s.Y); }

        private void ReadBeneath(PluginJson o) { def.Beneath = o.Named("beneath", PluginBeneathRules.MaxLayers, ReadLayer); }

        private int layerCount, trailCount;

        private PluginWorldBeneath ReadLayer(JToken v, string at)
        {
            plugin.Asks(PluginBeneathRules.Feature, at);
            var o = new PluginJson(v, at);
            var k = new PluginBeneathLayer { Id = ++layerCount, Shown = o.Flag("start", true), Turns = o.Flag("turns", false) };
            var made = new PluginWorldBeneath { Layer = k, Grounds = GroundNames(o, true) };
            if (o.Has("area"))
            {
                var a = AreaOf(o);
                k.X0 = a.X0; k.Y0 = a.Y0; k.X1 = a.X1; k.Y1 = a.Y1;
            }
            k.FadeMs = o.Number("fadeMs", PluginBeneathRules.MinFade, PluginBeneathRules.MaxFade, 500);
            k.Depth = Num(o, "depth", 0, PluginBeneathRules.MaxDepth, 0);
            k.Color = Colour(o, 0x204060);
            k.Surface = Num(o, "surface", 0, PluginBeneathRules.MaxSurface, k.Surface);
            k.Refract = Num(o, "refract", 0, PluginBeneathRules.MaxRefract, k.Refract);
            k.WaveTiles = Num(o, "waveTiles", PluginBeneathRules.MinWaveTiles, PluginBeneathRules.MaxWaveTiles, k.WaveTiles);
            k.WaveMs = o.Number("waveMs", PluginBeneathRules.MinWaveMs, PluginBeneathRules.MaxWaveMs, k.WaveMs);
            k.Blur = Num(o, "blur", 0, PluginBeneathRules.MaxBlur, 0);
            k.Parallax = Num(o, "parallax", 0, PluginBeneathRules.MaxParallax, 0);
            if (o.OneOf("at", "path") == "at") k.Path = new[] { Point(Spot(o, "at")) };
            else ReadPath(o, out k.Path, out k.Speed, out k.Loop);
            if (o.Has("point")) { k.HasPoint = true; k.Point = Point(Spot(o, "point")); }
            if (o.Has("sheet")) k.Subject = ReadPicture(o, false);
            var children = o.List("children", PluginBeneathRules.MaxChildren);
            for (int i = 0; i < children.Count; i++)
            {
                var c = new PluginJson(children[i], at + ", child " + (i + 1));
                k.Children.Add(ReadPicture(c, true));
                c.Done();
            }
            int members = k.Children.Sum(c => c.Count);
            if (members > PluginBeneathRules.MaxMembers) throw o.Refuse("its children are " + members + " together, and " + PluginBeneathRules.MaxMembers + " are the most");
            if (members == 0 && k.Subject.Content.Length == 0) throw o.Refuse("it shows nothing: it has neither a sheet nor children");
            o.Done();
            return made;
        }

        private void ReadPath(PluginJson o, out PluginPoint[] path, out float speed, out bool loop)
        {
            var list = o.List("path", PluginBeneathRules.MaxPoints);
            if (list.Count < 1) throw o.Refuse("its path has no points");
            path = list.Select((p, i) => Point(p.Type == JTokenType.String ? def.Spots[o.Known(p, def.Spots, "the spot")] : ReadPoint(o, p, "point " + (i + 1) + " of its path"))).ToArray();
            speed = Num(o, "speed", PluginBeneathRules.MinSpeed, PluginBeneathRules.MaxSpeed, 1);
            loop = o.Flag("loop", false);
        }

        private PluginBeneathPicture ReadPicture(PluginJson o, bool child)
        {
            var p = new PluginBeneathPicture { Index = o.Number("index", 0, 4095, 0), Frames = o.Number("frames", 1, PluginBeneathRules.MaxFrames, 1) };
            p.FrameMs = o.Number("frameMs", PluginBeneathRules.MinFrameMs, PluginBeneathRules.MaxFrameMs, 200);
            p.Content = plugin.Sheet(o.Text("sheet", 40), p.Index + p.Frames - 1, o.At);
            p.Size = Num(o, "size", PluginBeneathRules.MinSize, PluginBeneathRules.MaxSize, 1);
            p.Angle = Num(o, "angle", -360, 360, 0);
            p.Opacity = Num(o, "opacity", 0.05f, 1, 1);
            p.Lit = Num(o, "lit", 0, 1, 0);
            if (o.Has("play"))
            {
                p.Play = System.Array.IndexOf(PluginBeneathRules.Plays, o.Text("play", 10));
                if (p.Play <= PluginBeneathRules.PlayClock) throw o.Refuse("play is none of " + string.Join(", ", PluginBeneathRules.Plays.Skip(1)));
            }
            if (child) ReadChild(o, p);
            if (p.More) plugin.Asks(PluginBeneathRules.MoreFeature, o.At);
            return p;
        }

        private static void ReadChild(PluginJson o, PluginBeneathPicture p)
        {
            if (o.Has("offset"))
            {
                var pair = o.ListOf(o.Take("offset"), 2, "offset");
                if (pair.Count != 2) throw o.Refuse("offset is not [x, y]");
                p.X = o.Real(pair[0], -PluginBeneathRules.MaxOffset, PluginBeneathRules.MaxOffset, "offset's x");
                p.Y = o.Real(pair[1], -PluginBeneathRules.MaxOffset, PluginBeneathRules.MaxOffset, "offset's y");
            }
            p.Follow = Num(o, "follow", 0, PluginBeneathRules.MaxFollow, 0);
            p.FollowTiles = Num(o, "followTiles", PluginBeneathRules.MinFollowTiles, PluginBeneathRules.MaxFollowTiles, p.FollowTiles);
            if (p.Follow > p.FollowTiles) throw o.Refuse("follow is more than followTiles: it would go past the player");
            p.Below = Num(o, "below", -1, 1, 0);
            p.Sway = Num(o, "sway", 0, PluginBeneathRules.MaxSway, 0);
            p.SwayMs = o.Number("swayMs", PluginBeneathRules.MinSwayMs, PluginBeneathRules.MaxSwayMs, 2000);
            p.Count = o.Number("count", 1, PluginBeneathRules.MaxMembers, 1);
            p.Wander = Num(o, "wander", 0, PluginBeneathRules.MaxWander, 0);
            p.Avoid = Num(o, "avoid", 0, PluginBeneathRules.MaxAvoid, 0);
            if (p.Count > 1 && p.Wander <= 0) throw o.Refuse("more than one need a wander, or they lie on one another");
            string toward = o.Text("toward", 10, "none");
            p.Toward = System.Array.IndexOf(PluginBeneathRules.Towards, toward);
            if (p.Toward < 0) throw o.Refuse("toward is none of " + string.Join(", ", PluginBeneathRules.Towards));
        }

        private void ReadBeneathAction(PluginJson o, PluginAction a)
        {
            a.Kind = PluginDo.Beneath;
            a.Subject = o.Known(o.Take("beneath"), def.Beneath, "the layer beneath");
            if (o.Has("show")) a.Shows = o.Flag("show", true);
            if (o.Has("path")) ReadPath(o, out a.Path, out a.Speed, out a.Loop);
            if (o.Has("point")) a.Point = Point(Spot(o, "point"));
            if (a.Shows == null && a.Path == null && a.Point == null) throw o.Refuse("it says none of show, path and point");
        }

        private void ReadTrails(PluginJson o) { def.Trails = o.Named("trails", PluginTrailRules.MaxTrails, ReadTrail); }

        private PluginWorldTrail ReadTrail(JToken v, string at)
        {
            plugin.Asks(PluginTrailRules.Feature, at);
            var o = new PluginJson(v, at);
            var t = new PluginTrail { Id = ++trailCount, Index = o.Number("index", 0, 4095, 0) };
            t.Content = plugin.Sheet(o.Text("sheet", 40), t.Index, at);
            t.Size = Num(o, "size", PluginTrailRules.MinSize, PluginTrailRules.MaxSize, 0.5f);
            t.Opacity = Num(o, "opacity", 0.05f, 1, 0.6f);
            t.Every = Num(o, "every", PluginTrailRules.MinEvery, PluginTrailRules.MaxEvery, 0.6f);
            t.LifeMs = o.Number("lifeMs", PluginTrailRules.MinLife, PluginTrailRules.MaxLife, 4000);
            t.Color = Colour(o, 0xFFFFFF);
            t.Turns = o.Flag("turns", true);
            var made = new PluginWorldTrail { Trail = t, Grounds = GroundNames(o, false) };
            o.Done();
            return made;
        }

        private void ReadTrailAction(PluginJson o, PluginAction a, bool player)
        {
            a.Kind = PluginDo.Trail;
            a.Subject = o.Known(o.Take("trail"), def.Trails, "the trail");
            a.Flag = o.Flag("show", true);
            ReadWho(o, a, player);
        }

        private void ReadMusic(PluginJson o, PluginAction a, string kind)
        {
            plugin.Asks(PluginTrailRules.Feature, o.At);
            a.Kind = PluginDo.Music;
            if (kind == "music")
            {
                a.Subject = plugin.Track(o.Text(kind, 60));
                if (o.Has("fight")) a.Fight = Enemy(o, "fight");
            }
            else Yes(o, kind);
            if (o.Has("area")) a.To = o.Known(o.Take("area"), def.Areas, "the area");
            a.N = o.Number("fadeMs", PluginTrailRules.MinFade, PluginTrailRules.MaxFade, 2000);
        }

        private PluginNotePicture ReadNotePicture(PluginJson note, string at)
        {
            if (!note.Has("picture")) return null;
            plugin.Asks(PluginPanelRules.PictureFeature, at);
            var o = new PluginJson(note.Take("picture"), at + ", picture");
            var p = new PluginNotePicture { Index = o.Number("index", 0, 4095, 0), Count = o.Number("count", 1, PluginPanelRules.MaxCells, 1) };
            p.Across = o.Number("across", 1, PluginPanelRules.MaxCells, p.Count);
            p.Content = plugin.Sheet(o.Text("sheet", 40), p.Index + p.Count - 1, o.At);
            if (p.Count % p.Across != 0) throw o.Refuse(p.Count + " cells do not fill rows of " + p.Across);
            o.Done();
            return p;
        }
    }

    internal sealed partial class PluginContent
    {
        void PluginWorldReader.IPlugin.Asks(string feature, string at) { Needs(feature, at); ClientFeatures.Add(feature); }
        string PluginWorldReader.IPlugin.Sheet(string name, int lastPicture, string at) { return ((PluginEffectReader.IContent)this).Sheet(name, lastPicture, at); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
