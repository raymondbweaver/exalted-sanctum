using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ SpecPenZole = () => Behav()
            .Init("SpecPen Griefkeeper Zole", new State(new ZoleFight()))
            .Init("SpecPen Bone Spike Attack", new State(new ZoleBoneSpike()));
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
