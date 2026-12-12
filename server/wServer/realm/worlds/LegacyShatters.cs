using wServer.networking;

namespace wServer.realm.worlds
{
    public class LegacyShatters : World
    {
        public const string MAP = "wServer.realm.worlds.legacyshatters.jm";

        public LegacyShatters()
        {
            Name = "Legacy Shatters";
            SetMusic("Shatters");
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(20 * 1000);
            FloorFillSight = true;
            Petless = true;
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new LegacyShatters());
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
