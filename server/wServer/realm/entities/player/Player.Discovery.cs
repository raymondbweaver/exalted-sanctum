using System.Collections.Generic;

namespace wServer.realm.entities
{
    partial class Player
    {
        public int Discoverable = 1;

        internal void SetDiscoverable(bool visible, short icon)
        {
            int value = 1;
            if (icon > 1 && Manager.GameData.Items.ContainsKey((ushort) icon)) value = icon;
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
// Last modified by raymond at 6:35 PM EST December 17th, 2026
