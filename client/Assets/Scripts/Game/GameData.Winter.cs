using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameData
    {
        public sealed class WinterLook
        {
            public ObjectInfo Look;
            public bool Name, Picture, Animation, Alt, Styles;
        }

        public Dictionary<int, WinterLook> WinterLooks { get; } = new Dictionary<int, WinterLook>();
        public bool Winter { get; private set; }

        private void AddWinterLooks(XElement root)
        {
            if (root == null || root.Name != "WinterLooks") return;
            var looks = root.Elements("WinterLook").ToList();
            var read = new GameData();
            read.AddDocument(new XDocument(new XElement("Objects", looks.Select(l => new XElement("Object", l.Attributes(), l.Elements())))));
            foreach (var l in looks)
            {
                int type;
                ObjectInfo look;
                if (!TryHex((string)l.Attribute("type"), out type) || !read.Objects.TryGetValue(type, out look)) continue;
                WinterLooks[type] = new WinterLook
                {
                    Look = look,
                    Name = l.Element("DisplayId") != null,
                    Picture = l.Element("Texture") != null || l.Element("AnimatedTexture") != null || l.Element("RandomTexture") != null,
                    Animation = l.Element("Animation") != null,
                    Alt = l.Element("AltTexture") != null,
                    Styles = l.Element("Presentation") != null
                };
            }
        }

        public void SetWinter(bool on)
        {
            if (on == Winter) return;
            Winter = on;
            foreach (var kv in WinterLooks)
            {
                ObjectInfo o;
                if (!Objects.TryGetValue(kv.Key, out o)) continue;
                var w = kv.Value;
                if (w.Name) Swap(ref o.DisplayId, ref w.Look.DisplayId);
                if (w.Picture) { Swap(ref o.Texture, ref w.Look.Texture); Swap(ref o.Textures, ref w.Look.Textures); }
                if (w.Animation) { Swap(ref o.Animations, ref w.Look.Animations); Swap(ref o.NamedAnimations, ref w.Look.NamedAnimations); }
                if (w.Alt) { Swap(ref o.AltTextures, ref w.Look.AltTextures); Swap(ref o.AltEffects, ref w.Look.AltEffects); }
                if (w.Styles) Swap(ref o.Styles, ref w.Look.Styles);
            }
        }

        private static void Swap<T>(ref T a, ref T b) { T t = a; a = b; b = t; }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
