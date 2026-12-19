using System;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal int ViewRadius { get; private set; }

        internal void SetViewRadius(int radius)
        {
            ViewRadius = Math.Max(0, Math.Min(radius, World.MaxViewRadius));
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
