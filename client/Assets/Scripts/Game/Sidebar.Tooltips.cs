using System.Collections.Generic;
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
            if (mine != null) AddShotRows(rows, mine, info, custom, worn, wornData, tipEnchants, ref big, ref bigExtra, ref bigColor);

            AddAbilityRows(rows, info, worn);
            AddCostRows(rows, info, custom, worn, wornData, wearable, equipped);
            AddProcRows(rows, info);
            if (tipInGiftChest)
            {
                rows.Insert(0, new TipLine("Item rarity can't be shown while the item is in the Gift Chest", Faint));
                rows.Add(new TipLine("Enchantments can't be shown while the item is in the Gift Chest", Faint));
                if (tipGiftEnds != null) rows.Add(new TipLine(tipGiftEnds, Orange));
            }

            var foot = new List<TipLine>();
            AddFootLines(foot, info, custom, me, key, wearable, wrongClass, equipped, inspection);

            TipFootForCheck = string.Join("|", foot.ConvertAll(l => l.Text).ToArray());
            var equipLines = new List<TipLine>();
            foreach (var rb in info.RelativeBoosts) equipLines.Add(new TipLine(RelativeLine(rb), rb.Amount < 0 ? Worse : Better));
            if (info.AbilityDiscount < 0.999f) equipLines.Add(new TipLine("Ability costs " + Mathf.RoundToInt((1f - info.AbilityDiscount) * 100f) + "% less", Better));
            var bonuses = new List<TipLine>();
            AddEquipBonuses(bonuses, info, worn);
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

        private static void AddEquipBonuses(List<TipLine> bonuses, ObjectInfo info, ObjectInfo worn)
        {
            var ordered = new List<KeyValuePair<int, int>>(info.EquipBonuses);
            ordered.Sort((p, q) => EquipRank(p.Key).CompareTo(EquipRank(q.Key)));
            foreach (var b in ordered)
            {
                int wornAmount = 0;
                if (worn != null) foreach (var o in worn.EquipBonuses) if (o.Key == b.Key) wornAmount = o.Value;
                bonuses.Add(new TipLine((b.Value > 0 ? "+" : "") + b.Value + " " + BonusName(b.Key), b.Value < 0 ? Worse : Against(b.Value, wornAmount, worn != null)));
            }
        }

        private void AddFootLines(List<TipLine> foot, ObjectInfo info, ItemDataInfo custom, WorldObject me, KeyCode key, bool wearable, bool wrongClass, bool equipped, bool inspection)
        {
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
        }

        private void AddProcRows(List<TipLine> rows, ObjectInfo info)
        {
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
        }

        private void AddCostRows(List<TipLine> rows, ObjectInfo info, ItemDataInfo custom, ObjectInfo worn, ItemDataInfo wornData, bool wearable, bool equipped)
        {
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
        }

        private void AddAbilityRows(List<TipLine> rows, ObjectInfo info, ObjectInfo worn)
        {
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
        }

        private void AddShotRows(List<TipLine> rows, ProjectileInfo mine, ObjectInfo info, ItemDataInfo custom, ObjectInfo worn, ItemDataInfo wornData, List<int> tipEnchants, ref string big, ref string bigExtra, ref Color bigColor)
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
