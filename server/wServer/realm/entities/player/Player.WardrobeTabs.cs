using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private int[] graveChoice = new int[WardrobeTabRules.Tiers];
        private HashSet<int> gravesOwned = new HashSet<int>();
        public int TitleA { get; private set; }
        public int TitleB { get; private set; }

        private sealed class TabsOutcome
        {
            public Database.WardrobeTabsRow Row;
            public string Error, Message = "";
            public int Left = -1;
        }

        private void LoadWardrobeTabs(PlayerPreload pre)
        {
            var row = pre.WardrobeTabs;
            if (row == null) return;
            var table = Manager.GameData.Wardrobe;
            gravesOwned = row.Graves;
            graveChoice = ChoiceOf(table, row);
            TitleA = row.TitleA;
            TitleB = row.TitleB;
        }

        private static int[] ChoiceOf(WardrobeTabTable table, Database.WardrobeTabsRow row)
        {
            return row.Choice ?? (row.Theme.Length > 0 ? table.ThemeChoice(row.Theme, row.Graves, null) : null) ?? new int[WardrobeTabRules.Tiers];
        }

        private void ExportTitleStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.TitleA] = StatBox.Int(TitleA);
            stats[StatsType.TitleB] = StatBox.Int(TitleB);
        }

        public void WardrobeTabs(WardrobeTabsRequestPacket req)
        {
            var table = Manager.GameData.Wardrobe;
            var acc = Client.Account;
            int accId = AccountId;
            byte mode = req.Mode;
            if (mode != WardrobeTabRules.List && mode != WardrobeTabRules.FavouriteTitle && !AtWardrobe) { SendTabs(mode, WardrobeTabRules.Refused, "You can only change this at the Wardrobe.", null); return; }
            string theme = (req.Theme ?? "").Trim();
            if (mode == WardrobeTabRules.ChooseTheme && theme != "" && !table.Graves.ContainsKey(theme)) { SendTabs(mode, WardrobeTabRules.Refused, "That is not a gravestone theme.", null); return; }
            if (mode < WardrobeTabRules.List || mode > WardrobeTabRules.ChooseTier) { SendTabs(mode, WardrobeTabRules.Refused, "Unknown request.", null); return; }
            int a = req.TitleA, b = req.TitleB;
            var stone = table.Stone(req.Stone);
            int? price = stone != null ? table.PriceOf(stone.Type) : null;
            DatabaseStep(db =>
            {
                var o = new TabsOutcome { Row = db.ReadWardrobeTabs(accId) };
                if (mode == WardrobeTabRules.BuyGrave)
                {
                    if (stone == null) { o.Error = "That is not a gravestone."; return o; }
                    if (table.OwnsStone(o.Row.Graves, stone.Type)) { o.Error = "You already own this gravestone."; return o; }
                    if (price == null) { o.Error = "This gravestone is not for sale."; return o; }
                    o.Left = db.BuyGrave(acc, stone.Type, price.Value);
                    if (o.Left == -2) { o.Left = -1; o.Error = "You already own this gravestone."; return o; }
                    if (o.Left < 0) { o.Error = "You do not have enough Gold."; return o; }
                    o.Row.Graves.Add(stone.Type);
                    o.Message = stone.Name + " has been added to your Wardrobe!";
                }
                else if (mode == WardrobeTabRules.ChooseTheme)
                {
                    if (!table.OwnsTheme(o.Row.Graves, theme)) { o.Error = "You do not own this gravestone."; return o; }
                    o.Row.Choice = table.ThemeChoice(theme, o.Row.Graves, ChoiceOf(table, o.Row));
                    db.SetGraveChoice(accId, o.Row.Choice);
                }
                else if (mode == WardrobeTabRules.ChooseTier)
                {
                    if (stone == null) { o.Error = "That is not a gravestone."; return o; }
                    if (!table.OwnsStone(o.Row.Graves, stone.Type)) { o.Error = "You do not own this gravestone."; return o; }
                    o.Row.Choice = table.TierChoice(stone.Type, ChoiceOf(table, o.Row));
                    db.SetGraveChoice(accId, o.Row.Choice);
                }
                else if (mode == WardrobeTabRules.ChooseTitle)
                {
                    string why;
                    if (!WardrobeTabRules.CanWear(table.Title(a), table.Title(b), a, b, o.Row.Owned, out why)) { o.Error = why; return o; }
                    db.SetTitle(accId, a, b);
                    o.Row.TitleA = a;
                    o.Row.TitleB = b;
                }
                else if (mode == WardrobeTabRules.FavouriteTitle)
                {
                    var t = table.Title(a);
                    if (t == null) { o.Error = "That is not a title."; return o; }
                    if (b != 0 && !t.Free && !o.Row.Owned.Contains(t.Type)) { o.Error = "You do not own the title " + t.Name + "."; return o; }
                    o.Row.Favourites = db.SetFavouriteTitle(accId, t.Type, b != 0);
                }
                return o;
            }, (o, err) =>
            {
                if (Client.Player != this || Owner == null) return;
                if (err != null) { SendTabs(mode, WardrobeTabRules.Refused, "The change could not be saved.", null); return; }
                if (o.Left >= 0) { Credits = acc.Credits = o.Left; UpdateCount++; }
                if (o.Error != null) { SendTabs(mode, WardrobeTabRules.Refused, o.Error, o.Row); return; }
                gravesOwned = o.Row.Graves;
                graveChoice = ChoiceOf(Manager.GameData.Wardrobe, o.Row);
                if (TitleA != o.Row.TitleA || TitleB != o.Row.TitleB) { TitleA = o.Row.TitleA; TitleB = o.Row.TitleB; UpdateCount++; }
                SendTabs(mode, WardrobeTabRules.Done, o.Message, o.Row);
            });
        }

        public static List<WardrobeTitle> TitlesNamed(RealmManager manager, string name)
        {
            var all = manager.GameData.Wardrobe.Titles.Values;
            if (name.Equals("all", System.StringComparison.OrdinalIgnoreCase)) return all.Where(t => !t.Free).ToList();
            return all.Where(t => string.Equals(t.Name, name, System.StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
        }

        private void SendTabs(byte mode, byte result, string message, Database.WardrobeTabsRow row)
        {
            Client.SendPacket(new WardrobeTabsStatePacket
            {
                Mode = mode,
                Result = result,
                Message = message ?? "",
                ChosenGraves = row != null ? ChoiceOf(Manager.GameData.Wardrobe, row) : graveChoice,
                TitleA = row != null ? row.TitleA : TitleA,
                TitleB = row != null ? row.TitleB : TitleB,
                OwnedTitles = row != null ? row.Owned.OrderBy(t => t).ToArray() : new int[0],
                OwnedGraves = (row != null ? row.Graves : gravesOwned).OrderBy(t => t).ToArray(),
                FavouriteTitles = row != null ? row.Favourites.OrderBy(t => t).ToArray() : new int[0]
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
