using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public static class ShopRules
    {
        public static readonly string[] Tabs = { "Deals", "Skins", "Food", "Pets", "Equipment", "Utility", "Forge", "Keys", "Vouchers" };
        public const string Search = "Search";

        public const byte Open = 0, Buy = 1, Voucher = 2, Gift = 3;
        public const byte Received = 4;
        public const string Title = "Shop";
        public const string ConfirmTitle = "Confirm Purchase";
        public const string ConfirmText = "Are you sure that you want to buy this item?";
        public const string ToGiftChest = "Send items to the gift chest";
        public const string Success = "Purchase Successful";
        public const string SentToGiftChest = "Your items have been sent to the Gift Chest!";
        public const string SentToInventory = "Your items have been added to your inventory.";
        public const string SkinBought = "Skin Purchased";
        public const string SkinBoughtText = "{0} has been added to your Wardrobe!";
        public const string GiftText = "Are you sure that you want to buy this item as a gift? Enter the recipient's name below.";
        public const string GiftName = "Account name", GiftRepeat = "Repeat", GiftNoMatch = "doesn't\nmatch";
        public const string SkinGiftedText = "{0} has been sent as a gift!";
        public const string GiftError = "Gift Error";
        public const string GiftNoPlayer = "Player not found.";
        public const string GiftReceivedTitle = "You Got a Gift!";
        public const string GiftReceivedText = "You received <color=#FFB900>{0}</color> from {1}!\nYou can find it in your Wardrobe";
        public const int GiftNameMin = 3;

        public static bool GiftNameOk(string name, string repeat) { return name != null && name.Length >= GiftNameMin && name == repeat; }

        public const string NoGold = "Not enough Gold for purchase.";
        public const string NoFame = "Not enough Fame for purchase.";
        public const string InventoryFull = "You cannot purchase when your inventory is full";
        public const string SoldOut = "Sorry, sold out";
        public const string MaxPurchase = "You have reached the maximum purchase number of this box.";
        public const string MaxPurchaseLeft = "You can purchase only {0} more of this box.";
        public const string WrongFormat = "Wrong purchase format";
        public const string OwnsSkin = "Skin purchase failed. Player already owns skin.";
        public const string SkinLevel = "Player does not meet the skin's class level requirement.";
        public const string Failed = "Purchase Failed";
        public const string PackageText = "This package contains all of the following items.";
        public const string BoxOne = "You will win one\nof the rewards listed below!", BoxTwo = "You will win two\nof the rewards listed below!";
        public const string PackageTip = "Package", BoxTip = "Mystery Box", DetailsTip = "Click for details!";
        public const string Skip = "Click anywhere to skip";
        public const string Pity = "Legendary Loot guaranteed in {0} boxes", PityNext = "Legendary Loot guaranteed in next box";
        public const string VoucherHeader = "Redeem a voucher", ApplyCode = "Apply Code", CodeHint = "Code";
        public const string VoucherText = "Enter the code of your voucher in the box below. Then press 'Apply Code' to redeem the voucher.\nBe aware that some vouchers have limited uses or fixed dates of use.";
        public const string VoucherError = "Voucher Error", NoVoucher = "This voucher doesn't exist.";
        public const int MaxQuantity = 10;

        public static readonly string[] Tiers = { "Legendary", "Epic", "Rare" };

        public static string EndsIn(TimeSpan left)
        {
            if (left.TotalSeconds <= 0) return "Ends in: 0s";
            if (left.TotalDays >= 1) return "Ends in: " + (int)left.TotalDays + "d " + left.Hours + "h";
            return "Ends in: " + left.Hours + "h " + left.Minutes.ToString("00") + "m " + left.Seconds.ToString("00") + "s";
        }

        public static int PercentOff(int was, int now) { return was > now && was > 0 ? (int)((was - now) * 100L / was) : 0; }
    }

    public sealed class ShopItem
    {
        public string Name = "";
        public int Count = 1;
    }

    public sealed class ShopReward
    {
        public string Tier = "";
        public int Pool;
        public double Rate;
        public List<ShopItem> Items { get; } = new List<ShopItem>();
    }

    public enum ShopKind { Item, Package, Box, Skin }

    public sealed class ShopOffer
    {
        public string Id = "", Name = "";
        public ShopKind Kind;
        public List<string> Tabs { get; } = new List<string>();
        public int Gold, Fame, Was;
        public bool Sale, New;
        public int Limit;
        public int Guarantee;
        public DateTime? Ends;
        public uint Color = 0x7a2bc2;
        public int Skin;
        public List<ShopItem> Items { get; } = new List<ShopItem>();
        public List<ShopReward> Rewards { get; } = new List<ShopReward>();

        public bool IsCard { get { return Kind == ShopKind.Package || Kind == ShopKind.Box; } }
        public int Picks { get { return Rewards.Count == 0 ? 0 : Rewards.Max(r => r.Pool) + 1; } }
        public bool InTab(string tab) { return Tabs.Contains(tab); }
        public bool Expired(DateTime nowUtc) { return Ends.HasValue && nowUtc >= Ends.Value; }

        public int MostItems
        {
            get
            {
                if (Kind == ShopKind.Skin) return 0;
                if (Kind != ShopKind.Box) return Items.Sum(i => i.Count);
                return Rewards.GroupBy(r => r.Pool).Sum(g => g.Max(r => r.Items.Sum(i => i.Count)));
            }
        }

        public string Picture
        {
            get
            {
                if (Items.Count > 0) return Items[0].Name;
                var top = Rewards.FirstOrDefault(r => r.Tier == "Legendary") ?? Rewards.FirstOrDefault();
                return top != null && top.Items.Count > 0 ? top.Items[0].Name : "";
            }
        }
    }

    public sealed class ShopCatalogue
    {
        public List<ShopOffer> Offers { get; } = new List<ShopOffer>();
        private readonly Dictionary<string, ShopOffer> byId = new Dictionary<string, ShopOffer>(StringComparer.Ordinal);
        public string SkinsTab = "";
        public List<string> Problems { get; } = new List<string>();

        public ShopOffer Find(string id) { ShopOffer o; return id != null && byId.TryGetValue(id, out o) ? o : null; }

        public void Add(XElement root)
        {
            if (root == null || root.Name != "Shop") return;
            foreach (var e in root.Elements())
            {
                if (e.Name == "Skins") { SkinsTab = (string)e.Attribute("tab") ?? "Skins"; continue; }
                if (e.Name != "Offer") continue;
                var o = Parse(e);
                if (o == null) continue;
                if (byId.ContainsKey(o.Id)) { Problems.Add("offer " + o.Id + " twice"); continue; }
                Offers.Add(o);
                byId[o.Id] = o;
            }
        }

        public ShopOffer AddSkin(int skin, string name, int gold)
        {
            string id = SkinId(skin);
            var had = Find(id);
            if (had != null) return had;
            var o = new ShopOffer { Id = id, Name = name, Kind = ShopKind.Skin, Skin = skin, Gold = gold };
            o.Tabs.Add(SkinsTab == "" ? "Skins" : SkinsTab);
            Offers.Add(o);
            byId[id] = o;
            return o;
        }

        public static string SkinId(int skin) { return "skin:0x" + skin.ToString("x4"); }

        private ShopOffer Parse(XElement e)
        {
            string item = (string)e.Attribute("item");
            var o = new ShopOffer
            {
                Id = (string)e.Attribute("id") ?? item ?? "",
                Name = (string)e.Attribute("name") ?? item ?? "",
                Gold = Int(e, "gold"), Fame = Int(e, "fame"), Was = Int(e, "was"),
                Sale = Int(e, "sale") > 0, New = Int(e, "new") > 0, Limit = Int(e, "limit"), Guarantee = Int(e, "guarantee")
            };
            if (o.Id == "") { Problems.Add("an offer with no id or item"); return null; }
            if ((o.Gold > 0) == (o.Fame > 0)) { Problems.Add("offer " + o.Id + " needs one price, gold or fame"); return null; }
            foreach (var t in ((string)e.Attribute("tab") ?? "").Split(',')) if (t.Trim() != "") o.Tabs.Add(t.Trim());
            string c = ((string)e.Attribute("color") ?? "").TrimStart('#');
            uint color;
            if (c != "" && uint.TryParse(c, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out color)) o.Color = color;
            DateTime ends;
            if (DateTime.TryParse((string)e.Attribute("ends") ?? "", CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out ends)) o.Ends = ends;
            if (item != null) { o.Kind = ShopKind.Item; o.Items.Add(new ShopItem { Name = item, Count = Math.Max(1, Int(e, "count")) }); return o; }
            foreach (var r in e.Elements("Reward"))
            {
                var reward = new ShopReward { Tier = (string)r.Attribute("tier") ?? "", Pool = Int(r, "pool"), Rate = Dbl(r, "rate") };
                foreach (var i in r.Elements("Item")) reward.Items.Add(new ShopItem { Name = i.Value.Trim(), Count = Math.Max(1, Int(i, "count")) });
                if (reward.Items.Count > 0) o.Rewards.Add(reward);
            }
            foreach (var i in e.Elements("Item")) o.Items.Add(new ShopItem { Name = i.Value.Trim(), Count = Math.Max(1, Int(i, "count")) });
            o.Kind = o.Rewards.Count > 0 ? ShopKind.Box : ShopKind.Package;
            if (o.Kind == ShopKind.Package && o.Items.Count == 0) { Problems.Add("offer " + o.Id + " has no items"); return null; }
            if (o.Kind == ShopKind.Box)
                foreach (var pool in o.Rewards.GroupBy(r => r.Pool))
                {
                    double sum = pool.Sum(r => r.Rate);
                    if (Math.Abs(sum - 100.0) > 0.01) Problems.Add("offer " + o.Id + " pool " + pool.Key + " rates add up to " + sum.ToString(CultureInfo.InvariantCulture));
                }
            return o;
        }

        public static List<ShopReward> Roll(ShopOffer box, bool guaranteed, Func<double> pick)
        {
            var won = new List<ShopReward>();
            foreach (var pool in box.Rewards.GroupBy(r => r.Pool).OrderBy(g => g.Key))
            {
                var rows = pool.ToList();
                var legendary = rows.FirstOrDefault(r => r.Tier == "Legendary");
                if (guaranteed && pool.Key == 0 && legendary != null) { won.Add(legendary); continue; }
                double total = rows.Sum(r => r.Rate), at = pick() * total;
                ShopReward chosen = rows[rows.Count - 1];
                foreach (var r in rows) { if (at < r.Rate) { chosen = r; break; } at -= r.Rate; }
                won.Add(chosen);
            }
            return won;
        }

        private static int Int(XElement e, string name)
        {
            int v; return int.TryParse((string)e.Attribute(name) ?? "", NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : 0;
        }

        private static double Dbl(XElement e, string name)
        {
            double v; return double.TryParse((string)e.Attribute(name) ?? "", NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
