using System.Collections.Generic;
using System.Globalization;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color Better = new Color32(0x00, 0xFF, 0x00, 255), Worse = new Color32(0xFF, 0x00, 0x00, 255), Same = new Color32(0xFF, 0xFF, 0x8F, 255);
        private static readonly Color Label = new Color32(0xB3, 0xB3, 0xB3, 255), Faint = new Color32(0x7B, 0x7B, 0x7B, 255), ClassGrey = new Color32(0x91, 0x91, 0x91, 255),
            SoulboundWhite = new Color32(0xD8, 0xD8, 0xD8, 255);
        private static readonly Color FrameGrey = new Color32(0x8D, 0x8B, 0x8C, 255), HeaderBand = new Color32(0x21, 0x20, 0x23, 250), Body = new Color32(0x2D, 0x2D, 0x2D, 250),
            EquipBox = new Color32(0x22, 0x22, 0x22, 255), DividerGrey = new Color32(0x61, 0x61, 0x61, 255);
        private static readonly Color Orange = new Color32(0xFC, 0x86, 0x42, 255);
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

        private sealed class ItemTip
        {
            public int ItemType, Level, KeyStars; public ItemDataInfo Custom; public bool Equipped, Inspection, InBag, InGift; public string GiftEnds;
            public GUIStyle Base; public WorldObject Me; public ObjectInfo MeInfo; public KeyCode AbilityKey; public ChestContentsPacket Chest;
            public readonly int[] Worn = new int[4]; public readonly ItemDataInfo[] WornData = new ItemDataInfo[4];
            public ObjectInfo Info;
            public GUIStyle Title, Line, ClassLine, SetTitle, NameStyle, TierStyle, BigStyle, BigExtraStyle, Mid, MidRight;
            public bool Wearable, WrongClass, TooLow, Blocked, Soulbound;
            public string Name, RealLine, Big, BigExtra, PowerText, Classes, Desc, LevelText, RarityIcon, FeedText, DismantleText, ChestHead, ChestFoot;
            public Color NameColor, BigColor, BigExtraColor, Divider, TierShade;
            public Color? TierTint;
            public int Rarity, Cols, BonusRows, SetWorn;
            public List<int> Enchants;
            public List<TipLine> Rows, Foot, EquipLines, Bonuses;
            public readonly List<float> RowH = new List<float>(), FootH = new List<float>(), EquipLineH = new List<float>();
            public float NameW, NameH, RarityH, PowerH, Head, ClassH, HeaderH, SoulH, LevelH, DescH, BonusH, EquipHeaderH, EquipBoxH, EnchantH,
                SetH, SetTitleH, ChestH, StripH, H, BigW;
            public EquipmentSetInfo Set; public string[][] SetLines;
            public Texture2D Badge, Material; public ItemExtraInfo Extra;
            public DungeonModList KeyMods; public float KeyH;
        }
        private ItemTip itemTip;
        private static readonly string[] SetTierNames = { "2 Pieces", "3 Pieces", "Full Set" };
        private static readonly int[] SetTierNeeds = { 2, 3, 4 };

        private void DrawItemTooltip(int itemType, ItemDataInfo custom, Vector2 mouse, GUIStyle text, bool equipped = false, Rect? bounds = null, bool inspection = false)
        {
            ObjectInfo info;
            if (!data.Objects.TryGetValue(itemType, out info)) return;
            var me = host.Me;
            var chest = TipChest(itemType, info);
            var key = Options.Key(Act.Ability);
            if (!TipStillFits(itemTip, itemType, custom, text, equipped, inspection, me, key, chest))
                itemTip = BuildItemTip(info, itemType, custom, text, equipped, inspection, me, key, chest);
            DrawBuiltTip(itemTip, mouse, bounds);
        }

        private bool TipStillFits(ItemTip t, int itemType, ItemDataInfo custom, GUIStyle text, bool equipped, bool inspection, WorldObject me, KeyCode key, ChestContentsPacket chest)
        {
            if (t == null || t.ItemType != itemType || t.Custom != custom || t.Base != text || t.Equipped != equipped || t.Inspection != inspection
                || t.InBag != tipInBag || t.InGift != tipInGiftChest || t.GiftEnds != tipGiftEnds || t.Me != me || t.KeyStars != data.KeyStars
                || t.AbilityKey != key || t.Chest != chest) return false;
            if (me == null) return true;
            if (t.MeInfo != me.Info || t.Level != Stat(me, StatsType.Level)) return false;
            for (int s = 0; s < 4; s++) if (t.Worn[s] != SlotItem(me, s) || t.WornData[s] != DataAt(me, s)) return false;
            return true;
        }

        private ItemTip BuildItemTip(ObjectInfo info, int itemType, ItemDataInfo custom, GUIStyle text, bool equipped, bool inspection, WorldObject me, KeyCode key, ChestContentsPacket tipChest)
        {
            const float w = 270f, pad = 8f;
            var t = new ItemTip { ItemType = itemType, Custom = custom, Base = text, Equipped = equipped, Inspection = inspection, InBag = tipInBag,
                InGift = tipInGiftChest, GiftEnds = tipGiftEnds, Me = me, MeInfo = me != null ? me.Info : null, Level = me != null ? Stat(me, StatsType.Level) : 0,
                KeyStars = data.KeyStars, AbilityKey = key, Chest = tipChest, Info = info };
            for (int s = 0; me != null && s < 4; s++) { t.Worn[s] = SlotItem(me, s); t.WornData[s] = DataAt(me, s); }
            text = new GUIStyle(text) { font = UiText.GetFont(UiText.ChronoFont) };
            var title = new GUIStyle(text) { fontSize = 16, wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0) };
            var line = new GUIStyle(text) { fontSize = 12, wordWrap = true, alignment = TextAnchor.UpperLeft, padding = new RectOffset(0, 0, 0, 0), richText = true };
            var classLine = new GUIStyle(line) { fontSize = 11 };

            bool wearable = info.SlotType > 0 && info.SlotType != 10 && !info.Consumable;
            bool wrongClass = Unusable(itemType);
            int level = t.Level;
            bool tooLow = me != null && info.LevelReq > level;
            bool usable = !wrongClass && !tooLow;

            ItemDataInfo wornData = null;
            ObjectInfo worn = equipped ? null : WornLike(info, out wornData);

            string real = !string.IsNullOrEmpty(info.DisplayId) ? info.DisplayId : info.Id;
            string name = real;
            if (custom != null)
            {
                if (!string.IsNullOrEmpty(custom.Name)) name = custom.Name;
            }
            string realLine = custom != null && !string.IsNullOrEmpty(custom.Name) ? real : null;
            Color nameColor = Color.white;
            if (!usable && wearable) nameColor = Orange;
            int tipRarity = tipInGiftChest ? 0 : TipRarity(info, custom);
            if (tipRarity > 0 && nameColor == Color.white) nameColor = RarityColor(tipRarity);
            var tipEnchants = tipInGiftChest ? null : TipEnchants(info, custom);

            string big = null, bigExtra = null;
            Color bigColor = Same;
            var rows = new List<TipLine>();
            var mine = info.SlotType > 0 && info.Projectiles.Count > 0 ? info.Projectiles[0] : null;
            if (mine != null)
            {
                float dmgMult = TipDamageMult(tipEnchants);
                int low = Mathf.RoundToInt((mine.MinDamage + (custom != null ? custom.MinDamage : 0)) * dmgMult);
                int high = Mathf.RoundToInt((mine.MaxDamage + (custom != null ? custom.MaxDamage : 0)) * dmgMult);
                big = low == high ? low.ToString() : low + "-" + high;
                var wornShot = worn != null && worn.Projectiles.Count > 0 ? worn.Projectiles[0] : null;
                float wornAverage = 0f;
                if (wornShot != null)
                {
                    wornAverage = (wornShot.MinDamage + wornShot.MaxDamage) / 2f + (wornData != null ? (wornData.MinDamage + wornData.MaxDamage) / 2f : 0f);
                }
                bigColor = Against((low + high) / 2f, wornAverage, wornShot != null);
                if (custom != null && (custom.MinDamage != 0 || custom.MaxDamage != 0))
                    bigExtra = "(" + (custom.MinDamage >= 0 ? "+" : "") + custom.MinDamage + "-" + custom.MaxDamage + " DMG)";

                if (info.NumProjectiles > 1) rows.Add(Valued("Shots: " + info.NumProjectiles, Against(info.NumProjectiles, worn != null ? worn.NumProjectiles : 0, wornShot != null)));
                float range = ShotRange(mine) + (custom != null ? (float)custom.Range : 0f);
                rows.Add(Valued("Range: " + Decimals(range), Against(range, wornShot != null ? ShotRange(wornShot) : 0f, wornShot != null)));
                int rof = Mathf.RoundToInt(info.RateOfFire * 100f), wornRof = wornShot != null ? Mathf.RoundToInt(worn.RateOfFire * 100f) : 100;
                float rofShown = info.RateOfFire * 100f * TipFireMult(tipEnchants);
                rof = Mathf.RoundToInt(rofShown);
                if (rof != 100 || wornRof != 100) rows.Add(Valued("Rate of Fire: " + Decimals(rofShown) + "%", Against(rof, wornRof, true)));
                if (mine.MultiHit) rows.Add(new TipLine("Shots hit multiple targets", Same));
                if (mine.PassesCover) rows.Add(new TipLine("Shots pass through obstacles", Same));
                if (mine.ArmorPiercing) rows.Add(new TipLine("Ignores defense of target", Same));
                if (mine.LeechLife > 0f) rows.Add(Valued("Steals " + Number(Mathf.Round(mine.LeechLife * 1000f) / 10f) + "% of damage dealt", Same));
                foreach (var fx in mine.Effects) rows.Add(Valued("Shot Effect: " + fx.Key + " for " + Number(fx.Value) + " secs", Same));
                if (mine.VulnerableMult.CompareTo(1f) != 0 && mine.VulnerableSeconds > 0f)
                    rows.Add(Valued("Targets receive " + Number(Mathf.Round(mine.VulnerableMult * 1000f) / 10f) + "% damage for " + Number(mine.VulnerableSeconds) + " secs after being hit", Same));
            }

            foreach (var tip in info.ExtraTips)
            {
                string tipText = StarRule.Apply(tip.Value, data.KeyStars);
                if (tip.Value.Length > 0 && tipText.Length == 0) continue;
                rows.Add(tip.Key.Length > 0 && tipText.Length > 0 ? Valued(tip.Key + ": " + tipText, Same) : new TipLine(tip.Key + tipText, Same));
            }
            foreach (var a in info.Activates)
            {
                if (a.Text("ignoreOnTooltip") == "true") continue;
                var other = SameAbility(worn, a);
                AbilityRows(rows, a, Against(other != null ? AbilityDifference(a, other) : 0f, 0f, other != null));
            }
            for (int bi = 0; bi < info.AbilityBlocks.Count; bi++)
            {
                var blk = info.AbilityBlocks[bi];
                rows.Add(Valued("Ability " + (bi + 1) + ": " + blk.Name, Same));
                foreach (var a in blk.Activates)
                {
                    string act = a.Text("ignoreOnTooltip") == "true" ? null : ActivateLine(a);
                    if (act != null) rows.Add(Valued(act, Same));
                }
                foreach (var tip in blk.Tips) rows.Add(tip.Key.Length > 0 && tip.Value.Length > 0 ? Valued(tip.Key + ": " + tip.Value, Same) : new TipLine(tip.Key + tip.Value, Same));
                int bc = blk.MpEndCost > 0 ? blk.MpEndCost : blk.MpCost;
                if (bc > 0) rows.Add(Valued("MP Cost: " + bc, Same));
                if (blk.AbilityTime > 0) rows.Add(new TipLine("Switches automatically after " + Number(blk.AbilityTime) + (blk.AbilityTime.CompareTo(1f) == 0 ? " second." : " seconds."), Faint));
                if (blk.NoChange) rows.Add(new TipLine("This ability only switches automatically", Faint));
                if (blk.FullChange) rows.Add(new TipLine("Requires full meter to switch", Faint));
            }
            if (info.Resurrects) rows.Add(new TipLine("Resurrects you when you die", Same));
            int cost = info.AbilityBlocks.Count > 0 ? 0 : (info.MpEndCost > 0 ? info.MpEndCost : AbilityCost(info)) + (custom != null ? custom.MPCost : 0);
            if (cost > 0)
            {
                int wornCost = worn != null ? (worn.MpEndCost > 0 ? worn.MpEndCost : AbilityCost(worn)) + (wornData != null ? wornData.MPCost : 0) : 0;
                rows.Add(Valued("MP Cost: " + cost + (info.MpEndCost <= 0 && AbilityCost(info) != info.MpCost ? " (" + info.MpCost + " before discounts)" : ""), Against(cost, wornCost, worn != null && wornCost > 0, true)));
            }
            float wornCooldown = equipped ? info.Cooldown : worn != null && worn.Usable ? worn.Cooldown : 0.5f;
            if (wearable && info.Usable && (info.Cooldown.CompareTo(0.5f) != 0 || wornCooldown.CompareTo(0.5f) != 0))
                rows.Add(Valued("Cooldown: " + Decimals(info.Cooldown) + (info.Cooldown.CompareTo(1f) == 0 ? " second" : " seconds"), Against(info.Cooldown, wornCooldown, !equipped, true)));
            if (info.MeterMax > 0)
            {
                rows.Add(Valued("Meter: " + (custom != null ? custom.Meter : 0) + "/" + info.MeterMax, Same));
                if (info.MeterCharge.Length > 0) rows.Add(new TipLine(info.MeterCharge, Faint));
                ObjectInfo next;
                if (info.MeterFullItem != null && data.ObjectsById.TryGetValue(info.MeterFullItem, out next))
                    rows.Add(new TipLine("When full, becomes " + (!string.IsNullOrEmpty(next.DisplayId) ? next.DisplayId : next.Id), Faint));
            }
            int doses = custom != null && custom.Doses > 0 ? custom.Doses : info.Doses;
            if (doses > 0) rows.Add(new TipLine(Tag(Label, "Doses ") + Tag(Same, doses.ToString()), Color.white));
            if (info.QuickslotMax > 0) rows.Add(new TipLine(Tag(Label, "Quick Slot Stack Limit: ") + Tag(Same, info.QuickslotMax.ToString()), Color.white));
            int xp = info.FameBonus + info.XpBoost + (custom != null ? custom.FameBonus : 0);
            int wornXp = worn != null ? worn.FameBonus + worn.XpBoost + (wornData != null ? wornData.FameBonus : 0) : 0;
            if (xp != 0) rows.Add(Valued("XP Bonus: " + xp + "%", Against(xp, wornXp, worn != null)));
            foreach (var fx in info.EquipEffects) rows.Add(new TipLine("On Equip: " + fx + " (not in this game yet)", Faint));
            foreach (var p in info.Procs)
            {
                if (!p.Runs || p.Text("ignoreOnTooltip") == "true") continue;
                string pl = ProcLine(p);
                if (pl == null) continue;
                bool lacking = pl.EndsWith("(not in this game yet)");
                if (info.ExtraTips.Count > 0 && !lacking) continue;
                rows.Add(new TipLine(pl, lacking ? Faint : Same));
            }
            if (info.InertEffects.Count > 0) rows.Add(new TipLine("Triggered effects not in this game yet: " + info.InertEffects.Count, Faint));
            if (tipInGiftChest)
            {
                rows.Insert(0, new TipLine("Item rarity can't be shown while the item is in the Gift Chest", Faint));
                rows.Add(new TipLine("Enchantments can't be shown while the item is in the Gift Chest", Faint));
                if (tipGiftEnds != null) rows.Add(new TipLine(tipGiftEnds, Orange));
            }

            var foot = new List<TipLine>();
            if (wrongClass && me != null && me.Info != null) foot.Add(new TipLine("Not usable by " + me.Info.Id, Orange));
            if (wearable)
            {
                if (info.Usable && !inspection) foot.Add(new TipLine("Press " + Options.KeyName(key) + " in world to use", Color.white));
                if (!equipped) foot.Add(new TipLine("Must be equipped to use", Label));
                if (!equipped && !inspection) foot.Add(new TipLine("Double-" + MouseMark + " to equip", Label));
            }
            else if (info.Consumable)
            {
                if (info.Potion) foot.Add(new TipLine("Potion", Label));
                foot.Add(new TipLine("Consumed with use", Label));
                if (!inspection) foot.Add(new TipLine(tipInBag ? "Double-" + MouseMark + " to take & Shift-" + MouseMark + " to use"
                    : "Double-" + MouseMark + " or Shift-" + MouseMark + " on item to use", Label));
            }
            else if (info.InvUse || (custom != null && custom.MultiUse)) foot.Add(new TipLine("Can be used multiple times", Label));
            for (int i = 0; i < foot.Count; i++)
                if (foot[i].Text.IndexOf(MouseMark, System.StringComparison.Ordinal) >= 0)
                { var f = foot[i]; f.Parts = f.Text.Split(new[] { MouseMark }, System.StringSplitOptions.None); foot[i] = f; }

            TipFootForCheck = string.Join("|", foot.ConvertAll(l => l.Text).ToArray());
            var equipLines = new List<TipLine>();
            foreach (var rb in info.RelativeBoosts) equipLines.Add(new TipLine(RelativeLine(rb), rb.Amount < 0 ? Worse : Better));
            if (info.AbilityDiscount < 0.999f) equipLines.Add(new TipLine("Ability costs " + Mathf.RoundToInt((1f - info.AbilityDiscount) * 100f) + "% less", Better));
            var bonuses = new List<TipLine>();
            var ordered = new List<KeyValuePair<int, int>>(info.EquipBonuses);
            ordered.Sort((p, q) => EquipRank(p.Key).CompareTo(EquipRank(q.Key)));
            foreach (var b in ordered)
            {
                int wornAmount = 0;
                if (worn != null) foreach (var o in worn.EquipBonuses) if (o.Key == b.Key) wornAmount = o.Value;
                bonuses.Add(new TipLine((b.Value > 0 ? "+" : "") + b.Value + " " + BonusName(b.Key), b.Value < 0 ? Worse : Against(b.Value, wornAmount, worn != null)));
            }
            AddEnchantBonuses(info, tipEnchants, bonuses);

            float inner = w - pad * 2f;
            float nameW = inner - 44f - (wearable ? 34f : 0f);
            float nameH = Mathf.Max(32f, TmpGui.CalcHeight(title, name, nameW));
            float rarityH = tipRarity > 0 ? 16f : 0f;
            int tipPower = TipPowerLevel(info, tipRarity, tipEnchants);
            float powerH = tipPower > 0 ? 16f : 0f;
            float head = Mathf.Max(42f, rarityH + nameH + powerH + (realLine != null ? 20f : 0f) + 4f);
            string classes = wearable ? UsableClasses(info.SlotType) : "";
            float classH = classes.Length > 0 ? TmpGui.CalcHeight(classLine, classes, inner) + 2f : 0f;
            float headerH = pad + head + classH + 4f;
            bool soulbound = info.Soulbound || (custom != null && custom.Soulbound);
            string desc = StarRule.Apply(custom != null && !string.IsNullOrEmpty(custom.Description) ? custom.Description : info.Description, data.KeyStars);
            float soulH = soulbound ? 16f : 0f;
            float levelH = info.LevelReq > 0 ? 15f : 0f;
            float descH = string.IsNullOrEmpty(desc) ? 0f : TmpGui.CalcHeight(line, desc, inner) + 4f;
            const float rule = 9f;
            var keyMods = KeyPortal(itemType) != null ? DungeonModList.Parse(custom != null ? custom.DungeonMods : null) : null;
            float keyH = KeyTipHeight(keyMods, TmpGui.LineHeight(line), w);
            float h = headerH + 4f + soulH + levelH + (big != null ? 46f : 0f) + descH + keyH;
            float lineH = TmpGui.LineHeight(line);
            if (rows.Count > 0)
            {
                h += rule;
                foreach (var r in rows) { float rh = TmpGui.CalcHeight(line, r.Text, inner - r.Left(lineH)); t.RowH.Add(rh); h += rh + 1f; }
            }
            float bonusH = Mathf.Max(18f, lineH + 4f);
            int cols = 3;
            foreach (var b in bonuses) while (cols > 1 && TmpGui.CalcSize(line, b.Text).x > (inner - 12f) / cols - 4f) cols--;
            int bonusRows = (bonuses.Count + cols - 1) / cols;
            float equipHeaderH = TmpGui.CalcHeight(line, "On Equip:", inner) + 4f;
            float equipBoxH = 0f;
            if (bonusRows + equipLines.Count > 0)
            {
                equipBoxH = bonusRows * bonusH + 6f;
                foreach (var el in equipLines) { float eh = TmpGui.CalcHeight(line, el.Text, inner - 12f); t.EquipLineH.Add(eh); equipBoxH += eh + 2f; }
                h += 4f + equipHeaderH + equipBoxH + 4f;
            }
            float enchantH = EnchantSectionHeight(tipEnchants, line, inner);
            h += enchantH;
            EquipmentSetInfo set;
            if (!data.SetOfItem.TryGetValue(itemType, out set) || (set.Tiers[0].Count + set.Tiers[1].Count + set.Tiers[2].Count) == 0) set = null;
            var setTitle = new GUIStyle(line) { fontSize = 14 };
            float setH = 0f;
            if (set != null)
            {
                int most = Mathf.Max(set.Tiers[0].Count, Mathf.Max(set.Tiers[1].Count, set.Tiers[2].Count));
                t.SetTitleH = TmpGui.CalcHeight(setTitle, set.Name, inner);
                setH = rule + t.SetTitleH + 4f + (most + 1) * (lineH + 1f) + 2f;
                h += setH;
                for (int s = 0; me != null && s < 4; s++) if (set.Pieces.Contains(SlotItem(me, s))) t.SetWorn++;
                t.SetLines = new string[3][];
                for (int k = 0; k < 3; k++)
                {
                    t.SetLines[k] = new string[set.Tiers[k].Count];
                    for (int j = 0; j < set.Tiers[k].Count; j++) { var b = set.Tiers[k][j]; t.SetLines[k][j] = (b.Value > 0 ? "+" : "") + b.Value + " " + BonusName(b.Key); }
                }
            }
            float chestH = ChestPreviewHeight(tipChest, line, inner);
            h += chestH;
            if (chestH > 0f) { t.ChestHead = "Bulk Chest\n" + ChestPrompt(tipChest.Kind); t.ChestFoot = PreviewFooter(tipChest); }
            if (foot.Count > 0) { h += rule; foreach (var r in foot) { float fh = TmpGui.CalcHeight(line, r.Text.Replace(MouseMark, "  "), inner); t.FootH.Add(fh); h += fh + 1f; } }
            h += pad;
            ItemExtraInfo extra;
            if (!data.ItemExtras.TryGetValue(itemType, out extra) || (extra.FeedPower <= 0 && extra.Dismantle <= 0)) extra = null;
            float stripH = extra != null ? lineH + 10f : 0f;
            h += stripH;

            t.Title = title; t.Line = line; t.ClassLine = classLine; t.SetTitle = setTitle;
            t.NameStyle = new GUIStyle(title) { alignment = realLine != null || rarityH > 0f ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft };
            t.TierStyle = new GUIStyle(title) { alignment = TextAnchor.MiddleRight };
            t.Wearable = wearable; t.WrongClass = wrongClass; t.TooLow = tooLow; t.Blocked = wearable && !usable; t.Soulbound = soulbound;
            t.Name = name; t.RealLine = realLine; t.NameColor = nameColor; t.Rarity = tipRarity; t.Enchants = tipEnchants;
            t.RarityIcon = tipRarity > 0 ? "RarityIcon_" + tipRarity : null;
            t.PowerText = tipPower > 0 ? "Power Level: " + tipPower : null;
            t.LevelText = info.LevelReq > 0 ? "Level Required: " + info.LevelReq : null;
            t.Big = big; t.BigExtra = bigExtra; t.BigColor = bigColor;
            if (big != null)
            {
                t.BigStyle = new GUIStyle(title) { fontSize = 26, wordWrap = false, alignment = TextAnchor.MiddleLeft };
                t.BigW = TmpGui.CalcSize(t.BigStyle, big).x;
            }
            if (bigExtra != null)
            {
                t.BigExtraStyle = new GUIStyle(line) { alignment = TextAnchor.MiddleLeft };
                t.BigExtraColor = custom.MinDamage + custom.MaxDamage >= 0 ? new Color32(0x1C, 0xAB, 0xFF, 255) : new Color32(0xFF, 0x68, 0x63, 255);
            }
            t.Rows = rows; t.Foot = foot; t.EquipLines = equipLines; t.Bonuses = bonuses; t.Cols = cols; t.BonusRows = bonusRows;
            t.NameW = nameW; t.NameH = nameH; t.RarityH = rarityH; t.PowerH = powerH; t.Head = head; t.Classes = classes; t.ClassH = classH;
            t.KeyMods = keyMods; t.KeyH = keyH;
            t.HeaderH = headerH; t.Desc = desc; t.SoulH = soulH; t.LevelH = levelH; t.DescH = descH; t.BonusH = bonusH; t.EquipHeaderH = equipHeaderH;
            t.EquipBoxH = equipBoxH; t.EnchantH = enchantH; t.Set = set; t.SetH = setH; t.ChestH = chestH; t.StripH = stripH; t.H = h;
            t.TierTint = ItemTierColor(info);
            t.TierShade = TierColor(info);
            t.Divider = t.TierTint ?? DividerGrey;
            ItemExtraInfo marks;
            t.Badge = wearable && data.ItemExtras.TryGetValue(itemType, out marks) && marks.CollectionIcon >= 0 ? HudArt.Texture("CollectionIcon_" + marks.CollectionIcon) : null;
            t.Extra = extra;
            if (extra != null)
            {
                t.Mid = new GUIStyle(line) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
                t.MidRight = new GUIStyle(t.Mid) { alignment = TextAnchor.MiddleRight };
                if (extra.FeedPower > 0) t.FeedText = "Feed Power: " + extra.FeedPower;
                if (extra.Dismantle > 0) { t.DismantleText = extra.Dismantle.ToString(); t.Material = HudArt.Texture("material_" + extra.DismantleRarity); }
            }
            return t;
        }

        private void DrawBuiltTip(ItemTip t, Vector2 mouse, Rect? bounds)
        {
            const float w = 270f, pad = 8f, rule = 9f;
            var info = t.Info; var line = t.Line; var classLine = t.ClassLine; var me = host.Me;
            int itemType = t.ItemType, tipRarity = t.Rarity;
            float inner = w - pad * 2f, h = t.H, nameW = t.NameW, nameH = t.NameH, rarityH = t.RarityH, powerH = t.PowerH;
            float lineH = TmpGui.LineHeight(line);
            float cut = Mathf.Max(0f, h - t.HeaderH - t.StripH - 2f - TipMaxContent);
            h -= cut;
            if (tipScrollOf != t) { tipScrollOf = t; tipScroll = 0f; }
            if (cut > 0f && Event.current.type == EventType.Repaint) tipScroll -= Input.mouseScrollDelta.y * TipWheelStep;
            tipScroll = Mathf.Clamp(tipScroll, 0f, cut);

            float minX = -(UnityEngine.Screen.width - Width * Scale) / Scale + 2f;
            var at = TipBesideCursor(mouse, w, h, minX);
            float x = at.x, y = at.y;

            if (bounds.HasValue)
            {
                var area = bounds.Value;
                x = Mathf.Clamp(mouse.x - w - 10f, area.xMin + 2f, Mathf.Max(area.xMin + 2f, area.xMax - w - 2f));
                y = Mathf.Clamp(mouse.y - h / 2f, area.yMin + 2f, Mathf.Max(area.yMin + 2f, area.yMax - h - 2f));
            }

            bool blocked = t.Blocked;
            var tierTint = t.TierTint;
            Color divider = t.Divider;
            Fill(new Rect(x, y, w, h), blocked ? (Color)new Color32(0xA7, 0x50, 0x2F, 255) : tipRarity > 0 ? RarityColor(tipRarity) : tierTint ?? FrameGrey);
            Fill(new Rect(x + 2f, y + 2f, w - 4f, h - 4f), blocked ? (Color)new Color32(0x55, 0x1E, 0x0F, 247) : Body);
            if (!blocked) Fill(new Rect(x + 2f, y + 2f, w - 4f, t.HeaderH - 2f), HeaderBand);

            float ly = y + pad;
            var picture = new Rect(x + 6f, ly - 2f, 38f, 38f);
            Fill(picture, SlotColor);
            IconPlain(picture, itemType);
            if (rarityH > 0f) UiText.Flat(new Rect(x + 50f, ly - 3f, nameW, rarityH), EnchantRules.Rarities[tipRarity], line, RarityColor(tipRarity));
            UiText.Flat(new Rect(x + 50f, ly - 2f + rarityH, nameW, nameH), t.Name, t.NameStyle, t.NameColor);
            if (powerH > 0f) UiText.Flat(new Rect(x + 50f, ly - 4f + rarityH + nameH, nameW, powerH), t.PowerText, line, RarityColor(tipRarity));
            if (t.RealLine != null) UiText.Flat(new Rect(x + 50f, ly + rarityH + nameH + powerH, nameW, 18f), t.RealLine, classLine, ClassGrey);
            if (t.Wearable)
            {
                if (tipRarity > 0)
                {
                    float k = picture.width / 48f;
                    AtlasSprite(new Rect(picture.x + 29.25f * k, picture.y + 29.27f * k, 13.68f * k, 13.73f * k), t.RarityIcon);
                }
                else
                    HudArt.Text(new Rect(picture.x + 8.4f * picture.width / 48f, picture.y + 32f * picture.width / 48f, 34f * picture.width / 48f, 12f * picture.width / 48f),
                        TierBadge(info), 20f * picture.width / 48f, tierTint ?? t.TierShade, TextAnchor.MiddleRight, HudArt.Look.Numbers);
                var badge = t.Badge;
                if (badge != null) GuiBatch.DrawTexture(new Rect(x + w - 26f, ly - 4f, 16f, 16f), badge, ScaleMode.ScaleToFit);
                UiText.Flat(badge != null ? new Rect(x + w - 44f, ly + 12f, 36f, 20f) : new Rect(x + w - 44f, ly - 2f, 36f, 36f), TierBadge(info),
                    t.TierStyle, tierTint ?? t.TierShade);
            }
            ly += t.Head;
            if (t.ClassH > 0f) UiText.Flat(new Rect(x + pad, ly, inner, t.ClassH), t.Classes, classLine, t.WrongClass ? Orange : ClassGrey);
            ly = y + t.HeaderH + 4f;

            float x0 = x, y0 = y;
            var view = new Rect(x + 2f, y + t.HeaderH, w - 4f, TipMaxContent);
            if (cut > 0f)
            {
                GUI.BeginGroup(view);
                x -= view.x; y -= view.y + tipScroll; ly -= view.y + tipScroll;
            }

            if (t.Soulbound) { UiText.Flat(new Rect(x + pad, ly, inner, 15f), "Soulbound", line, SoulboundWhite); ly += t.SoulH; }
            if (t.LevelH > 0f) { UiText.Flat(new Rect(x + pad, ly, inner, 14f), t.LevelText, line, t.TooLow ? Orange : Label); ly += t.LevelH; }
            if (t.Big != null)
            {
                UiText.Flat(new Rect(x + pad, ly, inner, 14f), "Damage", line, Faint);
                UiText.Flat(new Rect(x + pad, ly + 14f, inner, 30f), t.Big, t.BigStyle, t.BigColor);
                if (t.BigExtra != null)
                    UiText.Flat(new Rect(x + pad + t.BigW + 8f, ly + 14f, 120f, 30f), t.BigExtra, t.BigExtraStyle, t.BigExtraColor);
                ly += 46f;
            }
            if (t.DescH > 0f) { UiText.Flat(new Rect(x + pad, ly, inner, t.DescH), t.Desc, line, Faint); ly += t.DescH; }
            if (t.KeyH > 0f)
                ly = DrawKeyTip(x, ly, w, t.KeyMods, line, divider);
            var rows = t.Rows;
            if (rows.Count > 0)
            {
                Fill(new Rect(x + pad, ly + 3f, inner, 2f), divider); ly += rule;
                for (int i = 0; i < rows.Count; i++)
                {
                    var r = rows[i];
                    float left = r.Left(lineH), rowH = t.RowH[i];
                    if (r.Icon != null) GuiBatch.DrawTexture(new Rect(x + pad + r.Indent, ly, lineH, lineH), r.Icon.texture, ScaleMode.ScaleToFit);
                    RichLabel(new Rect(x + pad + left, ly, inner - left, rowH), r.Text, line, r.Color);
                    ly += rowH + 1f;
                }
            }
            if (t.EquipBoxH > 0f)
            {
                ly += 4f;
                UiText.Flat(new Rect(x + pad, ly, inner, t.EquipHeaderH), "On Equip:", line, Label); ly += t.EquipHeaderH;
                Fill(new Rect(x + pad, ly, inner, t.EquipBoxH), EquipBox);
                int cols = t.Cols;
                float colW = (inner - 12f) / cols, bonusH = t.BonusH;
                var bonuses = t.Bonuses;
                for (int i = 0; i < bonuses.Count; i++)
                    UiText.Flat(new Rect(x + pad + 6f + (i % cols) * colW, ly + 3f + (i / cols) * bonusH, colW, bonusH), bonuses[i].Text, line, bonuses[i].Color);
                float el0 = ly + 3f + t.BonusRows * bonusH;
                for (int i = 0; i < t.EquipLines.Count; i++)
                {
                    var el = t.EquipLines[i];
                    float elH = t.EquipLineH[i];
                    UiText.Flat(new Rect(x + pad + 6f, el0, inner - 12f, elH), el.Text, line, el.Color);
                    el0 += elH + 2f;
                }
                ly += t.EquipBoxH + 4f;
            }
            if (t.EnchantH > 0f) ly = DrawEnchantSection(x + pad, ly, inner, line, tipRarity, t.Enchants);
            var set = t.Set;
            if (set != null)
            {
                Fill(new Rect(x + pad, ly + 3f, inner, 2f), divider); ly += rule;
                float titleH = t.SetTitleH;
                UiText.Flat(new Rect(x + pad, ly, inner, titleH), set.Name, t.SetTitle, SetOrange);
                ly += titleH + 4f;
                float colW = inner / 3f;
                for (int k = 0; k < 3; k++)
                {
                    bool lit = t.SetWorn >= SetTierNeeds[k];
                    float cy = ly;
                    UiText.Flat(new Rect(x + pad + k * colW, cy, colW, lineH + 1f), SetTierNames[k], line, lit ? SetOrange : SetDimOrange);
                    foreach (var s in t.SetLines[k])
                    {
                        cy += lineH + 1f;
                        UiText.Flat(new Rect(x + pad + k * colW, cy, colW, lineH + 1f), s, line, lit ? Same : SetDimYellow);
                    }
                }
                ly += t.SetH - rule - titleH - 4f;
            }
            if (t.ChestH > 0f) ly = DrawChestPreview(t.Chest, t.ChestHead, t.ChestFoot, x + pad, ly, inner, line, classLine, divider);
            var foot = t.Foot;
            if (foot.Count > 0)
            {
                Fill(new Rect(x + pad, ly + 3f, inner, 2f), divider); ly += rule;
                for (int i = 0; i < foot.Count; i++)
                {
                    float rowH = t.FootH[i];
                    FootLabel(new Rect(x + pad, ly, inner, rowH), foot[i], line);
                    ly += rowH + 1f;
                }
            }
            if (cut > 0f)
            {
                GUI.EndGroup();
                x = x0; y = y0;
                DrawTipScrollBar(view, cut, blocked);
            }
            if (t.KeyH > 0f && t.KeyMods.Grade.Length > 0) DrawPortalGrade(new Rect(x, y, w, t.HeaderH), t.KeyMods);
            if (t.KeyH > 0f) DrawKeyEventTip(itemType, x, y + h);
            var extra = t.Extra;
            if (extra != null)
            {
                float stripH = t.StripH;
                var strip = new Rect(x + 2f, y + h - 2f - stripH, w - 4f, stripH);
                Fill(strip, FootStrip);
                if (t.FeedText != null) UiText.Flat(new Rect(x + pad, strip.y, inner, stripH), t.FeedText, t.Mid, Color.white);
                if (t.DismantleText != null)
                {
                    float icon = lineH + 2f;
                    if (t.Material != null) GuiBatch.DrawTexture(new Rect(x + w - pad - icon, strip.y + (stripH - icon) / 2f, icon, icon), t.Material, ScaleMode.ScaleToFit);
                    UiText.Flat(new Rect(x + pad, strip.y, inner - icon - 4f, stripH), t.DismantleText, t.MidRight, Color.white);
                }
            }
        }

        private const float TipMaxContent = 440f;
        private const float TipWheelStep = 30f;
        private ItemTip tipScrollOf;
        private float tipScroll;

        private void DrawTipScrollBar(Rect view, float cut, bool blocked)
        {
            var tint = blocked ? new Color32(0x27, 0x1B, 0x1D, 255) : new Color32(0x22, 0x22, 0x24, 255);
            HudArt.Draw(new Rect(view.x, view.yMax - 12.01f + 0.41f, view.width, 12.01f), "scrollView_gradient_bottom_white", tint);
            var track = new Rect(view.xMax - 11.21f, view.y + 2.56f, 8.45f, view.height - 21.34f);
            HudArt.Sliced(track, "attributes_stats_list_dynamic", tint);
            float handleH = track.height * view.height / (view.height + cut);
            float top = track.y + (track.height - handleH) * (cut > 0f ? tipScroll / cut : 0f);
            HudArt.Sliced(new Rect(track.x + 1f, top + 1f, track.width - 2f, handleH - 2f), "attributes_stats_list_dynamic");
        }

        private GUIStyle inspectionStyle;

        internal void DrawInspectionTooltip(int itemType, Vector2 mouse, float width, float height)
        {
            if (boldFont == null) boldFont = UiText.GetFont(UiText.ChronoFont);
            if (inspectionStyle == null || inspectionStyle.font != boldFont) inspectionStyle = new GUIStyle(GUI.skin.label) { font = boldFont };
            DrawItemTooltip(itemType, null, mouse, inspectionStyle, bounds: new Rect(0, 0, width, height), inspection: true);
        }

        private void IconPlain(Rect r, int itemType)
        {
            ObjectInfo info;
            if (itemType <= 0 || itemType == 0xffff || !data.Objects.TryGetValue(itemType, out info) || !info.Texture.IsValid) return;
            var sp = sheets.Picture(info);
            sheets.Animate(sp);
            if (sp == null) return;
            var pic = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
            if (!StyledItemPicture(pic, info, sp)) { ItemOutline.Fit(pic, sp.texture); GuiBatch.DrawTexture(pic, sp.texture, ScaleMode.ScaleToFit); }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
