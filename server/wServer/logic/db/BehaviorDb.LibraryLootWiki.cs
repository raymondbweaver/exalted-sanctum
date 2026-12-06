using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ LibraryLootWiki = () => Behav()
            .AddLoot("Library Avalon the Archivist",
                new Threshold(0.0001,
                    new ItemLoot("Blueprint_195", 0.005)));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
