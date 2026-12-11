using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class LegacyHeroicUndeadLair : World
    {
        public const string MAP = "wServer.realm.worlds.legacyheroicudl.jm";

        internal const float BossX = 32.5f, BossY = 15.5f;

        public LegacyHeroicUndeadLair()
        {
            Name = "Legacy Heroic Undead Lair";
            Background = 0;
            AllowTeleport = false;
            Petless = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Entity boss = Entity.Resolve(Manager, "Heroic Septavius the Ghost God");
            boss.Move(BossX, BossY);
            EnterWorld(boss);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new LegacyHeroicUndeadLair());
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
