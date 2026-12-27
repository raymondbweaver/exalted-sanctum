using System.Collections.Generic;
using ExaltedSanctum.Protocol;

namespace wServer.realm.entities
{
    partial class Player
    {
        public int Discoverable = 1;

        internal void SetDiscoverable(bool visible, short icon)
        {
            int value = DiscoveryIcons.Picture(icon) ? icon : DiscoveryIcons.None;
            int now = visible ? value : 0;
            if (now == Discoverable) return;
            Discoverable = now;
            UpdateCount++;
        }

        void ExportDiscoverable(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.Discoverable] = StatBox.Int(Discoverable);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
