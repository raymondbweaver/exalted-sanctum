using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class BelladonnaGarden : World
    {
        public const string MAP = "wServer.realm.worlds.belladonna.jm";
        internal const float MiddleX = 32.5f, MiddleY = 32.5f;
        internal const float Half = 10;

        internal Entity Bella { get; private set; }

        public BelladonnaGarden()
        {
            Name = "Belladonna's Garden";
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Bella = Entity.Resolve(Manager, "vlntns Botany Bella");
            Bella.Move(MiddleX, MiddleY);
            EnterWorld(Bella);
        }

        internal string Info()
        {
            int Count(string start) { return Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith(start)); }
            var boss = Bella as Enemy;
            return "BELLADONNA hp=" + (boss == null || boss.Owner != this ? "dead" : boss.HP + "/" + boss.MaxHP)
                + " phase=" + (boss != null && boss.StateStorage.TryGetValue(logic.behaviors.BelladonnaFight.Key, out var p) ? p : 0)
                + " seeds=" + Count("Bella Seed") + " buds=" + Count("vlntns Bella Bud")
                + " flowers=" + (Count("vlntns Red") + Count("vlntns White") + Count("vlntns Yellow"));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
