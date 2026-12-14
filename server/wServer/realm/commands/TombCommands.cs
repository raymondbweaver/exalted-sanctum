using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TombCommand : Command
    {
        public TombCommand() : base("tomb", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = new TombAncients();
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word.StartsWith("layout=") && int.TryParse(word.Substring(7), out var l) && l >= 1 && l <= TombAncients.Maps.Length)
                    w.Layout = l - 1;
                else if (word == "treasure=1" || word == "treasure=0") w.Treasure = word == "treasure=1";
                else if (word.StartsWith("seed=") && int.TryParse(word.Substring(5), out var s)) w.Seed = s;
            }
            CastleCommand.Go(player, player.Manager.AddWorld(w));
            return true;
        }
    }

    internal class TombInfoCommand : Command
    {
        public TombInfoCommand() : base("tombinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as TombAncients;
            if (w == null)
            {
                player.SendError("Not in the Tomb of the Ancients.");
                return false;
            }
            string extra = "";
            if (args != null && args.Contains("reach")) extra += " reach=" + w.Reach();
            player.SendInfo(w.Info() + extra);
            return true;
        }

        private static Entity Ancient(TombAncients w, string who)
        {
            switch (who)
            {
                case "nut": return w.Ancients[0];
                case "geb": return w.Ancients[1];
                case "bes": return w.Ancients[2];
            }
            return null;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
