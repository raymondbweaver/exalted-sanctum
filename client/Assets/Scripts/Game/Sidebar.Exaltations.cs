using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool exaltWindow;
        private float exaltOpenedAt = -100f;

        private static readonly Color32 ExaltBlue = new Color32(0x00, 0x95, 0xFF, 255);
        private static readonly Color32 ExaltNormal = new Color32(0x0F, 0x6B, 0xB1, 255);
        private static readonly Color32 ExaltMaxed = new Color32(0x7A, 0xC1, 0x42, 255);
        private static readonly Color32 ExaltSlotBack = new Color32(0x2E, 0x2E, 0x2E, 255);
        private static readonly Color32 ExaltSlotMaxed = new Color32(0x1E, 0x3A, 0x6C, 255);
        private static readonly Color32 ExaltLabel = new Color32(0xBC, 0xBC, 0xBC, 255);
        private static readonly Color32 ExaltPanelBack = new Color32(0x2D, 0x2D, 0x2D, 255);
        private static readonly Color32 ExaltStepOff = new Color32(0x80, 0x80, 0x80, 255);
        private const float ExaltSlotsTop = 224f;

        private void ToggleExaltations()
        {
            exaltWindow = !exaltWindow;
            if (exaltWindow) { attrWindow = petOverview = false; exaltOpenedAt = Time.unscaledTime; }
        }

        private int ExaltLevel(WorldObject me, int stat)
        {
            var s = data.Exaltations.Stats[stat];
            int bonus = Stat(me, (StatsType)Exaltation.BonusStat[stat]);
            return s == null || s.Bonus <= 0 ? 0 : bonus / s.Bonus;
        }

        private sealed class ExaltNow
        {
            public int[] Levels;
            public int Sum, All, Armor, Weapon, State;
            public string Class, ArmorGroup, WeaponGroup, ArmorClasses, WeaponClasses;
            public int ClassType, ArmorSlot, WeaponSlot;
            public float Progress(int i)
            {
                switch (i)
                {
                    case 0: return Mathf.Min(4f, Sum / 8f);
                    case 1: return Mathf.Min(4, All);
                    case 2: return Armor;
                    default: return Weapon;
                }
            }
            public static int Steps(int i) { return i < 2 ? 4 : 5; }
        }

        private ExaltNow ExaltNumbers(WorldObject me)
        {
            var n = new ExaltNow { Levels = Enumerable.Range(0, Exaltation.StatCount).Select(i => ExaltLevel(me, i)).ToArray() };
            n.Sum = n.Levels.Sum(); n.All = Exaltation.AllStats(n.Levels);
            n.State = Stat(me, (StatsType)Exaltation.ProficiencyStat);
            n.Armor = Exaltation.ArmorLevel(n.State); n.Weapon = Exaltation.WeaponLevel(n.State);
            NameExaltGroups(n, me.Info);
            return n;
        }

        private static void NameExaltGroups(ExaltNow n, ObjectInfo cls)
        {
            int[] slots = cls != null ? cls.SlotTypes : new int[0];
            int armor = slots.Length > 2 ? slots[2] : 0, weapon = slots.Length > 0 ? slots[0] : 0;
            n.Class = cls != null ? cls.Id : "Class";
            n.ClassType = cls != null ? cls.Type : 0; n.ArmorSlot = armor; n.WeaponSlot = weapon;
            n.ArmorGroup = Exaltation.ArmorGroup(armor);
            n.ArmorClasses = armor == 14 ? "Robe-armored" : Exaltation.ArmorName(armor);
            n.WeaponGroup = Exaltation.WeaponGroup(weapon);
            n.WeaponClasses = weapon == 17 ? "Stave" : Exaltation.WeaponName(weapon);
        }

        private float ExaltFade(int row)
        {
            float t = Time.unscaledTime - exaltOpenedAt;
            return Mathf.Clamp01((t - 0.05f - row * 0.07f) / 0.2f);
        }

        private static void ExaltCover(Rect r, float alpha)
        {
            if (alpha < 1f) Fill(new Rect(r.x - 1f, r.y - 1f, r.width + 2f, r.height + 2f), new Color(ExaltPanelBack.r / 255f, ExaltPanelBack.g / 255f, ExaltPanelBack.b / 255f, 1f - alpha));
        }

        private void DrawExaltWindow(WorldObject me, Vector2 mouse, Event e, GUIStyle text)
        {
            var table = data.Exaltations;
            var w = AttrWindow;
            Fill(new Rect(w.x + 4f, w.y + 4f, w.width - 8f, w.height - 8f), new Color32(0x33, 0x33, 0x33, 255));
            HudArt.Sliced(w, "side_back_exaltation");
            HudArt.Text(new Rect(w.x, w.y + 7f, w.width, 36f), "Exaltations", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            var now = ExaltNumbers(me);
            var levels = now.Levels;

            var strip = new Rect(w.x + 2f, w.y + 42f, w.width - 4f, 96f);
            Fill(strip, new Color32(0x24, 0x24, 0x26, 255));
            DrawExaltTotal(me, new Rect(strip.x + 8f, strip.y, strip.width - 16f, 18f), strip.center.x - 110f, strip.y + 17f, 42f, 2f);

            float ox = w.center.x - 110f, oy = w.y + 75f;
            int milestone = DrawExaltOverview(now, ox, oy, new[] { 0f, 52f, 114f, 176f }, new[] { 104f, 166f }, mouse);

            var rewardRect = new Rect(w.x + 8f, w.y + 144f, 224f, 50f);
            bool rewardHover = DrawExaltReward(me, rewardRect, levels, now.State, mouse, e);
            ExaltCover(rewardRect, ExaltFade(-1));
            HudArt.Text(new Rect(w.x + 8f, w.y + 197f, 224f, 24f), "Stat Bonuses", 24f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);

            int hover = -1;
            for (int row = 0; row < Exaltation.StatCount; row++)
            {
                int stat = Exaltation.PanelOrder[row];
                var s = table.Stats[stat];
                float fade = ExaltFade(row);
                var r = new Rect(w.center.x - 112f, w.y + ExaltSlotsTop + row * 45f + (1f - fade) * 16f, 224f, 42f);
                int level = levels[stat], done = Stat(me, (StatsType)(Exaltation.ProgressStat0 + stat));
                bool maxed = level >= table.MaxLevel;
                HudArt.Sliced(r, "attributes_stats_list_dynamic", maxed ? ExaltSlotMaxed : ExaltSlotBack);
                ObjectInfo potion;
                if (data.ObjectsById.TryGetValue(Exaltation.Potions[stat], out potion)) Icon(new Rect(r.x + 4f, r.y + 2f, 24f, 24f), potion.Type, null, -1, true);
                HudArt.Text(new Rect(r.x + 28f, r.y + 6f, 125f, 18f), Exaltation.Short[stat] + " " + level + "/" + table.MaxLevel, 18f, ExaltLabel, TextAnchor.MiddleLeft, HudArt.Look.Plain);
                int from = table.Needed(Mathf.Min(level, table.MaxLevel - 1)), next = table.Needed(Mathf.Min(level + 1, table.MaxLevel));
                var countRect = new Rect(r.xMax - 36f - 64f, r.y + 6f, 64f, 18f);
                HudArt.Text(countRect, Mathf.Clamp(done - from, 0, next - from) + "/" + (next - from), 14f, ExaltLabel, TextAnchor.MiddleRight, HudArt.Look.Plain);
                var icon = ExaltDungeonIcon(s);
                if (icon != null)
                {
                    var iconRect = new Rect(r.xMax - 28f, r.y + 2f, 24f, 24f);
                    GuiBatch.DrawTexture(iconRect, icon.texture, ScaleMode.ScaleToFit);
                }
                var bar = new Rect(r.x + 8f, r.y + 27.5f, r.width - 16f, 7f);
                Fill(bar, new Color32(0x20, 0x20, 0x20, 255));
                float part = maxed ? 1f : Mathf.Clamp01((done - table.Needed(level)) / (float)Mathf.Max(1, next - table.Needed(level)));
                if (part > 0f) Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), maxed ? ExaltMaxed : ExaltNormal);
                ExaltCover(r, fade);
                if (fade >= 1f && r.Contains(mouse)) hover = stat;
            }
            if (hover >= 0) DrawExaltTooltip(hover, levels[hover], Stat(me, (StatsType)(Exaltation.ProgressStat0 + hover)), mouse);
            if (hover < 0 && milestone >= 0) DrawExaltMilestoneTip(now, milestone, mouse);
            else if (hover < 0 && rewardHover) DrawExaltRewardTip(me, mouse, text);
        }

        private void DrawExaltTotal(WorldObject me, Rect labels, float barsX, float barsY, float barWidth, float gap)
        {
            int total = Stat(me, (StatsType)Exaltation.TotalStat), most = data.PlayableClasses().Count * Exaltation.StatCount * data.Exaltations.MaxLevel;
            HudArt.Text(new Rect(labels.x, labels.y, 120f, labels.height), "Total Progress", 18f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(labels.xMax - 110f, labels.y, 110f, labels.height), total + "/" + most, 18f, ExaltBlue, TextAnchor.MiddleRight, HudArt.Look.Plain);
            float fifth = most / 5f;
            for (int i = 0; i < 5; i++)
            {
                var bar = new Rect(barsX + i * (barWidth + gap), barsY, barWidth, 7f);
                Fill(bar, new Color32(0x46, 0x46, 0x46, 255));
                float full = fifth <= 0f ? 0f : Mathf.Clamp01((total - i * fifth) / fifth);
                if (full > 0f) Fill(new Rect(bar.x, bar.y, bar.width * full, bar.height), ExaltBlue);
            }
        }

        private int DrawExaltOverview(ExaltNow now, float ox, float oy, float[] at, float[] dividers, Vector2 mouse)
        {
            var grey = new Color32(0x92, 0x92, 0x92, 255);
            HudArt.Text(new Rect(ox + at[0], oy, 95f, 14f), now.Class, 14f, grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            HudArt.Text(new Rect(ox + at[2], oy, 52f, 14f), now.ArmorGroup, 14f, grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            HudArt.Text(new Rect(ox + at[3], oy, 52f, 14f), now.WeaponGroup, 14f, grey, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            string[] bonus = { "+" + Exaltation.XpPercent(now.Levels) + "%", "+" + (Exaltation.DamagePerMille(now.Levels) - 1000) / 10f + "%",
                               now.Armor > 0 ? "-" + now.Armor * Exaltation.InCombatMsPerLevel / 1000f + "s" : "0s", "+" + now.Weapon * Exaltation.LootPercentPerLevel + "%" };
            string[] kind = { "XP", "DMG", "IC", "DR" };
            foreach (var d in dividers) Fill(new Rect(ox + d, oy + 12.5f, 2f, 44f), new Color32(0x46, 0x46, 0x46, 255));
            int hovered = -1;
            for (int i = 0; i < 4; i++)
            {
                var m = new Rect(ox + at[i], oy + 12.5f, 44f, 44f);
                string frame = ExaltNow.Steps(i) == 4 ? "radialProgress_4" : "radialProgress_5";
                HudArt.Draw(m, frame);
                Fill(new Rect(m.x + 6f, m.y + 6f, 32f, 32f), new Color32(0x18, 0x18, 0x18, 255));
                var fill = RadialPart(frame, now.Progress(i) / ExaltNow.Steps(i));
                if (fill != null) { var old = GUI.color; GUI.color = ExaltBlue; GuiBatch.DrawTexture(m, fill); GUI.color = old; }
                HudArt.Text(new Rect(m.x, m.center.y - 2f - 7f, m.width, 14f), bonus[i], 14f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
                HudArt.Text(new Rect(m.x, m.center.y + 8f - 7f, m.width, 14f), kind[i], 12f, new Color32(0xFF, 0xBF, 0x00, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain, 9f);
                if (m.Contains(mouse)) hovered = i;
            }
            return hovered;
        }

        private readonly Dictionary<string, Texture2D> radialParts = new Dictionary<string, Texture2D>();

        private Texture2D RadialPart(string sprite, float fraction)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(fraction * 64f), 0, 64);
            if (step == 0) return null;
            string key = sprite + step;
            Texture2D part;
            if (radialParts.TryGetValue(key, out part)) return part;
            var source = HudArt.Texture(sprite);
            if (source == null) return null;
            var pixels = source.GetPixels32();
            int w = source.width, h = source.height;
            float limit = step / 64f * Mathf.PI * 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = Mathf.Atan2(x + 0.5f - w / 2f, y + 0.5f - h / 2f);
                    if (a < 0f) a += Mathf.PI * 2f;
                    var p = pixels[y * w + x];
                    pixels[y * w + x] = a <= limit ? new Color32(255, 255, 255, p.a) : new Color32(255, 255, 255, 0);
                }
            part = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = source.filterMode, wrapMode = TextureWrapMode.Clamp };
            part.SetPixels32(pixels);
            part.Apply();
            radialParts[key] = part;
            return part;
        }

        private void DrawExaltBox(WorldObject me)
        {
            var now = ExaltNumbers(me);
            var r = new Rect(AttrBox.xMax - 230f, AttrBox.y, 230f, 158f);
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 2f, r.width - 32f, 30f), "Attributes", 21f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            Fill(new Rect(r.x, r.y + 30f, r.width, r.height - 30f), new Color32(0x2D, 0x2D, 0x2D, 255));
            HudArt.Text(new Rect(r.x + 16f, r.y + 30f, r.width - 32f, 28f), "Click to get an Overview!", 16f, new Color32(0x5D, 0x5D, 0x5D, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            DrawExaltTotal(me, new Rect(r.x + 16f, r.y + 60f, r.width - 32f, 14f), r.x + 16f, r.y + 75f, 38f, 2f);
            DrawExaltOverview(now, r.x + 15f, r.y + 91f,new[] { 0f, 48f, 102f, 156f }, new[] { 96f, 150f }, new Vector2(-9999f, -9999f));
            TooltipFrame(r);
        }

        private bool DrawExaltReward(WorldObject me, Rect r, int[] levels, int state, Vector2 mouse, Event e)
        {
            var table = data.Exaltations;
            HudArt.Sliced(r, "attributes_stats_list_dynamic", ExaltSlotBack);
            int reward = Exaltation.Reward(state);
            string goal, pictureId = null;
            if (reward == Exaltation.ClassReward)
            {
                pictureId = string.Format(table.ClassSkin, me.Info != null ? me.Info.Id : "");
                goal = "Complete <color=#0095ff>" + Mathf.Max(0, Exaltation.StatCount * table.MaxLevel - levels.Sum()) + "</color> more Stat Bonuses";
            }
            else if (reward < table.Rewards.Count)
            {
                pictureId = table.Rewards[reward].PetSkin;
                goal = "Complete <color=#0095ff>" + table.Rewards[reward].Count + "</color> total Exaltations";
            }
            else goal = "Completed";
            ObjectInfo info;
            var picture = pictureId != null && data.ObjectsById.TryGetValue(pictureId, out info) ? world.PictureOfInfo(info) : null;
            var pictureRect = new Rect(r.x + 6f, r.center.y - 24f, 48f, 48f);
            if (picture != null) GuiBatch.DrawTexture(pictureRect, picture.texture, ScaleMode.ScaleToFit);
            if (Exaltation.Claimable(state))
            {
                var b = new Rect(r.xMax - 160f, r.center.y - 16f, 150f, 32f);
                HudArt.Sliced(b, "button_primary");
                if (b.Contains(mouse)) HudArt.Sliced(b, "button_hover");
                HudArt.Text(b, "Claim Reward", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                if (e.type == EventType.MouseDown && e.button == 0 && b.Contains(mouse)) { host.Send(new ClaimExaltationRewardPacket()); e.Use(); }
                return picture != null && pictureRect.Contains(mouse);
            }
            HudArt.Text(new Rect(r.x + 58f, r.center.y - 12f, 165f, 14f), "Next Reward", 14f, new Color32(0x7D, 0x7D, 0x7D, 255), TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x + 58f, r.center.y + 2f, 165f, 18f), "<color=#dbdbdb>" + goal + "</color>", 14f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain, 10f);
            return picture != null && pictureRect.Contains(mouse);
        }

        private void DrawExaltRewardTip(WorldObject me, Vector2 mouse, GUIStyle text)
        {
            var table = data.Exaltations;
            int reward = Exaltation.Reward(Stat(me, (StatsType)Exaltation.ProficiencyStat));
            string id = reward == Exaltation.ClassReward ? string.Format(table.ClassSkin, me.Info != null ? me.Info.Id : "") + " Skin"
                : reward < table.Rewards.Count ? table.Rewards[reward].PetSkin : null;
            ObjectInfo item;
            if (id != null && data.ObjectsById.TryGetValue(id, out item)) DrawItemTooltip(item.Type, null, mouse, text);
        }

        private Rect ExaltTipRect(Vector2 mouse, float width, float height)
        {
            return new Rect(mouse.x - 15f - width, Mathf.Clamp(mouse.y + 15f, 8f, Height - height - 8f), width, height);
        }

        private void DrawExaltTrack(Rect r, int steps, float progress, string[] labels, bool maxed, Sprite startIcon)
        {
            float first = steps == 4 ? 69f : 59f, gap = steps == 4 ? 54f : 44f, barWidth = steps == 4 ? 52f : 42f, barStart = steps == 4 ? 15f : 16f;
            for (int i = 0; i < steps; i++)
            {
                var bar = new Rect(r.x + barStart + i * (barWidth + 2f), r.y + 16.5f, barWidth, 7f);
                Fill(bar, new Color32(0x46, 0x46, 0x46, 255));
                float part = Mathf.Clamp01(progress - i);
                if (part > 0f) Fill(new Rect(bar.x, bar.y, bar.width * part, bar.height), maxed ? ExaltMaxed : ExaltNormal);
            }
            if (startIcon != null) GuiBatch.DrawTexture(new Rect(r.x + 4f, r.y + 8f, 24f, 24f), startIcon.texture, ScaleMode.ScaleToFit);
            else HudArt.Draw(new Rect(r.x + 16f - 12f, r.y + 8f, 24f, 24f), "step_00", ExaltBlue);
            for (int i = 0; i < steps; i++)
            {
                bool reached = progress >= i + 1;
                var at = new Rect(r.x + first + i * gap - 12f, r.y + 8f, 24f, 24f);
                HudArt.Draw(at, reached ? "step_active" : "step_inactive");
                HudArt.Draw(at, "step_0" + (i + 1));
                HudArt.Text(new Rect(at.center.x - 18f, at.y + 25f, 36f, 14f), labels[i], 14f, reached ? Color.white : (Color)ExaltStepOff, TextAnchor.MiddleCenter, HudArt.Look.Plain);
            }
        }

        private static string TipGrey(string text) { return "<color=#8c8c8c>" + text + "</color>"; }

        private Sprite ExaltDungeonIcon(ExaltationStat s)
        {
            var first = s != null ? s.Dungeons.FirstOrDefault(d => d.IconSheet.Length > 0) : null;
            return first != null ? sheets.Get(first.IconSheet, first.IconIndex) : null;
        }

        private void DrawExaltMilestoneTip(ExaltNow now, int i, Vector2 mouse)
        {
            var group = i >= 2 ? ExaltGroup(now, i == 2) : null;
            if (group != null) RefreshExaltClasses();
            const string gold = "<color=#d9a40a>";
            int steps = ExaltNow.Steps(i), level = Mathf.Min(steps, Mathf.FloorToInt(now.Progress(i) + 0.0001f));
            string head, goal, text, bonus = null;
            string[] labels;
            switch (i)
            {
                case 0:
                    head = "Fast Learner"; goal = level >= steps ? "Completed" : "Achieve " + (8 * (level + 1) - now.Sum) + " " + now.Class + " Stat Bonuses";
                    text = now.Class + " class receives " + gold + "extra XP</color>.";
                    labels = new[] { "+5%", "+10%", "+15%", "+20%" };
                    bonus = "Achieve ALL " + now.Class + " Exaltations to unlock\nthe <color=#ffbf00>Exalted " + now.Class + " Skin</color> and\nthe <color=#ffbf00>" + now.Class + " Golden Statue</color> in the Vault";
                    break;
                case 1:
                    head = "Mastery"; goal = level >= steps ? "Completed" : "Achieve " + (now.All + 1) + " Stat Bonuses on all stats on " + now.Class;
                    text = now.Class + " class inflicts " + gold + "more Damage</color> to enemies.";
                    labels = new[] { "+2.5%", "+5%", "+7.5%", "+10%" };
                    break;
                case 2:
                    head = "Armor Proficiency"; goal = level >= steps ? "Completed" : "Achieve " + (now.Armor + 1) + " Stat Bonuses on all stats for " + now.ArmorClasses + " classes";
                    text = now.ArmorClasses + " classes disengage faster from the " + gold + "In Combat</color> condition.";
                    labels = new[] { "-0.2s", "-0.4s", "-0.6s", "-0.8s", "-1s" };
                    break;
                default:
                    head = "Weapon Proficiency"; goal = level >= steps ? "Completed" : "Achieve " + (now.Weapon + 1) + " Stat Bonuses on all stats for " + now.WeaponClasses + " classes";
                    text = now.WeaponClasses + " classes receive " + gold + "bonus loot drop</color> chances.";
                    labels = new[] { "+5%", "+10%", "+15%", "+20%", "+25%" };
                    break;
            }
            const float width = 250f, inner = 230f;
            goal = goal.ToUpperInvariant();
            float goalH = HudArt.Height(goal, 14f, inner), textH = HudArt.Height(text, 14f, inner), bonusH = bonus != null ? 18f + 6f + HudArt.Height(bonus, 14f, inner) : 0f;
            float height = 30f + 4f + goalH + 4f + 55f + 4f + textH + (bonus != null ? 4f + 2f + 4f + bonusH : 0f) + 8f;
            if (group != null && group.Count > 0) height += 2f + 4f + 14f + group.Count * 34f + 4f;
            var r = ExaltTipRect(mouse, width, height);
            Fill(r, new Color32(0x2D, 0x2D, 0x2D, 255));
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            HudArt.Text(new Rect(r.x + 8f, r.y - 2f, r.width - 16f, 30f), head, 21f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x + 8f, r.y - 2f, r.width - 16f, 30f), level + "/" + steps, 21f, ExaltBlue, TextAnchor.MiddleRight, HudArt.Look.Plain);
            float y = r.y + 34f;
            HudArt.Text(new Rect(r.x + 10f, y, inner, goalH), goal, 14f, Color.white, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            y += goalH + 4f;
            DrawExaltTrack(new Rect(r.x, y + 2f, width, 55f), steps, now.Progress(i), labels, false, null);
            y += 55f + 4f;
            HudArt.Text(new Rect(r.x + 10f, y, inner, textH), TipGrey(text), 14f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            y += textH + 4f;
            if (bonus != null)
            {
                Fill(new Rect(r.x + 10f, y, inner, 2f), Color.black);
                y += 6f;
                HudArt.Text(new Rect(r.x + 10f, y, inner, 18f), "Bonus", 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(r.x + 10f, y + 24f, inner, bonusH - 24f), "<color=#0095ff>" + bonus + "</color>", 14f, Color.white, TextAnchor.UpperCenter, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            }
            if (group != null && group.Count > 0) DrawExaltClasses(new Rect(r.x + 10f, y, inner, r.yMax - y), group, now);
            TooltipFrame(r);
        }

        private Dictionary<int, int[]> exaltClassLevels = new Dictionary<int, int[]>();
        private bool exaltClassesFetching;
        private float exaltClassesAt = -100f;

        private void RefreshExaltClasses()
        {
            if (exaltClassesFetching || CallApi == null || Time.unscaledTime - exaltClassesAt < 5f) return;
            exaltClassesFetching = true; exaltClassesAt = Time.unscaledTime;
            CallApi((api, guid, pw) => api.GetExaltationLevels(guid, pw), (result, error) =>
            {
                exaltClassesFetching = false;
                if (error == null) exaltClassLevels = (Dictionary<int, int[]>)result;
            });
        }

        private List<ObjectInfo> ExaltGroup(ExaltNow now, bool armor)
        {
            int slot = armor ? now.ArmorSlot : now.WeaponSlot, at = armor ? 2 : 0;
            return data.PlayableClasses().Where(c => c.SlotTypes.Length > at && c.SlotTypes[at] == slot).ToList();
        }

        private void DrawExaltClasses(Rect area, List<ObjectInfo> group, ExaltNow now)
        {
            float y = area.y;
            Fill(new Rect(area.x, y, area.width, 2f), Color.black);
            y += 6f;
            string[] head = { "ATT", "DEF", "SPD", "DEX", "VIT", "WIS", "HP", "MP" };
            var grey = new Color32(0xBF, 0xBF, 0xBF, 255);
            for (int k = 0; k < 8; k++)
                HudArt.Text(new Rect(area.x + 39f + k * 23.5f, y, 21.5f, 14f), head[k], 14f, grey, TextAnchor.MiddleCenter, HudArt.Look.Plain, 10f);
            y += 16f;
            int max = data.Exaltations.MaxLevel;
            for (int row = 0; row < group.Count; row++)
            {
                var c = group[row];
                var back = new Rect(area.x, y, area.width, 32f);
                Fill(back, row % 2 == 0 ? new Color32(0x76, 0x76, 0x76, 0xCC) : new Color32(0x76, 0x76, 0x76, 0x66));
                Icon(new Rect(back.x, y, 32f, 32f), c.Type, null, -1, true);
                int[] levels;
                if (c.Type == now.ClassType) levels = now.Levels;
                else if (!exaltClassLevels.TryGetValue(c.Type, out levels)) levels = new int[Exaltation.StatCount];
                for (int k = 0; k < 8; k++)
                {
                    int lv = Mathf.Min(max, levels[Exaltation.PanelOrder[k]]);
                    HudArt.Text(new Rect(back.x + 39f + k * 23.5f, y + 9f, 21.5f, 14f), lv + "/" + max, 14f, lv >= max ? ExaltMaxed : (Color)Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 9f);
                }
                y += 34f;
            }
        }

        private void DrawExaltTooltip(int stat, int level, int done, Vector2 mouse)
        {
            var table = data.Exaltations;
            var s = table.Stats[stat];
            if (s == null) return;
            bool maxed = level >= table.MaxLevel;
            string where = string.Join(" or ", s.Dungeons.Where(d => d.Requires.Length == 0).Select(d => "<color=#ffffff>\"" + d.Name + "\"</color>").Distinct().ToArray());
            string info = maxed ? "You completed all challenges and have <color=#0095ff>Exalted " + s.Name + "</color>!"
                : "Complete <color=#ffffff>" + (table.Needed(level + 1) - done) + "</color> more " + where + " to permanently increase <color=#ffbf00>" + s.Name + " by " + s.Bonus + "</color>";
            const float width = 250f, inner = 230f;
            float infoH = HudArt.Height(info, 14f, inner);
            float height = 30f + 4f + infoH + 4f + 2f + 4f + 50f + 8f;
            var r = ExaltTipRect(mouse, width, height);
            Fill(r, new Color32(0x2D, 0x2D, 0x2D, 255));
            Fill(new Rect(r.x, r.y, r.width, 30f), new Color32(0x1F, 0x1F, 0x21, 255));
            ObjectInfo potion;
            if (data.ObjectsById.TryGetValue(Exaltation.Potions[stat], out potion)) Icon(new Rect(r.x + 4f, r.y + 4f, 20f, 20f), potion.Type, null, -1, true);
            HudArt.Text(new Rect(r.x + 28f, r.y - 2f, r.width - 36f, 30f), Exaltation.Short[stat], 21f, Color.white, TextAnchor.MiddleLeft, HudArt.Look.Plain);
            HudArt.Text(new Rect(r.x + 28f, r.y - 2f, r.width - 36f, 30f), "+" + s.Bonus, 21f, ExaltBlue, TextAnchor.MiddleRight, HudArt.Look.Plain);
            float y = r.y + 34f;
            HudArt.Text(new Rect(r.x + 10f, y, inner, infoH), TipGrey(info), 14f, Color.white, TextAnchor.UpperLeft, HudArt.Look.Plain, 0f, FontStyle.Normal, true);
            y += infoH + 4f;
            Fill(new Rect(r.x + 10f, y, inner, 2f), Color.black);
            y += 6f;
            float progress = level;
            if (!maxed) progress += Mathf.Clamp01((done - table.Needed(level)) / (float)Mathf.Max(1, table.Needed(level + 1) - table.Needed(level)));
            var labels = Enumerable.Repeat("+" + s.Bonus, table.MaxLevel).ToArray();
            DrawExaltTrack(new Rect(r.x, y, width, 50f), table.MaxLevel, progress, labels, maxed, ExaltDungeonIcon(s));
            TooltipFrame(r);
        }

    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
