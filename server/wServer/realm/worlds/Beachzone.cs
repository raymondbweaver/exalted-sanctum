using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Beachzone : World
    {
        public const string MAP = "wServer.realm.worlds.beachzone.jm";

        internal const float GodX = 56.5f, GodY = 53.5f;

        public Beachzone()
        {
            Name = "Beachzone";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Entity god = Entity.Resolve(Manager, "Masked Party God");
            god.Move(GodX, GodY);
            EnterWorld(god);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
