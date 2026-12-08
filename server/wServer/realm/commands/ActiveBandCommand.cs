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
            player.SendInfo(string.Format("ACTIVEBAND world={0} size={1}x{2} near={3:0} full={4} slow={5}", w.Name.Replace(' ', '_'),
                w.Map.Width, w.Map.Height, w.ActiveNear, w.ActiveFull, w.ActiveSlow));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
