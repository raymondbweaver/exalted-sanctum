using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExaltedSanctum.Protocol
{
    public static class ProcRule
    {
        public static Dictionary<string, HashSet<string>> Families { get; } = new Dictionary<string, HashSet<string>>
        {
            { "OnPlayerShootActivate", new HashSet<string> { "BulletCreate", "Heal", "Magic", "StatBoostSelf", "ConditionEffectSelf", "PoisonGrenade",
                "ObjectToss", "FillMeter", "LethalStrike",
                "Lightning", "DamageMultAura", "SpawnCreep",
                "GenericActivate",
                "Pet" } },
            { "OnEnemyHitActivate", new HashSet<string> { "BulletCreate", "Heal", "Magic", "StatBoostSelf", "ConditionEffectSelf", "PoisonGrenade",
                "ApplyCondition", "FillMeter", "GenericActivate",
                "BulletNova", "SpawnCreep",
                "ObjectToss" } },
            { "OnPlayerHealActivate", new HashSet<string> { "FillMeter" } },
            { "OnConditionEndActivate", new HashSet<string> { "LethalStrike", "StatBoostSelf" } },
            { "OnDetonateHexActivate", new HashSet<string> { "ApplyCondition", "StatBoostSelf", "DamageMultAura", "ConditionEffectAura",
                "PoisonGrenade", "BulletCreate", "BulletNova", "SpawnCreep" } },
            { "OnPlayerHitActivate", new HashSet<string> { "BulletCreate", "Heal", "Magic", "StatBoostSelf", "ConditionEffectSelf", "PoisonGrenade",
                "GenericActivate", "Decoy", "SpawnCreep", "ObjectToss", "EffectBlast", "DamageMultAura", "StatBoostAura", "Lightning", "RaiseDead",
                "FillMeter", "Pet" } },
            { "OnPlayerAbilityActivate", new HashSet<string> { "BulletCreate", "Heal", "Magic", "StatBoostSelf", "ConditionEffectSelf", "PoisonGrenade",
                "GenericActivate", "Decoy", "SpawnCreep", "SelfTransform", "ObjectToss", "EffectBlast", "DamageMultAura", "StatBoostAura", "Lightning",
                "RaiseDead", "DamageNova", "HealNova", "FillMeter", "Sneak", "VampireBlast", "Pet", "Trap" } },
            { "OnSwitchAbilityActivate", new HashSet<string> { "BulletCreate", "Heal", "Magic", "StatBoostSelf", "ConditionEffectSelf", "PoisonGrenade",
                "GenericActivate", "Decoy", "SpawnCreep", "SelfTransform", "ObjectToss", "EffectBlast", "DamageMultAura", "StatBoostAura", "Lightning",
                "RaiseDead", "BoostRange", "ClearConditionEffectAura", "VampireBlast", "LethalStrike" } },
        };

        public static HashSet<string> Conditions { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Dead", "Quiet", "Weak",
            "Slowed", "Sick", "Dazed", "Stunned", "Blind", "Hallucinating", "Drunk", "Confused", "StunImmune", "Invisible", "Paralyzed", "Speedy",
            "Bleeding", "ArmorBrokenImmune", "Healing", "Damaging", "Berserk", "InCombat", "Stasis", "StasisImmune", "Invincible", "Invulnerable",
            "Armored", "ArmorBroken", "Hexed", "Unstable", "Darkness", "SlowedImmune", "DazedImmune", "ParalyzedImmune", "Petrified",
            "PetrifiedImmune", "Curse", "CurseImmune", "Silenced", "Exposed", "Energized", "Inspired", "Drought", "LethalStrike",
            "HPBoost", "MPBoost", "AttBoost", "DefBoost", "SpdBoost", "VitBoost", "WisBoost", "DexBoost",
            "HPDebuff", "MPDebuff", "AttDebuff", "DefDebuff", "SpdDebuff", "VitDebuff", "WisDebuff", "DexDebuff",
            "Petrify", "PetrifyImmune", "SlowImmune", "ParalyzeImmune", "ArmorBreakImmune", "Cursed" };

        private static readonly string[] stateStats = { "MAXHP", "MAXMP", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };
        private static readonly string[] stateNames = { "HP", "MP", "ATT", "DEF", "SPD", "VIT", "WIS", "DEX" };

        public static bool IsCondition(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Contains(",")) return false;
            return Conditions.Contains(name.Replace(" ", "").Trim());
        }

        public static bool StatState(string name, out string stat, out bool boost)
        {
            stat = null; boost = false;
            var words = (name ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length != 2) return false;
            int i = Array.IndexOf(stateNames, words[0].ToUpperInvariant());
            if (i < 0) return false;
            if (words[1].Equals("Boost", StringComparison.OrdinalIgnoreCase)) boost = true;
            else if (!words[1].Equals("Debuff", StringComparison.OrdinalIgnoreCase)) return false;
            stat = stateStats[i];
            return true;
        }

        public static bool IsStat(string stat)
        {
            int id;
            stat = (stat ?? "").Trim();
            return Array.IndexOf(stateStats, stat.ToUpperInvariant()) >= 0 || (int.TryParse(stat, out id) && id >= 0);
        }

        public static bool Runs(string family, string name, Func<string, string> attr, bool ownProjectile = false)
        {
            var inv = CultureInfo.InvariantCulture;
            Func<string, string> s = a => attr(a) != null ? attr(a).Trim() : null;
            Func<string, float, float> f = (a, fallback) =>
            {
                float v;
                return s(a) != null && float.TryParse(s(a), NumberStyles.Float, inv, out v) ? v : fallback;
            };
            Func<string, bool> has = a => s(a) != null;
            Func<string, bool> number = a =>
            {
                int v;
                string text = (s(a) ?? "").ToLowerInvariant();
                return (ushort)(text.StartsWith("0x") && int.TryParse(text.Substring(2), NumberStyles.HexNumber, inv, out v) ? v
                    : int.TryParse(text, NumberStyles.Integer, inv, out v) ? v : 0) != 0;
            };
            Func<string, bool> condition = a => IsCondition(s(a));

            HashSet<string> known;
            if (!Families.TryGetValue(family, out known) || !known.Contains(name)) return false;
            string stat; bool boost;
            if ((s("requiredConditions") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Any(c => !IsCondition(c) && !StatState(c, out stat, out boost))) return false;
            bool meter = has("idMeter") || has("meterCost") || has("minimumMeter");
            if (meter && family != "OnSwitchAbilityActivate" && family != "OnPlayerAbilityActivate" && family != "OnPlayerShootActivate" && family != "OnPlayerHitActivate"
                && name != "FillMeter" && name != "VampireBlast") return false;
            if (family == "OnConditionEndActivate" && !condition("requiredCondition")) return false;
            switch (name)
            {
                case "FillMeter": return f("amountWorn", 0) >= 1;
                case "VampireBlast": return has("totalDamage") && TotalDamage(s("totalDamage")) > 0 && f("radius", 0) > 0;
                case "Sneak": return f("duration", 0) * 1000 >= 1 && (FirstCondition(s("effect")) || FirstCondition(s("condEffect")) || condition("conditionEffect"));
                case "LethalStrike": return f("duration", 0) * 1000 >= 1;
                case "ConditionEffectSelf": return condition("effect");
                case "GenericActivate": return condition("effect") || (!has("effect") && f("hpCost", 0) != 0);
                case "StatBoostSelf": return IsStat(s("stat"));
                case "BulletCreate": return number("type") || (!has("type") && ownProjectile);
                case "BulletNova": return number("type");
                case "SpawnCreep":
                case "Pet":
                case "ObjectToss": return has("objectId");
                case "SelfTransform": return number("skin");
                case "EffectBlast":
                    {
                        var conds = (s("condEffect") ?? s("effect") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        float radius = f("radius", 0) > 0 ? f("radius", 0) : f("range", 0);
                        return conds.Length > 0 && conds.All(c => IsCondition(c.Trim())) && radius > 0;
                    }
                case "DamageMultAura": return f("mult", 1) > 0 && f("duration", 0) * 1000 >= 1;
                case "StatBoostAura": return IsStat(s("stat")) && f("range", 0) > 0;
                case "Lightning": return f("totalDamage", 0) >= 1 && f("maxTargets", 0) >= 1;
                case "RaiseDead": return has("undeadId");
                case "Decoy": return s("creep") != "true" || has("objectId");
                case "DamageNova": return Math.Max(f("minDamage", 0), f("maxDamage", 0)) >= 1;
                case "HealNova": return f("damage", 0) >= 1;
                case "ApplyCondition": return s("effect") == "Hex" || condition("effect");
                case "ConditionEffectAura": return condition("effect") && f("range", 0) > 0;
                case "BoostRange": return f("duration", 0) * 1000 >= 1;
                case "Trap": return f("radius", 0) > 0;
            }
            return true;
        }

        private static bool FirstCondition(string text) { return text != null && IsCondition(text.Split(',')[0]); }

        private static int TotalDamage(string text)
        {
            int v;
            if (text.StartsWith("0x")) return int.TryParse(text.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : 0;
            return int.TryParse(text, out v) ? v : 0;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
