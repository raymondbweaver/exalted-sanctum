using System;
using System.Collections.Generic;
using System.Globalization;
using System.Xml.Linq;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameData
    {
        private static int OwnDrawSize(XElement size)
        {
            if (size == null || string.IsNullOrEmpty(size.Value.Trim())) return NoDrawSize;
            int s = (int)ReadFloat(size, 100f);
            return s > 0 ? s : 100;
        }

        private static int ShooterDrawSize(XElement size)
        {
            if (size == null || string.IsNullOrEmpty(size.Value.Trim())) return 100;
            return (int)ReadFloat(size, 100f);
        }

        internal static readonly HashSet<string> CoverNamed = new HashSet<string>();

        private static ProjectileInfo ReadProjectile(XElement e, int sequence)
        {
            int bulletType;
            if (!TryHex((string)e.Attribute("id"), out bulletType)) bulletType = sequence;
            var p = new ProjectileInfo
            {
                BulletType = bulletType,
                ObjectId = (string)e.Element("ObjectId") ?? "",
                Speed = (int)ReadFloat(e.Element("Speed"), 100f),
                LifetimeMS = (int)ReadFloat(e.Element("LifetimeMS"), 1000f),
                SizePercent = ReadFloat(e.Element("Size"), 100f),
                DrawSize = OwnDrawSize(e.Element("Size")),
                Wavy = e.Element("Wavy") != null,
                Parametric = e.Element("Parametric") != null,
                Boomerang = e.Element("Boomerang") != null,
                MultiHit = e.Element("MultiHit") != null,
                ProtectFromSink = e.Element("ProtectFromSink") != null,
                ArmorPiercing = e.Element("ArmorPiercing") != null,
                PassesCover = e.Element("PassesCover") != null,
                Amplitude = ReadFloat(e.Element("Amplitude"), 0f),
                Frequency = ReadFloat(e.Element("Frequency"), 1f),
                Magnitude = ReadFloat(e.Element("Magnitude"), 3f),
                Shots = (int)ReadFloat(e.Element("Shots"), 1f),
                ArcGapDegrees = ReadFloat(e.Element("ArcGap"), 14f)
            };
            var profile = e.Element("ShotProfile");
            if (profile != null)
            {
                p.Cover = (string)profile.Attribute("cover") ?? "normal";
                p.OverVoid = (string)profile.Attribute("ground") == "none";
                p.CoverOnly = new HashSet<string>();
                foreach (var g in profile.Elements("GroundId")) (p.SeenOver ?? (p.SeenOver = new HashSet<string>())).Add(g.Value);
                foreach (var o in profile.Elements("ObjectId")) { p.CoverOnly.Add(o.Value); lock (CoverNamed) CoverNamed.Add(o.Value); }
            }
            p.FaceDir = e.Element("FaceDir") != null;
            p.Acceleration = ReadFloat(e.Element("Acceleration"), 0f);
            p.AccelerationDelay = ReadFloat(e.Element("AccelerationDelay"), 0f);
            p.SpeedClamp = ReadFloat(e.Element("SpeedClamp"), 0f);
            p.CollisionMult = ReadFloat(e.Element("CollisionMult"), 1f);
            p.CurrentHealthDamage = ReadFloat(e.Element("CurrentHealthDamage"), 0f);
            p.MaxHealthDamage = ReadFloat(e.Element("MaxHealthDamage"), 0f);
            var mult = e.Element("DamageMultiplier");
            if (mult != null)
            {
                p.VulnerableMult = ReadFloatAttr(mult, "mult", 1f);
                p.VulnerableSeconds = ReadFloatAttr(mult, "duration", 0f);
            }
            if (e.Element("LeechLife") != null) p.LeechLife = ReadFloatAttr(e.Element("LeechLife"), "perc", 0f);
            p.LaserDistance = ReadFloat(e.Element("Laser"), 0f);
            int glow;
            var glowText = (string)e.Element("GlowColor");
            if (glowText != null && int.TryParse(glowText.Trim().Replace("0x", "").Replace("0X", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out glow))
                p.GlowColor = glow;
            p.Path =ExaltedSanctum.Protocol.ProjectilePath.Read(name => (string)e.Element(name));
            var trail = e.Element("ParticleTrail");
            if (trail != null)
            {
                p.Trail = true;
                int rgb;
                var attr = (string)trail.Attribute("color");
                if ((TryHex(trail.Value, out rgb) || (attr != null && int.TryParse(attr.Trim().Replace("0x", ""), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb))) && rgb != 0)
                    p.TrailColor = Rgb(rgb);
                p.TrailLifetimeMS = (int)ReadFloatAttr(trail, "lifetimeMS", 600f);
                p.TrailIntensity = ReadFloatAttr(trail, "intensity", -1f);
            }
            foreach (var c in e.Elements("ConditionEffect")) p.Effects.Add(new KeyValuePair<string, float>(c.Value.Trim(), ReadFloatAttr(c, "duration", 0f)));
            if (e.Element("Damage") != null) p.MinDamage = p.MaxDamage = (int)ReadFloat(e.Element("Damage"), 0f);
            else { p.MinDamage = (int)ReadFloat(e.Element("MinDamage"), 0f); p.MaxDamage = (int)ReadFloat(e.Element("MaxDamage"), 0f); }
            return p;
        }

        private static TextureRef ReadRef(XElement e)
        {
            int index;
            if (!TryHex((string)e.Element("Index"), out index)) index = 0;
            return new TextureRef { Sheet = (string)e.Element("File"), Index = index };
        }

        private static IEnumerable<TextureRef> RandomTextures(XElement e)
        {
            var list = e.Element("RandomTexture");
            if (list == null) yield break;
            foreach (var t in list.Elements())
            {
                if (t.Name.LocalName != "Texture" && t.Name.LocalName != "AnimatedTexture") continue;
                var r = ReadRef(t);
                r.Animated = t.Name.LocalName == "AnimatedTexture";
                yield return r;
            }
        }

        private static TextureRef ReadTexture(XElement e)
        {
            var random = e.Element("RandomTexture");
            var tex = e.Element("Texture") ?? e.Element("AnimatedTexture") ?? (random != null ? random.Element("Texture") ?? random.Element("AnimatedTexture") : null);
            if (tex == null) return new TextureRef();
            int index;
            if (!TryHex((string)tex.Element("Index"), out index)) index = 0;
            return new TextureRef { Sheet = (string)tex.Element("File"), Index = index, Animated = tex.Name.LocalName == "AnimatedTexture" };
        }

        public static int StyleHash(string id)
        {
            uint h = 2166136261;
            foreach (var b in System.Text.Encoding.UTF8.GetBytes(id ?? ""))
            {
                h ^= b;
                h *= 16777619;
            }
            return (int)h;
        }

        private static void ReadOffset(XElement e, out float x, out float y)
        {
            x = y = 0f;
            var offset = ((string)e.Element("PosOffset") ?? "").Split(',');
            if (offset.Length > 0) float.TryParse(offset[0], NumberStyles.Float, CultureInfo.InvariantCulture, out x);
            if (offset.Length > 1) float.TryParse(offset[1], NumberStyles.Float, CultureInfo.InvariantCulture, out y);
        }

        private static void ApplyHelper(ObjectInfo info, XElement helper)
        {
            info.HelperTitle = ((string)helper.Attribute("title") ?? "").Trim();
            info.HelperText = ((string)helper ?? "").Trim();
            info.HelperRadius = ReadFloatAttr(helper, "radius", 0f);
        }

        private static float ReadFloatAttr(XElement e, string name, float fallback)
        {
            float v;
            return e.Attribute(name) != null && float.TryParse((string)e.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private static EffectParams ReadEffect(XElement e)
        {
            var d = new EffectParams();
            return new EffectParams
            {
                Particle = (string)e.Attribute("particle") ?? "", Cooldown = ReadFloatAttr(e, "cooldown", 0f),
                Rate = ReadFloatAttr(e, "rate", d.Rate), Life = ReadFloatAttr(e, "life", d.Life), LifeVariance = ReadFloatAttr(e, "lifeVariance", 0f),
                Speed = ReadFloatAttr(e, "speed", 0f), SpeedVariance = ReadFloatAttr(e, "speedVariance", d.SpeedVariance),
                Rise = ReadFloatAttr(e, "rise", d.Rise), RiseVariance = ReadFloatAttr(e, "riseVariance", 0f), RiseAcc = ReadFloatAttr(e, "riseAcc", 0f),
                Size = ReadFloatAttr(e, "size", d.Size), Growth = ReadFloatAttr(e, "growth", 0f),
                RangeX = ReadFloatAttr(e, "rangeX", 0f), RangeY = ReadFloatAttr(e, "rangeY", 0f), RangeZ = ReadFloatAttr(e, "rangeZ", 0f),
                ZOffset = ReadFloatAttr(e, "zOffset", 0f), FadeIn = ReadFloatAttr(e, "fadeIn", -1f), FadeOut = ReadFloatAttr(e, "fadeOut", -1f),
                Attached = (string)e.Attribute("attached") == "true",
                BitmapFile = (string)e.Attribute("bitmapFile") ?? "", BitmapIndex = (int)ReadFloatAttr(e, "bitmapIndex", 0f),
                HasRate = e.Attribute("rate") != null,
                MinRadius = ReadFloatAttr(e, "minRadius", 0f), MaxRadius = ReadFloatAttr(e, "maxRadius", d.MaxRadius), Amount = ReadFloatAttr(e, "amount", d.Amount),
                Color2 = e.Attribute("color2") != null ? Convert.ToInt32((string)e.Attribute("color2"), 16) : -1,
            };
        }

        private static float ReadFloat(XElement e, float fallback)
        {
            float v;
            return e != null && float.TryParse(e.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        private List<ObjectInfo> playable;

        private static readonly string[] ClassOrder =
        {
            "Wizard", "Priest", "Archer", "Rogue", "Warrior", "Knight", "Necromancer", "Assassin", "Huntress",
            "Paladin", "Ninja", "Mystic", "Sorcerer", "Trickster", "Samurai", "Bard", "Summoner", "Kensei", "Druid"
        };
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
