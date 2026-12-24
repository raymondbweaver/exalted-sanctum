using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        static partial void OryxmaniaThessalForms()
        {
            ArenaForm("Thessal the Mermaid Goddess",
                new State(new ArenaThessal(), new HeroicHealthScale(BossShare)),
                ThessalLoot(new MarkLoot("Mark of Thessal", InitGameData.BossMarkThreshold))
            );
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
