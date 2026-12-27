using db;
using wServer.logic.behaviors;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ HeroicOrbs = () => Behav()
            .Init("Orb of Damage", new State(new HeroicOrb(ConditionEffectIndex.Damaging)))
            .Init("Orb of Defense", new State(new HeroicOrb(ConditionEffectIndex.Armored)))
            .Init("Orb of Frenzy", new State(new HeroicOrb(ConditionEffectIndex.Berserk)));
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
