using System.Collections.Generic;
using System.Globalization;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color StatBonusPurple = new Color32(0xDD, 0x5A, 0xF0, 255), SetOrange = new Color32(0xFF, 0x8F, 0x00, 255),
            SetDimOrange = new Color32(0x68, 0x4E, 0x28, 255), SetDimYellow = new Color32(0x68, 0x68, 0x4C, 255), FootStrip = new Color32(0x22, 0x22, 0x24, 255);
        private static readonly int[] EquipOrder = { 20, 21, 22, 28, 26, 27, 0, 3 };

        internal static string TierBadge(ObjectInfo info) { return info.Tier == 33 ? "HT" : info.Tier >= 0 ? UiNumbers.Prefixed("T", info.Tier) : info.IsST ? "ST" : "UT"; }

        internal static Color TierColor(ObjectInfo info)
        {
            if (info.Tier == 33 || (info.Tier < 0 && info.IsST)) return new Color32(0xFF, 0xA5, 0x00, 255);
            if (info.Tier < 0) return new Color32(0x8A, 0x2B, 0xE2, 255);
            return Color.white;
        }

        private static readonly Color32[] ItemTierColors = { new Color32(0x62, 0x3A, 0x36, 255), new Color32(0xA6, 0x9E, 0x9A, 255), new Color32(0xCF, 0xA5, 0x4F, 255),
            new Color32(0x99, 0x10, 0x4D, 255), new Color32(0x4B, 0x46, 0xC8, 255), new Color32(0xFF, 0x00, 0xB6, 255) };

        internal static Color? ItemTierColor(ObjectInfo info)
        {
            return info != null && info.ItemTier >= 1 && info.ItemTier <= ItemTierColors.Length ? (Color?)ItemTierColors[info.ItemTier - 1] : null;
        }

        private static string BonusName(int stat)
        {
            switch (stat)
            {
                case 0: return "Max HP"; case 3: return "Max MP"; case 20: return "Attack"; case 21: return "Defense"; case 22: return "Speed";
                case 26: return "Vitality"; case 27: return "Wisdom"; case 28: return "Dexterity";
                default: return "stat " + stat;
            }
        }

        private static string RelativeLine(RelativeBoostInfo r)
        {
            string pct = (r.Amount > 0 ? "+" : "") + Number(r.Amount) + "%";
            string of = (r.OfBonus ? "bonus " : "") + BonusName(r.RelativeTo);
            if (r.Stat == r.RelativeTo) return pct + (r.OfBonus ? " of " + of : " " + BonusName(r.Stat));
            return pct + " of " + of + " as " + BonusName(r.Stat);
        }

        private static string Number(float v) { return v.CompareTo(Mathf.Floor(v)) == 0 ? ((int)v).ToString() : v.ToString("0.0", CultureInfo.InvariantCulture); }

        private static int EquipRank(int stat) { int i = System.Array.IndexOf(EquipOrder, stat); return i < 0 ? EquipOrder.Length + stat : i; }

        private static string Seconds(float v) { return Number(v) + (v.CompareTo(1f) == 0 ? " second" : " seconds"); }

        private static Color Against(float mine, float worn, bool hasWorn, bool lowerBetter = false)
        {
            if (!hasWorn) return Same;
            float d = lowerBetter ? worn - mine : mine - worn;
            return d > 0.001f ? Better : d < -0.001f ? Worse : Same;
        }

        private ObjectInfo WornLike(ObjectInfo info, out ItemDataInfo wornData)
        {
            wornData = null;
            var me = host.Me;
            if (me == null || me.Info == null || info.SlotType <= 0 || info.SlotType == 10) return null;
            for (int s = 0; s < 4 && s < me.Info.SlotTypes.Length; s++)
            {
                if (me.Info.SlotTypes[s] != info.SlotType) continue;
                ObjectInfo worn;
                if (!data.Objects.TryGetValue(SlotItem(me, s), out worn)) return null;
                if (me.ItemData != null) wornData = me.ItemData[s];
                return worn;
            }
            return null;
        }

        private static string ActivateLine(ActivateInfo a)
        {
            string effect = a.Text("effect");
            string secs = Seconds(a.Number("duration")), range = Number(a.Number("range")) + " sqrs", radius = Number(a.Number("radius")) + " sqrs";
            switch (a.Kind)
            {
                case "ConditionEffectAura": return "Party Effect: " + (a.Attributes.ContainsKey("range") ? "Within " + range + " " : "") + effect + " for " + secs;
                case "ConditionEffectSelf": return "Self Effect: " + effect + " for " + secs;
                case "StatBoostSelf": return "Effect on Self: " + (a.Number("amount") >= 0 ? "+" : "") + Number(a.Number("amount")) + " " + BonusName(GameData.StatId(a.Text("stat"))) + " for " + secs;
                case "StatBoostAura": return "Party Effect: Within " + range + " increase " + BonusName(GameData.StatId(a.Text("stat"))) + " by " + Number(a.Number("amount")) + " for " + secs;
                case "Heal": return "+" + Number(a.Number("amount")) + " HP";
                case "Magic": return "+" + Number(a.Number("amount")) + " MP";
                case "HealNova":
                    return a.Number("damage") > 0 ? Number(a.Number("damage")) + " damage within " + Number(a.Number("range")) + " squares"
                        : "Party Heal: " + Number(a.Number("amount")) + " HP within " + range;
                case "DamageNova":
                    {
                        float count = Mathf.Max(1f, a.Number("activationCount", 1f)), every = a.Number("time");
                        string dmg = a.Number("minDamage").CompareTo(a.Number("maxDamage")) == 0 ? Number(a.Number("minDamage")) : Number(a.Number("minDamage")) + " - " + Number(a.Number("maxDamage"));
                        return dmg + " damage, explodes " + Number(count) + " times every " + Number(every) + " seconds for " + Number(count * every) + " seconds. Radius: " + Number(a.Number("radius")) + " tiles.";
                    }
                case "EffectBlast":
                    return a.Attributes.ContainsKey("condEffect") || a.Attributes.ContainsKey("effect")
                        ? "Inflicts " + a.Text("condEffect", effect) + " for " + Number(a.Number("condDuration", a.Number("duration"))) + " seconds within " + radius : null;
                case "DazeBlast": return Number(a.Number("totalDamage")) + " damage and Dazed within " + radius;
                case "MagicNova": return "Party Fill: " + Number(a.Number("amount")) + " MP within " + range;
                case "Teleport": return "Teleport to Target";
                case "VampireBlast":
                    return "Skull: " + Number(a.Number("totalDamage")) + " damage within " + radius
                        + (a.Number("heal") > 0 ? ", Steals " + Number(a.Number("heal")) + " HP" : "");
                case "Sneak":
                    return "Sneak: " + a.Text("conditionEffect", "Invisible") + " for " + secs + ". After " + Seconds(a.Number("cancelTime")) + " can be canceled by shooting";
                case "HealthBlast": return "Heal Blast: " + Number(a.Number("totalDamage")) + " HP to " + Number(a.Number("maxTargets")) + " targets";
                case "Trap": return "Trap: " + Number(a.Number("totalDamage")) + " HP within " + radius + ", " + a.Text("condEffect", "Slowed") + " for " + Seconds(a.Number("condDuration", 5f));
                case "DamageMultSelf":
                    return (a.Number("mult", 1f) < 1f ? "Damage Reduction: " : "Vulnerability: ") + "You receive " + Mathf.RoundToInt(a.Number("mult", 1f) * 100f)
                        + "% damage for " + secs;
                case "StasisBlast": return "Stasis on group: " + secs;
                case "Decoy": return "Decoy: " + secs;
                case "Lightning":
                    return "Lightning: " + Number(a.Number("totalDamage")) + " to " + Number(a.Number("maxTargets")) + " targets"
                        + (a.Attributes.ContainsKey("condEffect") ? ", " + a.Text("condEffect") + " for " + Seconds(a.Number("condDuration")) : "");
                case "PoisonGrenade": return "Poison: " + Number(a.Number("totalDamage")) + " damage within " + radius + " over " + secs;
                case "RemoveNegativeConditions":
                case "RemoveNegativeConditionsSelf": return "Removes negative conditions";
                case "ClearConditionEffectSelf": return "Removes " + effect + " from self";
                case "IncrementStat": return "+" + Number(a.Number("amount")) + " " + BonusName(GameData.StatId(a.Text("stat")));
                case "BulletNova": return "Spell: fires a ring of shots at the target";
                case "OpenCrate": return "Opens a crate";
                case "Gold": return "+" + Number(a.Number("amount")) + " Gold";
                case "Fame": return "+" + Number(a.Number("amount")) + " Fame";
                case "Pet": return "Summons a pet";
                case "RenameItem": return "Renames an item";
                case "SelfTransform": return "Transforms for " + secs;
                case "GenericActivate":
                    return effect + (a.Text("target") == "enemy" ? " on enemies within " + range : " on self") + " for " + secs;
                case "SpawnCreep": return "Summons " + a.Text("objectId");
                case "RaiseDead":
                    return "Necromancy: raise " + Number(a.Number("numDead", 1f)) + " " + a.Text("undeadId") + " to fight for you.";
                case "BulletCreate": return "Fires " + Number(a.Number("numShots", 1f)) + (a.Number("numShots", 1f).CompareTo(1f) == 0 ? " shot" : " shots");
                default: return null;
            }
        }

        private static readonly Dictionary<string, int> ConditionNumbers = new Dictionary<string, int>(System.StringComparer.OrdinalIgnoreCase)
        {
            { "Quiet", 2 }, { "Weak", 3 }, { "Slowed", 4 }, { "Sick", 5 }, { "Dazed", 6 }, { "Stunned", 7 }, { "Blind", 8 }, { "Hallucinating", 9 },
            { "Drunk", 10 }, { "Confused", 11 }, { "Paralyzed", 14 }, { "Speedy", 15 }, { "Bleeding", 16 }, { "Healing", 18 }, { "Damaging", 19 },
            { "Berserk", 20 }, { "Invulnerable", 25 }, { "Armored", 26 }, { "ArmorBroken", 27 }, { "Armor Broken", 27 }, { "Hexed", 28 }, { "Unstable", 30 },
            { "Darkness", 31 }, { "Curse", 38 }, { "Silenced", 48 }, { "Exposed", 49 }, { "Energized", 50 }, { "Inspired", 59 }, { "Drought", 61 },
            { "LethalStrike", 62 }, { "Lethal Strike", 62 },
        };

        private Sprite ConditionIcon(string name)
        {
            int n;
            var cells = ConditionNumbers.TryGetValue(name ?? "", out n) ? CombatSystem.StatusIcons[n] : null;
            return cells != null ? sheets.Get(CombatSystem.StatusSheetOf(n), cells[0]) : null;
        }

        private float StatBonus(ActivateInfo a, string key)
        {
            var me = host.Me;
            int stat = GameData.StatId(a.Text("scalingStat"));
            if (me == null || stat < 0 || !a.Attributes.ContainsKey(key)) return 0f;
            float over = Stat(me, (StatsType)stat) - a.Number("statModScalingMin");
            return over > 0f ? a.Number(key) * over : 0f;
        }

        private static string PlusStat(float bonus) { return bonus > 0f ? Tag(StatBonusPurple, " (+" + Number(Mathf.Round(bonus * 10f) / 10f) + ")") : ""; }

        private void AbilityRows(List<TipLine> rows, ActivateInfo a, Color c)
        {
            switch (a.Kind)
            {
                case "ConditionEffectSelf":
                    {
                        float bonus = StatBonus(a, "statModDuration"), dur = a.Number("duration") + bonus;
                        rows.Add(new TipLine(Tag(Label, "Self Effect:"), Color.white));
                        rows.Add(new TipLine(Tag(c, a.Text("effect")) + Tag(Label, " for ") + Tag(c, Number(Mathf.Round(dur * 10f) / 10f)) + PlusStat(bonus)
                            + Tag(c, dur.CompareTo(1f) == 0 ? " second" : " seconds"), Color.white) { Icon = ConditionIcon(a.Text("effect")) });
                        return;
                    }
                case "RaiseDead":
                    rows.Add(new TipLine(Tag(Label, "Necromancy: raise ") + Tag(c, Number(a.Number("numDead", 1f)) + " " + ObjectName(a.Text("undeadId")))
                        + Tag(Label, " to fight for you."), Color.white));
                    SummonShots(rows, a, a.Text("undeadId"), c);
                    return;
                case "SpawnCreep":
                    rows.Add(new TipLine(Tag(Label, "Summons ") + Tag(c, ObjectName(a.Text("objectId"))), Color.white));
                    SummonShots(rows, a, a.Text("objectId"), c);
                    return;
            }
            string act = ActivateLine(a);
            if (act != null) rows.Add(Valued(act, c));
        }

        private void SummonShots(List<TipLine> rows, ActivateInfo a, string summonId, Color c)
        {
            ObjectInfo summon;
            if (!data.ObjectsById.TryGetValue(summonId ?? "", out summon)) return;
            int bonus = Mathf.FloorToInt(StatBonus(a, "statModDamage") + 1e-4f);
            var scaled = new List<int>();
            foreach (var s in a.Text("statModScaleProjs").Split(','))
            {
                int k;
                if (int.TryParse(s.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out k)) scaled.Add(k);
            }
            for (int i = 0; i < summon.Projectiles.Count; i++)
            {
                var shot = summon.Projectiles[i];
                int b = scaled.Count == 0 || scaled.Contains(shot.BulletType) ? bonus : 0;
                int low = Mathf.RoundToInt(shot.MinDamage) + b, high = Mathf.RoundToInt(shot.MaxDamage) + b;
                rows.Add(new TipLine(Tag(Label, "Bullet ") + Tag(c, (i + 1).ToString()) + Tag(Label, ": deals ") + Tag(c, low == high ? low.ToString() : low + "-" + high)
                    + PlusStat(b) + Tag(Label, " damage"), Color.white) { Indent = 8f });
            }
        }

        private static int OurClass(int exalt) { return GameData.OurClass(exalt); }

        private string ProcLine(ProcInfo p)
        {
            int forClass;
            var me = host.Me;
            if (p.Attributes.ContainsKey("class") && me != null && me.Info != null && TryHexType(p.Text("class"), out forClass) && OurClass(forClass) != me.Info.Type)
                return null;
            string secs = Number(p.Number("duration")) + " secs";
            string what = ActivateLine(p) ?? p.Kind;
            if (p.Kind == "StatBoostSelf")
                what = (p.Number("amount") >= 0 ? "+" : "") + Number(p.Number("amount")) + " " + BonusName(GameData.StatId(p.Text("stat"))) + " for " + secs;
            else if (p.Kind == "ConditionEffectSelf")
                what = p.Text("effect") + " for " + secs;
            else if (p.Kind == "FillMeter")
                what = "+" + Number(p.Number("amountWorn")) + " meter";
            else if (p.Kind == "LethalStrike")
                what = "Lethal Strike: your weapon deals " + Number(p.Number("ignoreFlat")) + " and " + Mathf.RoundToInt(p.Number("ignorePerc") * 100f)
                    + "% of the target's defense as additional damage for " + secs;
            ObjectInfo creep;
            if (p.Kind == "SpawnCreep" && data.ObjectsById.TryGetValue(p.Text("objectId"), out creep) && !string.IsNullOrEmpty(creep.DisplayId))
                what = "Summons " + creep.DisplayId;
            else if (p.Kind == "ObjectToss")
                what = (p.Number("throwTime") > 0 ? "Throws " : "Places ") + ObjectName(p.Text("objectId"));
            else if (p.Kind == "RaiseDead")
                what = "Raises " + ObjectName(p.Text("undeadId"));
            else if (p.Kind == "EffectBlast")
                what = string.Join(" and ", p.BlastConditions) + " on enemies within " + Number(p.Number("radius", p.Number("range"))) + " sqrs for "
                    + Number(p.Number("condDuration", p.Number("duration"))) + " secs";
            else if (p.Kind == "DamageMultAura")
                what = (p.Number("mult", 1f) < 1f ? Mathf.RoundToInt((1f - p.Number("mult", 1f)) * 100f) + "% less" : Mathf.RoundToInt((p.Number("mult", 1f) - 1f) * 100f) + "% more")
                    + " damage taken for " + secs + (p.Text("type") == "self" ? "" : " within " + Number(p.Number("range")) + " sqrs");
            var when = new List<string>();
            if (p.Proc < 1f) when.Add(Mathf.RoundToInt(p.Proc * 100f) + "% chance");
            if (p.Number("damageThreshold") > 0) when.Add("hit for " + Number(p.Number("damageThreshold")) + "+");
            if (p.Number("hpMinThresholdRelative") > 0) when.Add("below " + Mathf.RoundToInt(p.Number("hpMinThresholdRelative") * 100f) + "% HP");
            if (p.Number("hpRequiredRelative") > 0) when.Add("above " + Mathf.RoundToInt(p.Number("hpRequiredRelative") * 100f) + "% HP");
            if (p.Number("hpMinThreshold") > 0) when.Add("below " + Number(p.Number("hpMinThreshold")) + " HP");
            if (p.Number("manaMinThresholdRelative") > 0) when.Add("below " + Mathf.RoundToInt(p.Number("manaMinThresholdRelative") * 100f) + "% MP");
            foreach (var key in new[] { "mustWear", "mustNotWear", "mustNotWearOR" })
            {
                if (!p.Attributes.ContainsKey(key)) continue;
                var names = new List<string>();
                foreach (var t in p.Text(key).Split(';'))
                {
                    int type; ObjectInfo o;
                    if (TryHexType(t, out type) && data.Objects.TryGetValue(type, out o)) names.Add(!string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : o.Id);
                }
                if (names.Count > 0) when.Add((key == "mustWear" ? "with " : "without ") + string.Join(key == "mustNotWearOR" ? " or " : " and ", names.ToArray()));
            }
            if (p.Cooldown > 0) when.Add(Number(p.Cooldown) + " sec cooldown");
            string head = p.Family == "OnPlayerHitActivate" ? "When hit: " : p.Family == "OnPlayerAbilityActivate" ? "On ability use: "
                : p.Family == "OnPlayerShootActivate" ? "On shoot: " : p.Family == "OnEnemyHitActivate" ? "On enemy hit: "
                : p.Family == "OnPlayerHealActivate" ? "On heal: " : p.Family == "OnConditionEndActivate" ? "When " + p.Text("requiredCondition") + " ends: " : "";
            string line = head + what + (when.Count > 0 ? " (" + string.Join(", ", when.ToArray()) + ")" : "");
            bool missing = (p.Kind == "SpawnCreep" || p.Kind == "ObjectToss") && !data.ObjectsById.ContainsKey(p.Text("objectId"))
                || p.Kind == "RaiseDead" && !data.ObjectsById.ContainsKey(p.Text("undeadId"));
            int skin;
            if (p.Kind == "SelfTransform" && (!TryHexType(p.Text("skin"), out skin) || !data.Objects.ContainsKey(skin))) missing = true;
            return missing ? line + " (not in this game yet)" : line;
        }

        private string ObjectName(string id)
        {
            ObjectInfo o;
            return data.ObjectsById.TryGetValue(id, out o) && !string.IsNullOrEmpty(o.DisplayId) ? o.DisplayId : id;
        }

        private static bool TryHexType(string s, out int type)
        {
            s = (s ?? "").Trim();
            if (s.StartsWith("0x") || s.StartsWith("0X")) return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out type);
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out type);
        }

        private static float AbilityDifference(ActivateInfo mine, ActivateInfo worn)
        {
            float d = 0f;
            foreach (var key in new[] { "amount", "duration", "range", "radius", "totalDamage", "maxTargets", "condDuration" })
                if (mine.Attributes.ContainsKey(key) && worn.Attributes.ContainsKey(key)) d += (mine.Number(key) - worn.Number(key)) / Mathf.Max(1f, Mathf.Abs(worn.Number(key)));
            return d;
        }

        private static float ShotRange(ProjectileInfo shot) { return (float)shot.Flight.Distance(shot.LifetimeMS); }

        private static ActivateInfo SameAbility(ObjectInfo worn, ActivateInfo a)
        {
            if (worn == null) return null;
            foreach (var w in worn.Activates) if (w.Kind == a.Kind && w.Text("effect") == a.Text("effect") && w.Text("stat") == a.Text("stat")) return w;
            return null;
        }

        private bool tipInBag;
        internal string TipFootForCheck;

        private struct TipLine
        {
            public string Text; public Color Color;
            public float Indent; public Sprite Icon;
            public string[] Parts;
            public TipLine(string text, Color color) { Text = text; Color = color; Indent = 0f; Icon = null; Parts = null; }
            public float Left(float lineHeight) { return Indent + (Icon != null ? lineHeight + 3f : 0f); }
        }

        private const string MouseMark = "{mouse}";

        private static void FootLabel(Rect r, TipLine foot, GUIStyle style)
        {
            var parts = foot.Parts;
            Color color = foot.Color;
            if (parts == null) { RichLabel(r, foot.Text, style, color); return; }
            float x = r.x;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                {
                    float pw = TmpGui.CalcSize(style, parts[i]).x;
                    UiText.Flat(new Rect(x, r.y, pw + 2f, r.height), parts[i], style, color);
                    x += pw;
                }
                if (i < parts.Length - 1)
                {
                    float h = TmpGui.LineHeight(style) + 2f;
                    HudArt.Draw(new Rect(x + 1f, r.y + (r.height - h) / 2f, h * 13f / 16f, h), "mouse_input");
                    x += h * 13f / 16f + 2f;
                }
            }
        }

        private static string Tag(Color c, string s) { return "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + s + "</color>"; }

        private static TipLine Valued(string text, Color c)
        {
            int k = text.IndexOf(": ");
            if (k <= 0 || k > 28) return new TipLine(text, c);
            return new TipLine(Tag(Label, text.Substring(0, k + 2)) + Tag(c, text.Substring(k + 2)), Color.white);
        }

        private static void RichLabel(Rect r, string text, GUIStyle style, Color color)
        {
            if (text.IndexOf("<color=", System.StringComparison.Ordinal) < 0) { UiText.Flat(r, text, style, color); return; }
            var old = GUI.color;
            GUI.color = color;
            TmpGui.Label(r, text, style);
            GUI.color = old;
        }

        private static string Decimals(float v) { return v.ToString("0.##", CultureInfo.InvariantCulture); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
