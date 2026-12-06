using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class WeaponMod
    {
        public string Kind = "";
        public int Index = -1;
        public string Object = "";
        public int From;
        public float Mult = 1f;
    }

    public static class EnchantWeapon
    {
        public static List<WeaponMod> Mods(EnchantTable table, int rarity, int[] codes)
        {
            var mods = new List<WeaponMod>();
            if (table == null || codes == null) return mods;
            int n = Math.Min(Math.Min(EnchantRules.MaxSlots, rarity), codes.Length);
            for (int k = 0; k < n; k++)
            {
                var d = table.Get(codes[k]);
                if (d == null) continue;
                foreach (var e in d.Effects)
                {
                    var m = ModOf(e);
                    if (m != null) mods.Add(m);
                }
            }
            return mods;
        }

        public static WeaponMod ModOf(EnchantEffect e)
        {
            if (e.Tag == null) return null;
            Func<string, int> attr = a => e.Tag.Attribute(a) != null ? EnchantRules.Int(e.Tag.Attribute(a).Value, -1) : -1;
            float text = EnchantRules.Float(e.Tag.Value, 1f);
            switch (e.Kind)
            {
                case "SubAttack":
                    if (e.Tag.Attribute("subAttackObject") == null) return null;
                    return new WeaponMod
                    {
                        Kind = e.Tag.Name.LocalName == "AddSubAttack" ? "Add" : "Set",
                        Index = Math.Max(0, (int)text),
                        Object = e.Tag.Attribute("subAttackObject").Value,
                        From = Math.Max(0, attr("subAttackIndex"))
                    };
                case "ShotSize": return new WeaponMod { Kind = "Size", Index = attr("projectileId"), Mult = text };
                case "ShotLifetime": return new WeaponMod { Kind = "Life", Index = attr("projectileId"), Mult = text };
            }
            return null;
        }

        public static bool Changes(List<WeaponMod> mods) { return mods != null && mods.Count > 0; }

        public static string Key(List<WeaponMod> mods)
        {
            return string.Join("|", mods.Select(m => m.Kind + ":" + m.Index + ":" + m.Object + ":" + m.From + ":" + m.Mult.ToString(CultureInfo.InvariantCulture)).ToArray());
        }

        public static List<KeyValuePair<string, int>> Offsets(IEnumerable<int> weaponIds, List<WeaponMod> mods, Func<string, IEnumerable<int>> containerIds)
        {
            var list = new List<KeyValuePair<string, int>>();
            int next = weaponIds.DefaultIfEmpty(-1).Max() + 1;
            foreach (var m in mods)
            {
                if ((m.Kind != "Set" && m.Kind != "Add") || list.Any(p => p.Key == m.Object)) continue;
                var ids = containerIds(m.Object);
                if (ids == null) continue;
                list.Add(new KeyValuePair<string, int>(m.Object, next));
                next += ids.DefaultIfEmpty(-1).Max() + 1;
            }
            return list;
        }

        public static XElement Build(XElement weapon, List<WeaponMod> mods, Func<string, XElement> byId)
        {
            if (weapon == null || !Changes(mods)) return null;
            var w = new XElement(weapon);
            var inv = CultureInfo.InvariantCulture;
            Func<XElement, int> pid = p => p.Attribute("id") != null ? EnchantRules.Int(p.Attribute("id").Value, 0) : 0;
            var weaponIds = w.Elements("Projectile").Select(pid).ToList();
            var offsets = Offsets(weaponIds, mods, o => byId(o) == null ? null : byId(o).Elements("Projectile").Select(pid).ToList());
            if (!w.Elements("Subattack").Any() && mods.Any(m => m.Kind == "Set" || m.Kind == "Add"))
                InsertSubattack(w, new XElement("Subattack", new XAttribute("index", 0), new XAttribute("projectileId", 0)));
            foreach (var m in mods)
            {
                if (m.Kind == "Size" || m.Kind == "Life")
                {
                    string tag = m.Kind == "Size" ? "Size" : "LifetimeMS";
                    foreach (var p in w.Elements("Projectile").Where(p => m.Index < 0 || pid(p) == m.Index))
                    {
                        if (tag == "LifetimeMS" && p.Element(tag) == null) continue;
                        float was = p.Element(tag) != null ? EnchantRules.Float(p.Element(tag).Value, 100f)
                            : w.Element("Size") != null ? EnchantRules.Float(w.Element("Size").Value, 100f) : 100f;
                        p.SetElementValue(tag, Math.Round(was * m.Mult).ToString(inv));
                    }
                    continue;
                }
                var c = byId(m.Object);
                int offset = offsets.Where(p => p.Key == m.Object).Select(p => p.Value).DefaultIfEmpty(-1).First();
                var src = c == null ? null : c.Elements("Subattack").FirstOrDefault(s => SubIndex(s) == m.From)
                                             ?? c.Elements("Subattack").ElementAtOrDefault(m.From);
                if (src == null || offset < 0) continue;
                var sub = Resolved(src, c, inv);
                sub.SetAttributeValue("index", m.Index);
                sub.SetAttributeValue("projectileId", offset + (src.Attribute("projectileId") != null ? EnchantRules.Int(src.Attribute("projectileId").Value, 0) : 0));
                foreach (var pe in sub.Elements("ProjectilePattern").Where(pe => pe.Attribute("projectileId") != null))
                    pe.SetAttributeValue("projectileId", offset + EnchantRules.Int(pe.Attribute("projectileId").Value, 0));
                var old = m.Kind == "Set" ? w.Elements("Subattack").FirstOrDefault(s => SubIndex(s) == m.Index) : null;
                if (old != null) old.ReplaceWith(sub);
                else InsertSubattack(w, sub);
                foreach (var p in c.Elements("Projectile"))
                {
                    int id = offset + pid(p);
                    if (w.Elements("Projectile").Any(q => pid(q) == id)) continue;
                    var copy = new XElement(p);
                    copy.SetAttributeValue("id", id);
                    var last = w.Elements("Projectile").LastOrDefault();
                    if (last != null) last.AddAfterSelf(copy); else w.Add(copy);
                }
            }
            return w;
        }

        private static int SubIndex(XElement s) { return s.Attribute("index") != null ? EnchantRules.Int(s.Attribute("index").Value, 0) : 0; }

        private static void InsertSubattack(XElement w, XElement sub)
        {
            var last = w.Elements("Subattack").LastOrDefault() ?? w.Elements("Projectile").LastOrDefault();
            if (last != null) last.AddAfterSelf(sub); else w.Add(sub);
        }

        private static XElement Resolved(XElement src, XElement container, IFormatProvider inv)
        {
            var sub = new XElement(src);
            Action<string, string> fill = (name, fallback) =>
            {
                if (sub.Element(name) == null) sub.Add(new XElement(name, container.Element(name) != null ? container.Element(name).Value : fallback));
            };
            fill("NumProjectiles", "1");
            fill("RateOfFire", "1");
            if (sub.Element("defaultAngle") == null) fill("DefaultAngle", "0");
            fill("BurstCount", "0");
            fill("BurstDelay", "1");
            fill("BurstMinDelay", "0.6");
            fill("PosOffset", "0,0");
            return sub;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
