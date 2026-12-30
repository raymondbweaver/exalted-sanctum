using System.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginWorldReader
    {
        private int lookCount;

        private void ReadLooks(PluginJson o)
        {
            def.Looks = o.Named("looks", PluginLookRules.MaxLooks, ReadLook);
            string wrong = PluginLook.TooMany(def.Looks.Values.Select(l => l.Look).ToList());
            if (wrong != null) throw o.Refuse(wrong);
        }

        private PluginWorldLook ReadLook(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var look = plugin.Look(o);
            var made = new PluginWorldLook { Look = look };
            look.Id = ++lookCount;
            look.Shown = o.Flag("start", true);
            if (look.IsLight)
            {
                var spot = Spot(o, "at");
                look.X0 = look.X1 = (int)spot.X; look.Y0 = look.Y1 = (int)spot.Y;
            }
            else
            {
                var area = o.Has("area") ? AreaOf(o) : new PluginArea { X1 = PluginLookRules.MaxCoordinate, Y1 = PluginLookRules.MaxCoordinate };
                if (!o.Has("area") && look["soft"] > 0) throw o.Refuse("soft edges need an area");
                look.X0 = area.X0; look.Y0 = area.Y0; look.X1 = area.X1; look.Y1 = area.Y1;
            }
            if (look.Kind.Id == PluginLookRules.Floor) made.Ground = plugin.Full(o.Text("ground", 100), true, at, "it lies on");
            if (look.Kind.Id == PluginLookRules.Wall)
            {
                made.Object = plugin.Full(o.Text("object", 100), false, at, "it lies on");
                string kind = (string)plugin.ObjectOf(made.Object).Element("Class");
                if (kind != "Wall" && kind != "DoubleWall") throw o.Refuse("\"" + made.Object + "\" is a " + kind + "; a wall's material lies on a Wall or DoubleWall");
            }
            o.Done();
            return made;
        }

        private PluginArea AreaOf(PluginJson o)
        {
            var v = o.Take("area");
            return v.Type == JTokenType.String ? def.Areas[o.Known(v, def.Areas, "the area")] : ReadArea(v, o.At + ", area");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
