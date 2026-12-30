using System;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    internal sealed partial class PluginContent
    {
        private void CheckWalking(Def d)
        {
            string at = d.Element.Annotation<string>();
            if (d.Element.Element("Slip") != null)
            {
                Needs(GroundSlip.Feature, at + ", Slip");
                ClientFeatures.Add(GroundSlip.Feature);
            }
            InRange(d.Element, "Slip", GroundSlip.MinMs, GroundSlip.MaxMs, at);
            InRange(d.Element, "Speed", GroundSlip.MinSpeed, GroundSlip.MaxSpeed, at);
            var anim = d.Element.Element("Animate");
            if (d.Element.Element("Push") == null || anim == null) return;
            foreach (var name in new[] { "dx", "dy" })
                if (anim.Attribute(name) != null) InRange(anim.Attribute(name).Value, "Push's " + name, -GroundSlip.MaxPush, GroundSlip.MaxPush, at);
        }

        private static void InRange(XElement ground, string name, float min, float max, string at)
        {
            var all = ground.Elements(name).ToList();
            if (all.Count > 1) throw Refuse(at + ": " + name + " is there twice");
            if (all.Count == 1) InRange(all[0].Value, name, min, max, at);
        }

        private static void InRange(string text, string name, float min, float max, string at)
        {
            float v;
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out v) || !(v >= min && v <= max))
                throw Refuse(at + ": " + name + " is \"" + text + "\"; it goes from " + min.ToString(CultureInfo.InvariantCulture) + " to " + max.ToString(CultureInfo.InvariantCulture));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
