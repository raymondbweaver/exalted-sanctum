using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class IceCitadelCommand : Command
    {
        public IceCitadelCommand() : base("icecitadel", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int n;
            string a = (args ?? "").Trim();
            if (a.StartsWith("blizzard=") && int.TryParse(a.Substring(9), out n))
            {
                if (!(player.Owner is IceCitadel))
                {
                    player.SendError("Not in the Ice Citadel.");
                    return false;
                }
                player.SetBlizzard(n);
                player.SendInfo("Blizzard " + player.Blizzard);
                return true;
            }
            bool roll = a.StartsWith("left=") && int.TryParse(a.Substring(5), out n);
            CastleCommand.Go(player, player.Manager.AddWorld(roll ? new IceCitadel(int.Parse(a.Substring(5))) : new IceCitadel()));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
