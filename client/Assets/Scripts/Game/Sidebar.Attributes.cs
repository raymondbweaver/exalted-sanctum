using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private static readonly Color WindowGrey = new Color32(0x7B, 0x7B, 0x7B, 255);
        private static readonly Color AttrRowBack = new Color32(0x2F, 0x2F, 0x2F, 255);
        private static readonly Color AttrGroupBack = new Color32(0x4F, 0x4F, 0x4F, 255);
        private static readonly Color AttrGroupHover = new Color32(0x75, 0x75, 0x75, 255);
        private static readonly Color AttrText = new Color32(0xE7, 0xE7, 0xE7, 255);
        private static readonly Color AttrGreen = new Color32(0x25, 0xFF, 0x0A, 255);
        private static readonly Color AttrZero = new Color32(0x79, 0x7B, 0x7B, 255);
        private static readonly Color AttrLineBack = new Color32(0x5B, 0x5B, 0x5B, 255);
        private static readonly Color AttrComplete = new Color32(0x89, 0xFF, 0x0A, 255);

        private readonly HashSet<string> attrOpen = new HashSet<string>();

        private void DrawAttributesBox(WorldObject me, GUIStyle text)
        {
            var r = new Rect(AttrBox.x, AttrBox.y, AttrBox.width, AttrBox.height + 2f * 38.11f);
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 2f, r.width - 32f, 30f), "Attributes", 21f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            Fill(new Rect(r.x, r.y + 30f, r.width, r.height - 30f), new Color32(0x2D, 0x2D, 0x2D, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 36f, r.width - 32f, 18f), "Click to get an Overview!", 16f, new Color32(0x5D, 0x5D, 0x5D, 255), TextAnchor.UpperLeft, HudArt.Look.Plain);
            for (int i = 0; i < ExaltStats.Length; i++)
                StatCell(new Rect(r.x + 12.5f + (i % 2) * 95f, r.y + 62.5f + (i / 2) * 40f, 90f, 30f), ExaltStats[i], me);
            int summon = Stat(me, StatsType.SummonPower);
            WideCell(new Rect(r.center.x - 91.98f, r.y + AttrBox.height + 17.52f - 14.215f, 183.96f, 28.43f), "SUMMON POWER", summon.ToString(), summon >= 9 ? CharacterStatColors.Gold : Color.white);
            WideCell(new Rect(r.center.x - 91.98f, r.y + AttrBox.height + 38.11f + 17.52f - 14.215f, 183.96f, 28.43f), "POWER LEVEL", Stat(me, StatsType.PowerLevel).ToString(), Color.white);
            TooltipFrame(r);
        }

        private static void WideCell(Rect r, string name, string value, Color color)
        {
            HudArt.Sliced(r, "tooltip_character_statFrame");
            HudArt.Text(new Rect(r.x, r.y - 4f, r.width, 14f), name, 14f, new Color32(0x99, 0x99, 0x99, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x, r.y + 7f, r.width, 21f), value, 18f, color, TextAnchor.MiddleCenter, HudArt.Look.Plain);
        }

        private void RefreshAttrStats()
        {
            if (attrFetching || CallApi == null || CharacterId == null || Time.unscaledTime - attrFetchedAt < 20f) return;
            int charId = CharacterId();
            if (charId <= 0) return;
            attrFetching = true; attrFetchedAt = Time.unscaledTime;
            CallApi((api, guid, pw) => api.GetCharStats(guid, pw, charId), (result, error) =>
            {
                attrFetching = false;
                if (error == null) attrStats = (CharStatsInfo)result;
            });
        }

        private static readonly Dictionary<string, string> AttrStatTips = new Dictionary<string, string>
        {
            { "Shots", "The total number of shots fired by this character." },
            { "ShotsThatDamage", "The total number of enemy hitting shots fired by this character." },
            { "SpecialAbilityUses", "The total number of special ability used by this character." },
            { "TilesUncovered", "The total number of tiles uncovered by this character." },
            { "Teleports", "The total number of teleports used by this character." },
            { "PotionsDrunk", "The total number of potions consumed by this character." },
            { "MonsterKills", "The total number of monsters killed by this character." },
            { "MonsterAssists", "The total number of monster kills assisted by this character." },
            { "PartyLevelUps", "The total number of level ups assisted by this character." },
            { "LesserGodKills", "The total number of lesser gods killed by this character." },
            { "EncounterKills", "The total number of encounters killed by this character." },
            { "HeroKills", "The total number of Oryx's heroes killed by this character." },
            { "CritterKills", "The total number of critter enemies killed by this character." },
            { "BeastKills", "The total number of beasts killed by this character." },
            { "HumanoidKills", "The total number of humanoid enemies killed by this character." },
            { "UndeadKills", "The total number of undead enemies killed by this character." },
            { "NatureKills", "The total number of nature enemies killed by this character." },
            { "ConstructKills", "The total number of construct enemies killed by this character." },
            { "GrotesqueKills", "The total number of grotesque enemies killed by this character." },
            { "StructureKills", "The total number of structures killed by this character." },
            { "GodKills", "The total number of Gods killed by this character." },
            { "GodAssists", "The total number of God kills assisted by this character." },
            { "CubeKills", "The total number of cubes killed by this character." },
            { "OryxKills", "The total number of Oryx killed by this character." },
            { "QuestsCompleted", "The total number of quests completed by this character." },
            { "MinutesActive", "The total time spent actively defeating Oryx's minions by this character." },
            { "DungeonTypesCompleted", "The total number of unique dungeons completed by this character." },
            { "StatPotionsConsumed", "The total number of Stat Potions consumed by this character." },
            { "PowerLevel", "Combat performance of your character based on stats of the character and power tiers of equipment." }
        };

        private static string AttrBiomeTip(string id) { return "The total number of Enemies killed in the " + id + " biome by this character."; }

        private enum AttrKind { Heading, Stat, Category, Bonus }

        private sealed class AttrRow
        {
            public AttrKind Kind;
            public string Name, Key = "", Tip;
            public int Value;
            public CharBonusRow Bonus;
        }

        private static readonly string[] AttrSections = { "Stats Bonuses", "Enemy Bonuses", "Dungeon Bonuses" };

        private List<AttrRow> AttrStatRows(WorldObject me, CharStatsInfo s)
        {
            var rows = new List<AttrRow>();
            if (s.Stats.Count == 0) return rows;
            rows.Add(new AttrRow { Kind = AttrKind.Stat, Name = "Power Level", Value = Stat(me, StatsType.PowerLevel), Tip = AttrStatTips["PowerLevel"] });
            rows.Add(new AttrRow { Kind = AttrKind.Heading, Name = "Statistics" });
            foreach (var r in s.Stats)
            {
                if (r.Name.Length == 0) continue;
                string tip;
                if (!AttrStatTips.TryGetValue(r.Id, out tip)) tip = r.Name.EndsWith("Kills") ? AttrBiomeTip(r.Id) : null;
                rows.Add(new AttrRow { Kind = AttrKind.Stat, Name = r.Name, Value = r.Value, Tip = tip });
            }
            foreach (var section in AttrSections)
            {
                var bonuses = s.Bonuses.Where(b => b.Group == section).ToList();
                if (bonuses.Count == 0) continue;
                rows.Add(new AttrRow { Kind = AttrKind.Heading, Name = section });
                foreach (var category in bonuses.Select(b => b.Category).Distinct())
                {
                    string key = section + "|" + category;
                    var parts = bonuses.Where(b => b.Category == category).ToList();
                    rows.Add(new AttrRow { Kind = AttrKind.Category, Name = category, Key = key, Value = parts.Sum(b => b.Fame) });
                    if (attrOpen.Contains(key))
                        foreach (var b in parts) rows.Add(new AttrRow { Kind = AttrKind.Bonus, Name = b.Name, Value = b.Fame, Bonus = b });
                }
            }
            return rows;
        }

        private void AttrList(Rect list, float top, float step, int count, Vector2 mouse, Event e, Action<int, Rect> drawRow)
        {
            int fits = (int)((list.height - top - 5f) / step);
            if (list.Contains(mouse) && e.type == EventType.Repaint) attrScroll -= Input.mouseScrollDelta.y;
            attrScroll = Mathf.Clamp(attrScroll, 0f, Mathf.Max(0, count - fits));
            int first = (int)attrScroll;
            for (int i = 0; i < fits && first + i < count; i++)
                drawRow(first + i, new Rect(list.x + 5f, list.y + top + i * step, list.width - 15f, step - 3f));
            if (count > fits)
            {
                var bar = new Rect(list.xMax - 10f, list.y + 6f, 5f, list.height - 12f);
                float handle = bar.height * fits / count;
                attrScroll = Mathf.Round(ScrollDrag.Update("attributes", bar, ScrollDrag.Handle(bar, handle, first, count - fits, true), attrScroll, count - fits, fits, true, mouse));
                Fill(ScrollDrag.Handle(bar, handle, attrScroll, count - fits, true), new Color32(0x7B, 0x7B, 0x7B, 255));
            }
        }

        internal static string TestAttrName = "";
        internal static Rect TestAttrNameRect { get { return new Rect(AttrWindow.x + 64f, AttrWindow.y + 53f, 110f, 18f); } }

        private static Color AttrNameColour(WorldObject me)
        {
            return Stat(me, StatsType.NameChosen) != 0 ? new Color32(0xC9, 0xB2, 0x00, 255) : new Color32(0x39, 0xEC, 0x9B, 255);
        }

        private static string AttrFit(string name, float size, float width)
        {
            if (HudArt.Width(name, size) <= width) return name;
            while (name.Length > 1 && HudArt.Width(name + "...", size) > width) name = name.Substring(0, name.Length - 1);
            return name.TrimEnd() + "...";
        }

        private void DrawAttrWindow(WorldObject me, Vector2 mouse, Event e, GUIStyle text)
        {
            var w = AttrWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back");
            HudArt.Text(new Rect(w.x, w.y + 7f, w.width, 36f), "Attributes", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            Fill(new Rect(w.x + 10f, w.y + 48f, 48f, 48f), new Color32(0x47, 0x47, 0x47, 255));
            Portrait(new Rect(w.x + 14.8f, w.y + 52.8f, 38.4f, 38.4f), me);
            string title = ShownTitleOf(data, me), named = title.Length > 0 ? me.Name + " " + title : me.Name;
            bool cut = HudArt.Width(named, 18f) > 110f;
            TestAttrName = cut ? AttrFit(named, 18f, 110f) : named;
            HudArt.Text(new Rect(w.x + 64f, w.y + 53f, 110f, 18f), TestAttrName, cut ? 18f : 20f, AttrNameColour(me), TextAnchor.MiddleLeft, HudArt.Look.Plain, 18f);
            HudArt.Text(new Rect(w.x + 64f, w.y + 71f, 124f, 14f), "Level " + Stat(me, StatsType.Level) + ", " + (me.Info != null ? me.Info.Id : ""), 14f, new Color32(0xB5, 0xB5, 0xB5, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            if (attrStats != null && attrStats.Created > 0)
                HudArt.Text(new Rect(w.x + 64f, w.y + 83f, 124f, 14f), "Created on " + new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(attrStats.Created).ToLocalTime().ToString("MMMM d, yyyy", CultureInfo.InvariantCulture), 14f, new Color32(0xB5, 0xB5, 0xB5, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            RefreshAttrStats();
            HudArt.Text(new Rect(w.x + 174f, w.y + 53f, 42f, 18f), Stat(me, StatsType.Fame).ToString(), 16f, FameFill, TextAnchor.MiddleRight, HudArt.Look.Plain, 10f);
            HudArt.Draw(new Rect(w.x + 214f, w.y + 49f, 24f, 24f), "fame_icon");

            for (int i = 0; i < ExaltStats.Length; i++)
                StatCell(new Rect(w.x + 7.5f + (i % 2) * 115f, w.y + 104.5f + (i / 2) * 40f, 110f, 30f), ExaltStats[i], me);

            string[] names = { "Stats", "Dungeons" };
            for (int i = 0; i < 2; i++)
            {
                var t = new Rect(w.x + 8f + i * 113f, w.y + 228f, 111f, 32f);
                HudArt.Sliced(t, i == attrTab ? "tab_on" : "tab_off");
                HudArt.Text(new Rect(t.x, t.y - 1f, t.width, t.height), names[i], 18f, i == attrTab ? Color.white : (Color)new Color32(0x7B, 0x7C, 0x7D, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (e.type == EventType.MouseDown && e.button == 0 && t.Contains(mouse)) { if (attrTab != i) attrScroll = 0f; attrTab = i; e.Use(); }
            }
            var list = new Rect(w.x + 8f, w.y + 260f, 224f, 300f);
            HudArt.Sliced(list, "side_list_back");
            var s = attrStats ?? new CharStatsInfo();
            AttrRow tipRow = null;
            Rect tipAt = default(Rect);
            if (attrTab == 0)
            {
                var rows = AttrStatRows(me, s);
                AttrList(list, 5f, 23f, rows.Count, mouse, e, (i, row) =>
                {
                    var r = rows[i];
                    switch (r.Kind)
                    {
                        case AttrKind.Heading:
                            HudArt.Text(new Rect(row.x + 2f, row.y - 2f, row.width, row.height + 3f), r.Name, 20f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                            break;
                        case AttrKind.Stat:
                            Fill(row, AttrRowBack);
                            bool none = r.Value == 0;
                            HudArt.Text(new Rect(row.x + 8f, row.y, row.width - 60f, row.height), r.Name, 18f, none ? AttrZero : AttrText, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
                            HudArt.Text(new Rect(row.x, row.y, row.width - 8f, row.height), r.Value.ToString(), 18f, none ? AttrZero : AttrGreen, TextAnchor.MiddleRight, HudArt.Look.Plain);
                            break;
                        case AttrKind.Category:
                            bool over = row.Contains(mouse);
                            Fill(row, over ? AttrGroupHover : AttrGroupBack);
                            Fill(new Rect(row.x, row.yMax - 2f, row.width, 2f), new Color32(0x3C, 0x3C, 0x3C, 255));
                            HudArt.Text(new Rect(row.x + 8f, row.y, row.width - 60f, row.height), r.Name, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
                            HudArt.Text(new Rect(row.x, row.y, row.width - 8f, row.height), r.Value > 0 ? "+" + r.Value : "0", 18f, r.Value > 0 ? FameFill : Color.white, TextAnchor.MiddleRight, HudArt.Look.Plain);
                            if (over && e.type == EventType.MouseDown && e.button == 0)
                            {
                                if (!attrOpen.Remove(r.Key)) attrOpen.Add(r.Key);
                                e.Use();
                            }
                            break;
                        default:
                            var b = new Rect(row.x + 8f, row.y, row.width - 8f, row.height);
                            Fill(b, AttrRowBack);
                            bool earned = r.Bonus.Earned;
                            HudArt.Text(new Rect(b.x + 10f, b.y, b.width - 62f, b.height), r.Name, 17f, earned ? AttrText : AttrZero, TextAnchor.MiddleLeft, HudArt.Look.Plain, 11f);
                            HudArt.Text(new Rect(b.x, b.y, b.width - 8f, b.height), "+" + r.Value, 18f, earned ? FameFill : AttrZero, TextAnchor.MiddleRight, HudArt.Look.Plain);
                            if (!earned)
                            {
                                var line = new Rect(b.x + 8f, b.yMax - 3f, b.width - 16f, 1f);
                                Fill(line, AttrLineBack);
                                float part = Mathf.Clamp01(r.Bonus.Value / (float)Mathf.Max(1, r.Bonus.Needed));
                                if (part > 0f) Fill(new Rect(line.x, line.y, line.width * part, line.height), FameFill);
                            }
                            break;
                    }
                    if ((r.Kind == AttrKind.Bonus || r.Kind == AttrKind.Stat && r.Tip != null) && row.Contains(mouse)) { tipRow = r; tipAt = row; }
                });
            }
            else
            {
                var rows = s.Dungeons;
                AttrList(list, 5f, 25.5f, rows.Count + (rows.Count > 0 ? 1 : 0), mouse, e, (i, row) =>
                {
                    if (i == 0) { HudArt.Text(new Rect(row.x + 2f, row.y - 2f, row.width, row.height + 3f), "Completed", 20f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain); return; }
                    var d = rows[i - 1];
                    bool none = d.Value == 0;
                    Fill(row, AttrRowBack);
                    ObjectInfo portal;
                    if (!data.ObjectsById.TryGetValue(d.Portal, out portal)) data.ObjectsById.TryGetValue(d.Name + " Portal", out portal);
                    var icon = portal != null ? world.PictureOfInfo(portal) : null;
                    if (icon != null)
                    {
                        var old = GUI.color; GUI.color = new Color(1f, 1f, 1f, none ? 0.45f : 1f);
                        GuiBatch.DrawTexture(new Rect(row.x + 3f, row.y + 1.25f, 20f, 20f), icon.texture, ScaleMode.ScaleToFit);
                        GUI.color = old;
                    }
                    HudArt.Text(new Rect(row.x + 28f, row.y, row.width - 64f, row.height), AttrFit(d.Name, 17f, row.width - 64f), 17f, none ? AttrZero : AttrText, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                    HudArt.Text(new Rect(row.x, row.y, row.width - 8f, row.height), d.Value.ToString(), 18f, none ? AttrZero : AttrGreen, TextAnchor.MiddleRight, HudArt.Look.Plain);
                });
            }
            Fill(new Rect(w.x, w.yMax - 32f, w.width, 32f), new Color32(0x57, 0x57, 0x57, 255));
            HudArt.Text(new Rect(w.x + 16f, w.yMax - 30f, 150f, 24f), "Fame on Death", 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(w.xMax - 150f, w.yMax - 30f, 116f, 24f), (s.FameOnDeath > 0 ? s.FameOnDeath : Stat(me, StatsType.Fame)).ToString(), 22f, FameFill, TextAnchor.MiddleRight, HudArt.Look.Plain);
            HudArt.Draw(new Rect(w.xMax - 34f, w.yMax - 30f, 24f, 24f), "fame_icon");
            if (tipRow != null) DrawAttrTip(tipRow, tipAt, mouse);
        }

        private void DrawAttrTip(AttrRow row, Rect at, Vector2 mouse)
        {
            string title = row.Name, desc = row.Kind == AttrKind.Bonus ? row.Bonus.Description : row.Tip;
            if (string.IsNullOrEmpty(desc)) return;
            float width = Mathf.Clamp(Mathf.Max(HudArt.Width(title, 18f), Mathf.Min(HudArt.Width(desc, 16f), 220f)), 132f, 220f) + 32f;
            float descH = HudArt.Height(desc, 16f, width - 32f), height = 36f + 8f + descH + 8f + (row.Kind == AttrKind.Bonus ? 26f : 0f);
            var r = new Rect(mouse.x - 10f - width, Mathf.Clamp(mouse.y - 8f - height, 8f, Height - height - 8f), width, height);
            Fill(r, new Color32(0x2D, 0x2D, 0x2D, 255));
            Fill(new Rect(r.x, r.y, r.width, 36f), new Color32(0x22, 0x22, 0x24, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 22f), title, 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 12f);
            HudArt.Text(new Rect(r.x + 16f, r.y + 44f, r.width - 32f, descH), desc, 16f, new Color32(0x6C, 0x6C, 0x6C, 255), TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            if (row.Kind == AttrKind.Bonus)
            {
                var bar = new Rect(r.x + 16f, r.y + 44f + descH + 6f, r.width - 32f, 4f);
                Fill(bar, new Color32(0x5C, 0x5C, 0x5C, 255));
                var b = row.Bonus;
                float part = b.Earned ? 1f : Mathf.Clamp01(b.Value / (float)Mathf.Max(1, b.Needed));
                if (part > 0f) Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), FameFill);
                HudArt.Text(new Rect(bar.x, bar.yMax + 2f, bar.width, 14f), b.Earned ? "Complete" : Mathf.Min(b.Value, b.Needed) + "/" + b.Needed, 14f,
                    b.Earned ? AttrComplete : (Color)new Color32(0x6C, 0x6C, 0x6C, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
            }
            HudArt.Sliced(new Rect(r.x - 5f, r.y - 5f, r.width + 13f, r.height + 16f), "tooltip_shadow");
            HudArt.Sliced(new Rect(r.x - 2f, r.y - 5f, r.width + 6f, r.height + 10f), "tooltip_small_normal");
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
