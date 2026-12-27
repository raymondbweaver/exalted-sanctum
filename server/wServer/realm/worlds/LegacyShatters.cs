namespace wServer.realm.worlds
{
    public class LegacyShatters : World
    {
        public const string MAP = "wServer.realm.worlds.legacyshatters.jm";

        public LegacyShatters()
        {
            Name = "Legacy Shatters";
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
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
