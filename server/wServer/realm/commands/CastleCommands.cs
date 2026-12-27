using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class CastleCommand : Command
    {
        public CastleCommand() : base("castle", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            Go(player, player.Manager.AddWorld(new OryxCastle(Variant(args))));
            return true;
        }

        internal static bool Variant(string args)
        {
            var a = (args ?? "").Trim().ToLowerInvariant();
            return a == "normal" ? false : a == "infested" ? true : OryxCastle.InfestedOn;
        }

        internal static void Go(Player player, World world)
        {
            player.Client.Reconnect(new ReconnectPacket
            {
                Host = "",
                Port = Program.Port,
                GameId = world.Id,
                Name = world.Name,
                Key = Empty<byte>.Array,
            });
        }
    }

    internal class ChamberCommand : Command
    {
        public ChamberCommand() : base("chamber", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new OryxChamber(CastleCommand.Variant(args))));
            return true;
        }
    }

    internal class CellarCommand : Command
    {
        public CellarCommand() : base("cellar", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new WineCellar(CastleCommand.Variant(args))));
            return true;
        }
    }

    internal class InfestedCommand : Command
    {
        public InfestedCommand() : base("infested", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var a = (args ?? "").Trim().ToLowerInvariant();
            System.DateTime day;
            if (a.StartsWith("auto ", System.StringComparison.Ordinal) && System.DateTime.TryParseExact(a.Substring(5), "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out day))
            {
                player.SendInfo(a.Substring(5) + ": the Infested Oryx's Castle would be " + (Season.InfestedAt(day) ? "on" : "off") + ".");
                return true;
            }
            if (a == "on" || a == "off" || a == "auto") OryxCastle.InfestedSetting = a;
            player.SendInfo("The Infested Oryx's Castle is " + (OryxCastle.InfestedOn ? "on" : "off") + ".");
            return true;
        }
    }

    internal class SanctuaryCommand : Command
    {
        public SanctuaryCommand() : base("sanctuary", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string wing = (args ?? "").Trim().ToLowerInvariant();
            CastleCommand.Go(player, player.Manager.AddWorld(new OryxSanctuary(OryxSanctuary.IsWing(wing) ? wing : null)));
            return true;
        }
    }

    internal class SanctuaryWingChoiceCommand : Command
    {
        public SanctuaryWingChoiceCommand() : base("sanctuarywing", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string wing = (args ?? "").Trim().ToLowerInvariant();
            OryxSanctuary.NextWing = OryxSanctuary.IsWing(wing) ? wing : null;
            player.SendInfo("New Sanctuaries open the " + (OryxSanctuary.NextWing ?? "random") + " wing");
            return true;
        }
    }

}
#endif
// Last modified by raymond at 7:45 AM EST December 27th, 2026
