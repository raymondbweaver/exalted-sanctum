using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ OryxEyeballs = () => Behav()
            .Init("Infested O2 Bomb Artifact 2", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new CircleParent("Infested Oryx the Mad God 2", 53.6),
                new SelfBlast(2.8, 180, 400),
                new State("Circle", new EntityNotExistsTransition("Infested Oryx the Mad God 2", 30, "Leave")),
                new State("Leave", new Decay(1000))))
            .Init("Infested O2 Bomb Artifact", new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new EyeWalk(6.26, 12.5, 2400), new SelfBlast(2.8, 180, 400)));
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
