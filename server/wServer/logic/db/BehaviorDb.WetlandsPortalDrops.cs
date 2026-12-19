using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const string WetlandsPortal = "SulfW Portal";

        private _ WetlandsPortalDrops = () => Behav()
            .AddLoot("The Plague Doctor", new PortalDrop(WetlandsPortal, 1))
            .AddLoot("Sanguine Thorn", new PortalDrop(WetlandsPortal, PortalHero))
            .AddLoot("Floral Hand", new PortalDrop(WetlandsPortal, PortalHero))
            .AddLoot("Elder Ent Ancient", new PortalDrop(WetlandsPortal, PortalHero))
            .AddLoot("SulfW God", new PortalDrop(WetlandsPortal, PortalHero));
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
