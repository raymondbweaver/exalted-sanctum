using System.Collections.Generic;

namespace wServer.realm.entities
{
    internal class Follower : Creep
    {
        public Follower(Player master, ushort type, int lifeMS)
            : base(master, type, lifeMS, false)
        {
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            if (ObjectDesc != null && ObjectDesc.Class == "PlayerSpawnedObject") stats[StatsType.PetOwner] = StatBox.Int(Master.Id);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
