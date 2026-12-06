using wServer.realm.entities;

namespace wServer.realm.commands
{
    internal class CityRatCommand : Command
    {
        public CityRatCommand() : base("cityrat", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!(player.Owner is worlds.GameWorld))
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            player.SendInfo(worlds.RealmCityRat.Command(player.Owner, player, args, time));
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
