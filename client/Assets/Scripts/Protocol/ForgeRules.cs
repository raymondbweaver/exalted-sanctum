using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class ForgeRecipe
    {
        public int Type;
        public string Id = "";
        public bool CanDismantle, CanCraft, Blueprint, Ingredient;
        public int[] Gives = new int[ForgeRules.Materials], Costs = new int[ForgeRules.Materials];
        public int Forgefire;
        public int DismantleForgefire;
        public int Tab = -1;
        public ForgeLabelNeed[] Labels = new ForgeLabelNeed[0];
        public KeyValuePair<int, int>[] Items = new KeyValuePair<int, int>[0];
        public string[] Hide = new string[0];
        public string Description = "";

        public int RequiredCount { get { return Labels.Sum(l => l.Amount) + Items.Sum(i => i.Value); } }

        public static ForgeRecipe Parse(Func<string, string> attr)
        {
            var r = new ForgeRecipe { Type = ForgeRules.Hex(attr("type")), Id = attr("id") ?? "", Description = attr("desc") ?? "" };
            var can = (attr("can") ?? "").Split(',');
            r.CanDismantle = can.Contains("dismantle");
            r.CanCraft = can.Contains("craft");
            r.Blueprint = can.Contains("blueprint");
            r.Ingredient = can.Contains("ingredient");
            r.Gives = ForgeRules.Amounts(attr("gives"));
            r.Costs = ForgeRules.Amounts(attr("costs"));
            r.Forgefire = ForgeRules.Int(attr("forgefire"), 0);
            r.DismantleForgefire = ForgeRules.Int(attr("dismantleForgefire"), 0);
            r.Tab = ForgeRules.Int(attr("tab"), -1);
            r.Labels = (attr("labels") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(ForgeLabelNeed.Parse).ToArray();
            r.Items = (attr("items") ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(s =>
            {
                int at = s.LastIndexOf(':');
                return new KeyValuePair<int, int>(ForgeRules.Hex(at < 0 ? s : s.Substring(0, at)), at < 0 ? 1 : ForgeRules.Int(s.Substring(at + 1), 1));
            }).ToArray();
            r.Hide = (attr("hide") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
            return r;
        }
    }

    public sealed class ForgeLabelNeed
    {
        public string[] AnyOf = new string[0];
        public int Amount = 1;

        public static ForgeLabelNeed Parse(string s)
        {
            int at = s.LastIndexOf(':');
            return new ForgeLabelNeed
            {
                AnyOf = (at < 0 ? s : s.Substring(0, at)).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries),
                Amount = at < 0 ? 1 : ForgeRules.Int(s.Substring(at + 1), 1)
            };
        }

        public bool Matches(string[] labels) { return labels != null && AnyOf.Any(l => Array.IndexOf(labels, l) >= 0); }
    }

    public sealed class ForgeSettings
    {
        public int ForgefireMax = 2000, ForgefireStart = 2000, RechargeMinutes = 72, Recharge = 25;
        public int[] Caps = { 2000, 2000, 2000, 2000 };
        public int DismantleFirePercent = 10;
        public int ChestSlots = 16, ChestSlotsMax = 80;
        public int ChestUpgradeCost = 350, ChestUpgradeSlots = 8;

        public static ForgeSettings Parse(Func<string, string> attr)
        {
            var s = new ForgeSettings();
            s.ForgefireMax = ForgeRules.Int(attr("forgefireMax"), s.ForgefireMax);
            s.ForgefireStart = ForgeRules.Int(attr("forgefireStart"), s.ForgefireMax);
            s.RechargeMinutes = Math.Max(1, ForgeRules.Int(attr("forgefireRechargeMinutes"), s.RechargeMinutes));
            s.Recharge = ForgeRules.Int(attr("forgefireRecharge"), s.Recharge);
            for (int m = 0; m < ForgeRules.Materials; m++) s.Caps[m] = ForgeRules.Int(attr("cap" + ForgeRules.Names[m]), s.Caps[m]);
            s.DismantleFirePercent = ForgeRules.Int(attr("dismantleFirePercent"), s.DismantleFirePercent);
            s.ChestSlots = ForgeRules.Int(attr("chestSlots"), s.ChestSlots);
            s.ChestSlotsMax = Math.Max(s.ChestSlots, ForgeRules.Int(attr("chestSlotsMax"), s.ChestSlotsMax));
            s.ChestUpgradeCost = ForgeRules.Int(attr("chestUpgradeCost"), s.ChestUpgradeCost);
            s.ChestUpgradeSlots = Math.Max(1, ForgeRules.Int(attr("chestUpgradeSlots"), s.ChestUpgradeSlots));
            return s;
        }
    }

    public sealed class ForgeOutcome
    {
        public string Error;
        public int Forgefire;
        public int[] Materials = new int[ForgeRules.Materials];
        public int[] Lost = new int[ForgeRules.Materials];
        public bool Ok { get { return Error == null; } }
    }

    public static class ForgeRules
    {
        public const int Materials = 4;
        public static readonly string[] Names = { "Common", "Rare", "Legendary", "Mythical" };

        public const string Locked = "This Recipe is Locked.";
        public const string NoFire = "Forgefire is insufficient.";
        public const string BadLabels = "Dismantled items do not meet the requirements";
        public const string NoMaterials = "Dismantled items must provide enough Materials of the required type.";
        public const string NeedItems = "This Recipe requires dismantling specific items.";
        public const string CountFormat = "This Recipe requires exactly {0} items.";
        public const string NothingToDismantle = "No items available for dismantling";

        public static int SkinCrystals(int itemTier, bool soulbound)
        {
            if (!soulbound) return 0;
            switch (itemTier)
            {
                case 1: return 1;
                case 2: return 2;
                case 3: return 3;
                case 4: return 5;
                case 5: return 8;
                default: return 0;
            }
        }

        public const int CrystalStack = 20;

        public static int DismantleCost(IList<ForgeRecipe> offered, int feePercent)
        {
            return Math.Max(0, offered.Sum(r => r == null ? 0 : (r.Gives.Sum() > 0 ? r.Forgefire * feePercent / 100 : 0) + r.DismantleForgefire));
        }

        public static ForgeOutcome Dismantle(IList<ForgeRecipe> offered, int[] stored, int[] caps, int forgefire, int feePercent = 0)
        {
            var o = new ForgeOutcome();
            if (offered.Count == 0) { o.Error = NothingToDismantle; return o; }
            if (offered.Any(r => r == null || !r.CanDismantle)) { o.Error = BadLabels; return o; }
            o.Forgefire = DismantleCost(offered, feePercent);
            if (o.Forgefire > forgefire) { o.Error = NoFire; return o; }
            Settle(o, offered, stored, new int[Materials], caps);
            return o;
        }

        public static ForgeOutcome Craft(ForgeRecipe target, bool unlocked, IList<ForgeRecipe> offered, IList<int> offeredTypes, Func<int, string[]> labelsOf,
                                         int[] stored, int[] caps, int forgefire)
        {
            var o = new ForgeOutcome();
            if (target == null || !target.CanCraft || (target.Blueprint && !unlocked)) { o.Error = Locked; return o; }
            int need = target.RequiredCount;
            if (offered.Count != need) { o.Error = need == 0 ? BadLabels : string.Format(CountFormat, need); return o; }
            if (offered.Any(r => r == null || !r.CanDismantle)) { o.Error = BadLabels; return o; }

            var left = Enumerable.Range(0, offeredTypes.Count).ToList();
            foreach (var item in target.Items)
                for (int n = 0; n < item.Value; n++)
                {
                    int at = left.FindIndex(i => offeredTypes[i] == item.Key);
                    if (at < 0) { o.Error = NeedItems; return o; }
                    left.RemoveAt(at);
                }
            var needs = new List<ForgeLabelNeed>();
            foreach (var l in target.Labels) for (int n = 0; n < l.Amount; n++) needs.Add(l);
            if (!Assign(needs, 0, left.Select(i => labelsOf(offeredTypes[i])).ToList(), new bool[left.Count])) { o.Error = BadLabels; return o; }

            o.Forgefire = Math.Max(0, target.Forgefire + offered.Sum(r => r.DismantleForgefire));
            for (int m = 0; m < Materials; m++)
                if (stored[m] + offered.Sum(r => r.Gives[m]) < target.Costs[m]) { o.Error = NoMaterials; return o; }
            if (o.Forgefire > forgefire) { o.Error = NoFire; return o; }
            Settle(o, offered, stored, target.Costs, caps);
            return o;
        }

        private static bool Assign(List<ForgeLabelNeed> needs, int at, List<string[]> labels, bool[] used)
        {
            if (at == needs.Count) return true;
            for (int i = 0; i < labels.Count; i++)
            {
                if (used[i] || !needs[at].Matches(labels[i])) continue;
                used[i] = true;
                if (Assign(needs, at + 1, labels, used)) return true;
                used[i] = false;
            }
            return false;
        }

        private static void Settle(ForgeOutcome o, IList<ForgeRecipe> offered, int[] stored, int[] costs, int[] caps)
        {
            for (int m = 0; m < Materials; m++)
            {
                int total = stored[m] + offered.Sum(r => r.Gives[m]) - costs[m];
                o.Materials[m] = Math.Min(total, Math.Max(caps[m], stored[m] - costs[m]));
                o.Lost[m] = total - o.Materials[m];
            }
        }

        public static int Recharged(int fire, long minutes, ForgeSettings s)
        {
            if (fire >= s.ForgefireMax || minutes <= 0) return fire;
            long add = minutes / s.RechargeMinutes * s.Recharge;
            return (int)Math.Min(s.ForgefireMax, fire + add);
        }

        public static int[] Amounts(string s)
        {
            var v = new int[Materials];
            var parts = (s ?? "").Split(',');
            for (int m = 0; m < Materials && m < parts.Length; m++) v[m] = Int(parts[m], 0);
            return v;
        }

        public static int Int(string s, int fallback)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : fallback;
        }

        public static int Hex(string s)
        {
            if (string.IsNullOrEmpty(s)) return -1;
            s = s.Trim();
            int v;
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return int.TryParse(s.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out v) ? v : -1;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : -1;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
