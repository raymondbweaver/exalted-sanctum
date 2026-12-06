using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ IceSculptor = () => Behav()
            .Init("Ice Sculptor Easy",
                new State(new IceSculptorFight()),
                new Threshold(0.01,
                    new ItemLoot("3D Jelly", 1),
                    new ItemLoot("Potion of Attack (SB)", 1),
                    new ItemLoot("Potion of Defense (SB)", 1),
                    new ItemLoot("Agents of Oryx Shard x1", 1),
                    new ItemLoot("Mystery Stat Pot", 1),
                    new ItemLoot("Morning Square", 0.01),
                    new ItemLoot("The Triangle", 0.01),
                    new ItemLoot("2NecroST0", 0.008),
                    new ItemLoot("Mystery Dye (Clothing)", 0.01)))
            .Init("Easy Ice Sculpture", new State(new IceSculptureFight()))
            .Init("Ice Sculptor Block", new State(new IceSculptorBlockFall()));
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
