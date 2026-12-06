using System.Collections.Generic;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        public void FarMovers(List<WorldObject> into)
        {
            into.Clear();
            foreach (var o in culledMovers)
                if (o.Culled && o.Info != null && !o.Info.Static && !o.Info.IsPlayer && o.Info.Class != "Beacon") into.Add(o);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
