using System.Collections.Generic;

namespace db
{

    public sealed partial class PluginWorldDef
    {
        public const string ThirdFeature = "worlds.3";

        public Dictionary<string, PluginFootprint> Footprints;
    }

    public sealed class PluginFootprint
    {
        public PluginStamp Shape;
        public string On;
        public PluginOccupied Occupied;
    }

    public sealed partial class PluginAction
    {
        public bool Warned;
        public float Forward, Side;
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
