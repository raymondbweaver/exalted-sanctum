using System;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginWorldReader
    {
        private const float MaxOffset = 40f;

        internal partial interface IPlugin
        {
            void Needs(string feature, string at);
            bool Walkable(string ground);
        }

        private void Third(string at) { plugin.Needs(PluginWorldDef.ThirdFeature, at); }

        private PluginFootprint ReadFootprint(JToken v, string at)
        {
            Third(at);
            var o = new PluginJson(v, at);
            var f = new PluginFootprint { Shape = new PluginStamp() };
            ReadShape(o, f.Shape);
            f.Shape.State = new PluginTileState { Ground = plugin.Full(o.Text("ground", 100), true, at, "it has the ground") };
            if (!plugin.Walkable(f.Shape.State.Ground)) throw o.Refuse("nobody can walk on \"" + f.Shape.State.Ground + "\", so no enemy can carry it");
            f.On = Enemy(o, "on");
            if (o.Has("occupied"))
            {
                string what = o.Text("occupied", 10);
                if (what != "skip" && what != "defer") throw o.Refuse("occupied is skip or defer");
                f.Occupied = what == "skip" ? PluginOccupied.Skip : PluginOccupied.Defer;
                f.Shape.Margin = ReadMargin(o);
            }
            else if (o.Has("margin")) throw o.Refuse("margin belongs to occupied");
            o.Done();
            return f;
        }

        private void ReadCarry(PluginJson o, PluginAction a, string kind)
        {
            Third(o.At);
            a.Kind = kind == "carry" ? PluginDo.Carry : PluginDo.PutDown;
            a.Subject = o.Known(o.Take(kind), def.Footprints, "the footprint");
        }

        private void ReadWarned(PluginRule r, PluginJson o)
        {
            Third(o.At);
            r.When = PluginEvent.Warned;
            r.Subject = Enemy(o, "of") + "|" + o.Text("warned", 40);
        }

        private void ReadStampPoint(PluginJson p, PluginAction a, PluginRule rule)
        {
            if (p.Has("warned"))
            {
                Third(p.At);
                Yes(p, "warned");
                if (rule.When != PluginEvent.Warned) throw p.Refuse("the rule does not hear of a warning (when: warned)");
                a.Warned = true;
                return;
            }
            a.Saved = p.Text("saved", 32);
            a.SavedBy = Enemy(p, "of");
            if (!p.Has("forward") && !p.Has("side")) return;
            Third(p.At);
            if (p.Has("forward")) a.Forward = p.Real(p.Take("forward"), -MaxOffset, MaxOffset, "forward");
            if (p.Has("side")) a.Side = p.Real(p.Take("side"), -MaxOffset, MaxOffset, "side");
        }

        private void ReadOffer(PluginJson w, PluginBoard b)
        {
            if (!w.Has("offerIf") && !w.Has("offerWaits")) return;
            Third(w.At);
            if (b.PriorityMs == 0) throw w.Refuse("with a priorityMs of 0 it is offered to nobody");
            b.OfferWaits = w.Flag("offerWaits", false);
            if (w.Has("offerIf")) b.OfferIf = ReadConditions(new PluginJson(new JObject { { "if", w.Take("offerIf") } }, w.At + ", offerIf"), true);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
