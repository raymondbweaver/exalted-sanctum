using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ActiveBandCommand : Command
    {
        public ActiveBandCommand() : base("activeband", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner;
            player.SendInfo(string.Format("ACTIVEBAND world={0} size={1}x{2} near={3:0} full={4} slow={5} views={6}", w.Name.Replace(' ', '_'),
                w.Map.Width, w.Map.Height, w.ActiveNear, w.ActiveFull, w.ActiveSlow, w.ActiveViews));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 2:02 AM EST December 21st, 2026
