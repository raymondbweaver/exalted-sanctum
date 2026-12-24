using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private static readonly int[] JackBombDamage = { 125, 145, 165, 180, 200 };

        private static State JackFrostFight()
        {
            var children = new List<IStateChildren> { new JackFrostDeath() };
            var pick = new List<IStateChildren>
            {
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Taunt(true, "Brrrrr! You've given life to a soul that is neither jolly nor happy!")
            };
            pick.Add(new TimedTransition(1000, "Which"));
            children.Add(new State("Rise", pick.ToArray()));
            var which = new List<IStateChildren> { new ConditionalEffect(ConditionEffectIndex.Invulnerable) };
            for (int t = 1; t <= JackFrost.Tiers; t++) which.Add(new JackFrostTier(t, "T" + t + " 1"));
            children.Add(new State("Which", which.ToArray()));
            for (int t = 1; t <= JackFrost.Tiers; t++) children.AddRange(JackFrostPhases(t));
            return new State(children.ToArray());
        }

        private static IEnumerable<State> JackFrostPhases(int tier)
        {
            int o = 14 * (tier - 1);
            string n = "T" + tier + " ";
            var names = new List<string> { n + "1", n + "2" };
            for (int i = 1; i < tier; i++) names.Add(n + (2 + i));
            names.Add(n + "Last");
            int at = 0;
            System.Func<Transition> next = () => new HpLessTransition(1 - (at + 1) / (double)names.Count, names[++at]);

            yield return new State(names[at], next(),
                new State(n + "1 pick", new RandomTransition(200, n + "1A", n + "1B")),
                new State(n + "1A",
                    new Taunt(true, "Let it snow!"),
                    new StayCloseToSpawn(0.3, 5), new Wander(0.2),
                    new JackFrostBombs(JackBombDamage[tier - 1], 2600)
                    ),
                new State(n + "1B",
                    new Taunt(true, "Your dreams of a White Oryxmas shall only be nightmares!"),
                    new StayCloseToSpawn(0.3, 5), new Wander(0.2),
                    new Shoot(18, 2, 24, o + 2, coolDown: 1200),
                    new Shoot(18, 2, 12, o + 1, coolDown: 1200, coolDownOffset: 600),
                    new ShootTurning(18, 4, 15, o, startAngle: 0, turn: -10, coolDown: 1000),
                    new ShootTurning(18, 4, 15, o, startAngle: 180, turn: -10, coolDown: 1000)
                    ));
            yield return new State(names[at], next(),
                new State(n + "2 pick", new Flash(0x808080, 0.25, 4), new RandomTransition(1000, n + "2A", n + "2B")),
                new State(n + "2A",
                    new Taunt(true, "All I want for Oryxmas is your grave!"),
                    new Shoot(16, 3, 15, o + 3, coolDown: 600),
                    new Shoot(16, 3, 15, o + 3, angleOffset: 7.5, coolDown: 600, coolDownOffset: 300),
                    new State(n + "2A wild", new Buzz(1.2, 3), new TimedTransition(1800, n + "2A chase")),
                    new State(n + "2A chase", new Follow(0.8, 20, 1), new TimedTransition(1800, n + "2A wild"))
                    ),
                new State(n + "2B",
                    new Taunt(true, "Prepare to be jingle bell ROCKED!"),
                    new State(n + "2B chase",
                        new Follow(0.7, 20, 1),
                        new Shoot(16, 1, projectileIndex: o + 5, coolDown: 400),
                        new TimedTransition(3000, n + "2B arrows")),
                    new State(n + "2B arrows",
                        new ShootTurning(20, 8, 45, o + 4, coolDown: 200),
                        new TimedTransition(1600, n + "2B chase"))
                    ));
            if (tier >= 2)
                yield return new State(names[at], next(),
                    new Taunt(true, "Heroes, did you know…that you are about to perish!"),
                    new JackFrostSwing(o + 8, 2, 40, 30, 2400, 200, first: -90, lineMs: 4000),
                    new Charge(1.4, 15, 2600)
                    );
            if (tier >= 3)
                yield return new State(names[at], next(),
                    new Taunt(true, "My two front teeth are about to sink into your skull!"),
                    new Prioritize(new StayBack(0.6, 9), new Wander(0.3)),
                    new Shoot(18, 5, 12, o + 9, coolDown: 800),
                    new Shoot(18, 2, 20, o + 10, coolDown: 4800, coolDownOffset: 1200),
                    new ShootTurning(18, 8, 45, o + 10, coolDown: 4800, coolDownOffset: 3600)
                    );
            if (tier >= 4)
                yield return new State(names[at], next(),
                    new Taunt(true, "It's the most wonderful time of year for you to die!"),
                    new State(n + "5 to cross", new Orbit(1.0, 5, 20), new TimedTransition(2000, n + "5 cross")),
                    new State(n + "5 cross", JackGuns(o + 9, 0), new TimedTransition(2000, n + "5 to plus")),
                    new State(n + "5 to plus", new Orbit(1.0, 5, 20), new TimedTransition(2000, n + "5 plus")),
                    new State(n + "5 plus", JackGuns(o + 9, 45), new TimedTransition(2000, n + "5 to cross"))
                    );
            if (tier >= 5)
                yield return new State(names[at], next(),
                    new Taunt(true, "Your death will come upon a midnight clear!"),
                    new JackFrostSwing(o + 11, 6, 60, 30, 4800, 400),
                    new Shoot(18, 3, 15, o + 12, predictive: 1, coolDown: 2400, coolDownOffset: 600),
                    new Shoot(18, 4, 15, o + 12, predictive: 1, coolDown: 2400, coolDownOffset: 1800)
                    );
            yield return new State(names[at],
                new Taunt(true, "THIS WILL BE YOUR LAST ORYXMAS!"),
                new State(n + "Last spiral",
                    new ShootTurning(22, 4, 90, o + 6, turn: 11, coolDown: 200),
                    new ShootTurning(22, 8, 45, o + 7, coolDown: 2400, coolDownOffset: 800),
                    new TimedTransition(6000, n + "Last guns")),
                new State(n + "Last guns",
                    new Shoot(22, 4, 14, o + 6, coolDown: 400),
                    new TimedTransition(2400, n + "Last spiral"))
                );
        }

        private static ShootTurning JackGuns(int id, double first)
        {
            return new ShootTurning(20, 4, 90, id, startAngle: first, coolDown: 200, lanes: null, abreast: 3);
        }

        private _ WinterJackFrost = () => Behav()
            .Init(JackFrost.BossId, JackFrostFight())
            .AddLoot(JackFrost.BossId,
                new Threshold(0.0001,
                    new JackFrostLoot(
                        new OneOfLoot(0.15, "Potion of Attack", "Potion of Defense", "Potion of Speed", "Potion of Dexterity", "Potion of Vitality", "Potion of Wisdom"),
                        new OneOfLoot(0.004, JackFrostWhites))))
            .Init("RSM Hat", new State(new JackFrostPart()))
            .Init("RSM Nose", new State(new JackFrostPart()))
            .Init("RSM Eyes", new State(new JackFrostPart()))
            .Init("RSM Pirate Mark", new State("Lie"), JackMark("Mark of Dreadstump", 1))
            .Init("RSM Snake Mark", new State("Lie"), JackMark("Mark of Stheno", 2))
            .Init("RSM Abyss Mark", new State("Lie"), JackMark("Mark of Malphas", 3))
            .Init("RSM Locker Mark", new State("Lie"), JackMark("Mark of Davy Jones", 4))
            .Init("RSM Ocean Mark", new State("Lie"), JackMark("Mark of Thessal", 5))
            .Init("RSM Jungle Mark", new State("Lie"), JackMark("Mark of Mixcoatl", 1))
            .Init("RSM Sprite Mark", new State("Lie"), JackMark("Mark of Limon", 2))
            .Init("RSM Manor Mark", new State("Lie"), JackMark("Mark of Ruthven", 3))
            .Init("RSM Ice Mark", new State("Lie"), JackMark("Mark of Esben", 4))
            .Init("RSM Tomb Mark", new State("Lie"), JackMark("Mark of Geb", 5))
            .Init("RSM Spider Mark", new State("Lie"), JackMark("Mark of Arachna", 1))
            .Init("RSM Undead Mark", new State("Lie"), JackMark("Mark of Septavius", 2))
            .Init("RSM Cemetery Mark", new State("Lie"), JackMark("Mark of Skuld", 3))
            .Init("RSM Parasite Mark", new State("Lie"), JackMark("Mark of Parasitic Horrors", 4))
            .Init("RSM Chamber Mark", new State("Lie"), JackMark("Mark of Oryx", 5))
            .AddLoot("RSM Frost Snowman God", new ItemLoot("Snowman Body", 0.02), JackCoals())
            .AddLoot("RSM Chill Snowman God", new ItemLoot("Snowman Body", 0.02), JackCoals())
            .AddLoot("RSM Cool Snowman God", new ItemLoot("Snowman Body", 0.02),
                new OneOfLoot(0.02, "Buccaneer Top Hat", "Serpentine Top Hat", "Demonic Top Hat", "Sunken Top Hat", "Aquatic Top Hat"))
            .AddLoot("RSM Icy Snowman God", new ItemLoot("Snowman Body", 0.02), JackCarrots(), JackCoals())
            .AddLoot("RSM Cold Snowman God", new ItemLoot("Snowman Body", 0.02), JackCarrots(), JackCoals())
            ;

        private static readonly string[] JackFrostWhites =
            { "Evergreen Dagger", "Garland Bow", "Sleigh Bell Staff", "Brass Chamberstick", "Cheerful Chipper", "Candy Katana" };

        private static ILootDef[] JackMark(string mark, int level)
        {
            return new ILootDef[]
            {
                new MarkLoot(mark, 0.01),
                new Threshold(0.0001, new OneOfLoot(0.002 * level, JackFrostWhites))
            };
        }

        private static ILootDef JackCoals()
        {
            return new OneOfLoot(0.02, "Arachnid Coal", "Phantom Coal", "Zombified Coal", "Parasitic Coal", "Mad God's Coal");
        }

        private static ILootDef JackCarrots()
        {
            return new OneOfLoot(0.02, "Jungle Carrot", "Spriteful Carrot", "Holy Carrot", "Frosty Carrot", "Sandy Carrot");
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
