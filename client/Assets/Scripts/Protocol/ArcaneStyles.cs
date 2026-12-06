using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class ArcaneStyles
    {
        public const int Price = 200;

        public sealed class Style
        {
            public int Id;
            public string Name = "", Category = "";
            public string IconFile = "";
            public int IconIndex;
            public float[] InnerGlow, Pulse, Holo;
            public float PulseSpeed = 1f, HoloFrequency = 0.7f, HoloSpeed = 10f;
            public string Sheet = "";
            public bool Scroller;
            public float ScrollSpeedX, ScrollSpeedY, ScrollIntensity;
            public int Frames;
            public float Framerate = 6f, FlipScale = 1f, OffsetX, OffsetY;
            public float[] FlipTint = { 1f, 1f, 1f, 1f };
            public int Price = ArcaneStyles.Price;
            public bool Drawable { get { return Sheet == "" || (Scroller ? ScrollerSheetKnown : Frames > 0); } }
            public bool Offered = true;
            internal bool ScrollerSheetKnown;
        }

        public static readonly string[] Categories = { "All", "Pulse", "Inner Glow", "Pulse and Glow", "Hologram", "Flipbook", "Scroller" };

        public readonly List<Style> All = new List<Style>();
        private readonly Dictionary<int, Style> byId = new Dictionary<int, Style>();
        private readonly Dictionary<string, Style> byName = new Dictionary<string, Style>();
        private readonly Dictionary<string, int> flipbookFrames = new Dictionary<string, int>();
        private readonly HashSet<string> scrollerSheets = new HashSet<string>();
        private readonly Dictionary<string, int> prices = new Dictionary<string, int>();
        private readonly HashSet<string> offerCategories = new HashSet<string>(), offerKinds = new HashSet<string>();
        private static readonly string[] Strengths = { "High ", "Medium ", "Mid ", "Low " };

        public Style Find(int id)
        {
            Style s;
            return byId.TryGetValue(id, out s) ? s : null;
        }

        public Style Named(string name)
        {
            Style s;
            return name != null && byName.TryGetValue(name, out s) ? s : null;
        }

        public void Add(XElement root)
        {
            if (root == null || root.Name != "ArcaneStyles") return;
            foreach (var e in root.Elements("FlipbookSheet"))
                flipbookFrames[(string)e.Attribute("id") ?? ""] = (int?)e.Attribute("frames") ?? 0;
            foreach (var e in root.Elements("ScrollerSheet")) scrollerSheets.Add((string)e.Attribute("id") ?? "");
            foreach (var e in root.Elements("Price"))
            {
                int gold;
                if (int.TryParse(e.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out gold)) prices[(string)e.Attribute("category") ?? ""] = gold;
            }
            foreach (var e in root.Elements("Offer"))
            {
                if (e.Attribute("category") != null) offerCategories.Add((string)e.Attribute("category"));
                if (e.Attribute("kind") != null) offerKinds.Add((string)e.Attribute("kind"));
            }
            foreach (var e in root.Elements("Style"))
            {
                int id;
                if (!Hex((string)e.Attribute("type"), out id)) continue;
                var s = new Style { Id = id, Name = (string)e.Attribute("id") ?? "", Category = (string)e.Attribute("category") ?? "" };
                var tex = e.Element("Texture");
                if (tex != null) { s.IconFile = (string)tex.Element("File") ?? ""; Hex((string)tex.Element("Index"), out s.IconIndex); }
                s.InnerGlow = Colour(e.Element("InnerGlow"));
                s.Pulse = Colour(e.Element("Pulse"));
                s.Holo = Colour(e.Element("Hologram"));
                if (e.Element("Pulse") != null) s.PulseSpeed = Number(e.Element("Pulse"), "speed", 1f);
                if (e.Element("Hologram") != null)
                {
                    s.HoloSpeed = Number(e.Element("Hologram"), "speed", 1f) * 10f;
                    s.HoloFrequency = Number(e.Element("Hologram"), "freq", 0.7f);
                }
                var scroll = e.Element("Scroller");
                if (scroll != null)
                {
                    s.Sheet = scroll.Value.Trim();
                    s.Scroller = true;
                    s.ScrollSpeedX = Number(scroll, "speedX", 0f);
                    s.ScrollSpeedY = -Number(scroll, "speedY", 0f);
                    s.ScrollIntensity = Number(scroll, "intensity", 1f);
                }
                var flip = e.Element("Flipbook");
                if (flip != null)
                {
                    s.Sheet = flip.Value.Trim();
                    s.Framerate = Number(flip, "framerate", 6f);
                    s.FlipScale = Math.Min(10f, Math.Max(1f, Number(flip, "scale", 1f)));
                    s.OffsetX = Number(flip, "offsetX", 0f);
                    s.OffsetY = -Number(flip, "offsetY", 0f);
                    var tint = Colour(flip, "color") ?? new[] { 1f, 1f, 1f };
                    s.FlipTint = new[] { tint[0], tint[1], tint[2], Number(flip, "intensity", 1f) };
                }
                int price;
                if (prices.TryGetValue(s.Category, out price)) s.Price = price;
                s.Offered = offerCategories.Count + offerKinds.Count == 0 || offerCategories.Contains(s.Category) || offerKinds.Contains(Kind(s.Name));
                if (s.Scroller) s.ScrollerSheetKnown = scrollerSheets.Contains(s.Sheet);
                else if (s.Sheet != "") flipbookFrames.TryGetValue(s.Sheet, out s.Frames);
                if (byId.ContainsKey(id)) All.Remove(byId[id]);
                byId[id] = s;
                byName[s.Name] = s;
                All.Add(s);
            }
        }

        public static string Kind(string name)
        {
            string n = name ?? "";
            foreach (var w in Strengths) if (n.StartsWith(w, StringComparison.Ordinal)) { n = n.Substring(w.Length); break; }
            return n.EndsWith(" Style", StringComparison.Ordinal) ? n.Substring(0, n.Length - " Style".Length) : n;
        }

        private static float[] Colour(XElement e)
        {
            int rgb;
            if (e == null || !int.TryParse(e.Value.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb)) return null;
            return new[] { ((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, Number(e, "intensity", 1f) };
        }

        private static float[] Colour(XElement e, string name)
        {
            int rgb;
            var a = e.Attribute(name);
            if (a == null || !int.TryParse(a.Value.Trim(), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb)) return null;
            return new[] { ((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f };
        }

        private static float Number(XElement e, string name, float otherwise)
        {
            float v;
            var a = e.Attribute(name);
            return a != null && float.TryParse(a.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : otherwise;
        }

        private static bool Hex(string s, out int v)
        {
            v = 0;
            if (string.IsNullOrEmpty(s)) return false;
            s = s.Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) s = s.Substring(2);
            return int.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
