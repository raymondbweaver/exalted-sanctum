using System.Linq;
using wServer.logic.behaviors;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private _ PetFollowers = () =>
        {
            Ally("Unholy Spirits Object", () => new State(new AllyLife(5 * Second), new FollowerHover(0.2f),
                new FollowerStrike(150, 6.25f, Second, Second, 0xdb001a)));
            Ally("LivingHive Bee", () => new State(new AllyLife(10 * Second), new AllyFollow(8)));
            Ally("Drake Keeper Summon", () => new State(new AllyLife(DrakeLifeMS), new AllyFollow(8),
                new FollowerOneOf(new[] { "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4", "SetAlt5", "SetAlt6" },
                    Drake(null), Drake(ConditionEffectIndex.Paralyzed), Drake(ConditionEffectIndex.Stasis), Drake(ConditionEffectIndex.Slowed),
                    Drake(ConditionEffectIndex.Bleeding), Drake(null))));
            Ally("Ancient Pyramid Artifact", () => new State(new AllyLife(10 * Second), new FollowerOrbit(1.5f, 90, 90),
                new AllyAura(ConditionEffectIndex.Weak, Second, 4, 500, true)));
            Ally("Ancient Nile Artifact", () => new State(new AllyLife(10 * Second), new FollowerOrbit(1.5f, 90, 210),
                new AllyHeal(20, 4, Second, 6)));
            Ally("Ancient Sphinx Artifact", () => new State(new AllyLife(10 * Second), new FollowerOrbit(1.5f, 90, 330),
                new AllyPulse(275, 275, 4, Second, color: 0xd9b26f)));

            Ally("Eye of Marble", () => new State(new AllyLife(4500),
                new AllyAura(ConditionEffectIndex.Armored, Second, 3, 500, false), new AllyAura(ConditionEffectIndex.Damaging, Second, 3, 500, false),
                new FollowerEndRing(1, 0xffdf3f)));
            Ally("Spirit Prism Bomb", () => new State(new AllyPulse(320, 480, 3, 400, delayMS: 400, count: 6, color: 0x9be7ff)));
            Ally("Void Rift", () => new State(new AllyLife(5 * Second),
                new AllyPulse(150, 200, 4.5f, 400, cond: ConditionEffectIndex.Curse, condMS: Second, color: 0x5b2a86)));
            Ally("Sweet Carrot Cake", () => new State(new AllyLife(5 * Second), new AllyPulse(150, 200, 4.5f, 400, color: 0xff9a3c)));
            Ally("Ally Frostborn Crystal", () => new State(new AllyLife(9 * Second),
                new AllyAura(ConditionEffectIndex.Damaging, Second, 7, 500, false),
                new AllyPulse(200, 200, 7, 2 * Second, cond: ConditionEffectIndex.Slowed, condMS: 2 * Second, color: 0x9fe8ff)));
            Ally("AoOLute Banner", () => new State(new AllyLife(5 * Second), new AllyAura(ConditionEffectIndex.Berserk, Second, 4, 500, false)));
            Ally("AoOTomeHelper", () => new State(new AllyLife(6 * Second), new AllyFollow(0), new AllyPulse(250, 250, 7.5f, 600, zap: true, color: 0x6a1b9a)));
            Ally("AoOTomeHelperTwo", () => new State(new AllyLife(6 * Second), new AllyFollow(0), new AllyPulse(250, 250, 3.75f, 600, zap: true, color: 0x6a1b9a)));
            foreach (var small in new[] { "Concertina Small Parrot", "Ghost Bell Small Fish", "Joker Timbrel Small Jester" })
                Ally(small, () => new State(new AllyLife(3 * Second), new FollowerOrbit(2, 250), new AllyPulse(450, 450, 2, Second, color: 0xfff5c7)));
            Ally("Mirror Clone", () => new State(new AllyLife(7 * Second), new AllyDecoy()));
            Ally("Lullaby Sheep", () => new State(new AllyLife(10 * Second), new AllyFollow(8)));
            Ally("Moral Support", () => new State(new AllyLife(5 * Second), new AllyFollow(8)));
            Ally("Epiphany Mind", () => new State(new AllyLife(5 * Second), new AllyFollow(8)));
            Ally("Piper's Pan Flute Rat 3", () => new State(new AllyLife(4500), new AllyFollow(8)));

            Ally("Fairy Helper 2", () => new State(new AllyLife(6400), new AllyFollow(8), new AllyPulse(100, 100, 4, 800, zap: true, color: 0x9cff7a)));
            Ally("Fairy Helper", () => new State(new AllyLife(6400), new AllyFollow(8)));
            foreach (var aide in new[] { "Impcubus", "Magic Dove" })
                Ally(aide, () => new State(new AllyLife(5 * Second), new AllyFollow(8), new AllyStrike(200, 200, 5, 500)));
            foreach (var banner in new[] { "Battalion Banner Effect", "ODC Banner Effect" })
                Ally(banner, () => new State(new AllyPulse(400, 600, 6, Second, color: 0xb22222),
                    new AllyAura(ConditionEffectIndex.Damaging, Second, 3, 500, false)));
            Ally("MV Kimono Summon", () => new State(new AllyLife(6 * Second), new FollowerLook("Idle"), new AllyFollow(8),
                new AllyAura(ConditionEffectIndex.Healing, Second, 3, 500, false)));
            Ally("MV Happi Summon", () => new State(new AllyLife(6 * Second), new FollowerLook("Idle"), new AllyFollow(8),
                new AllyAura(ConditionEffectIndex.Curse, Second, 3, 500, true)));
            Ally("MV Wakibiki Summon", () => new State(new AllyLife(6 * Second), new FollowerLook("Idle"), new AllyFollow(8),
                new AllyAura(ConditionEffectIndex.Slowed, Second, 3, 500, true)));
            Ally("MV Kagenohikari Summon", () => new State(new AllyLife(6 * Second), new AllyFollow(8),
                new FollowerOneOf(new[] { "KimonoIdle", "WakibikiIdle", "HappiIdle" },
                    new Behavior[] { new AllyAura(ConditionEffectIndex.Healing, Second, 3, 500, false) },
                    new Behavior[] { new AllyAura(ConditionEffectIndex.Slowed, Second, 3, 500, true) },
                    new Behavior[] { new AllyAura(ConditionEffectIndex.Curse, Second, 3, 500, true) })));
            Ally("MV Kagenohikari 2 Summon", () => new State(new AllyLife(6 * Second), new FollowerLook("Idle"), new AllyFollow(8),
                new AllyAura(ConditionEffectIndex.Slowed, Second, 3, 500, true), new AllyAura(ConditionEffectIndex.Curse, Second, 3, 500, true),
                new AllyAura(ConditionEffectIndex.Healing, Second, 3, 500, false)));
            Ally("Energized Tree", () => new State(Tree(), new AllyAura(ConditionEffectIndex.Energized, Second, 3, 500, false)));
            Ally("Weak Tree", () => new State(Tree(), new AllyAura(ConditionEffectIndex.Weak, Second, 3, 500, true)));
            Ally("Exposed Tree", () => new State(Tree(), new AllyAura(ConditionEffectIndex.Exposed, Second, 3, 500, true)));
            Ally("Combined Tree", () => new State(Tree(), new AllyAura(ConditionEffectIndex.Energized, Second, 3, 500, false),
                new AllyAura(ConditionEffectIndex.Weak, Second, 3, 500, true), new AllyAura(ConditionEffectIndex.Exposed, Second, 3, 500, true)));

            Ally("MV Spirit Staff Soul", () => new State(new AllyLife(8 * Second), new FollowerLook("GreenFlame"), new FollowerHover(0.4f, true),
                new AllyStrike(250, 250, 4, 1600), new AllyBurst(minDamage: 250, maxDamage: 250, radius: 2, color: 0x7cfc00)));
            foreach (var soul in new[] { "Guided Forgotten Soul", "Guided Blood Soul" })
                Ally(soul, () => new State(new AllyLife(8 * Second), new FollowerHover(0.2f), new FollowerSoul(200, 5 * Second, 1.5f, 4 * Second, 0x9ad1ff)));
            Ally("Deliverance Soul", () => new State(new AllyLife(10 * Second), new FollowerHover(0.2f), new FollowerSoul(666, 6 * Second, 1.5f, 2 * Second, 0xd6a4ff)));

            Ally("Purple Drake", () => new State(new AllyLife(DrakeLifeMS), new AllyFollow(8)));
            Ally("White Drake", () => new State(new AllyLife(DrakeLifeMS), new AllyFollow(8)));
            Ally("Blue Drake", () => new State(new Behavior[] { new AllyLife(DrakeLifeMS), new AllyFollow(8) }.Concat(Drake(ConditionEffectIndex.Paralyzed)).ToArray()));
            Ally("Orange Drake", () => new State(new Behavior[] { new AllyLife(DrakeLifeMS), new AllyFollow(8) }.Concat(Drake(ConditionEffectIndex.Stasis)).ToArray()));
            Ally("Green Drake", () => new State(new Behavior[] { new AllyLife(DrakeLifeMS), new AllyFollow(8) }.Concat(Drake(ConditionEffectIndex.Slowed)).ToArray()));
            Ally("Yellow Drake", () => new State(new Behavior[] { new AllyLife(DrakeLifeMS), new AllyFollow(8) }.Concat(Drake(ConditionEffectIndex.Bleeding)).ToArray()));
            Ally("SpecPen Vanity Chain 1", () => new State(new AllyLife(55 * Second), new AllyFollow(8)));

            var data = InitDb.Manager.GameData;
            var store = data.ObjectTypeToElement as XmlStore;
            foreach (var id in (store != null ? store.ValuesContaining(">Pet</") : (System.Collections.Generic.IEnumerable<System.Xml.Linq.XElement>)data.ObjectTypeToElement.Values)
                .SelectMany(e => e.Descendants().Where(t => t.Attribute("objectId") != null && !t.HasElements && t.Value == "Pet"))
                .Select(t => t.Attribute("objectId").Value).Distinct().ToArray())
                Ally(id, () => new State(new AllyFollow(8)));
            return Behav();
        };

        private const int DrakeLifeMS = 10 * Second;

        private static Behavior[] Drake(ConditionEffectIndex? cond)
        {
            return cond == null ? new Behavior[0]
                : new Behavior[] { new FollowerStrike(0, 6, 2 * Second, 0, 0xffffff, cond, Second) };
        }

        private static Behavior Tree()
        {
            return new AllyPulse(50, 50, 3, 200, color: 0x2e8b57);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
