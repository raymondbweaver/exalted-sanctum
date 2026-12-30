using System.Linq;
using ExaltedSanctum.Protocol;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginContent
    {
        PluginLook PluginWorldReader.IPlugin.Look(PluginJson o)
        {
            Needs(PluginLookRules.Feature, o.At);
            ClientFeatures.Add(PluginLookRules.Feature);
            var name = o.Take("kind");
            var kind = name != null && name.Type == JTokenType.String ? PluginLookRules.Find((string)name) : null;
            if (kind == null) throw o.Refuse("\"" + name + "\" is not a kind of look (" + string.Join(", ", PluginLookRules.Kinds.Select(k => k.Name)) + ")");
            string at = o.At + ", " + kind.Name, sheet = null;
            var look = new PluginLook(kind);
            for (int i = 0; i < kind.Params.Length; i++)
            {
                var p = kind.Params[i];
                var v = o.Take(p.Name);
                if (v == null) { if (p.Required) throw Refuse(at + ": it has no " + p.Name); continue; }
                if (!p.IsText) { look.Numbers[i] = PluginEffectReader.Value(v, p, at); continue; }
                if (v.Type != JTokenType.String) throw Refuse(at + ": " + p.Name + " is not a text");
                sheet = (string)v;
            }
            if (sheet != null) look.Content = ((PluginEffectReader.IContent)this).Sheet(sheet, (int)look["index"] + (int)look["frames"] - 1, at);
            string wrong = look.WrongParams();
            if (wrong != null) throw Refuse(at + ": " + wrong);
            return look;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
