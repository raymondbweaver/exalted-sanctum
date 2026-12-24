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
        private const uint EncoreRed = 0xffff0000, EncoreRage = 0xffff1111;

        private static double EncoreSpeed(double tilesPerSecond)
        {
            return (tilesPerSecond - 0.74) / 5.55;
        }

        private static readonly EncoreVolley[] EncoreRings =
        {
            new EncoreVolley(0, 1, 8, 45, 180), new EncoreVolley(600, 1, 8, 45, 202.5), new EncoreVolley(600, 1, 12, 30, 180),
            new EncoreVolley(600, 1, 12, 30, 195), new EncoreVolley(600, 1, 16, 22.5, 180), new EncoreVolley(600, 1, 16, 22.5, 191.25)
        };

        private static readonly EncoreVolley[] EncoreFans =
        {
            new EncoreVolley(0, 0, 7, 9, 63), new EncoreVolley(800, 0, 15, 9, 27), new EncoreVolley(600, 0, 23, 9, 351),
            new EncoreVolley(800, 0, 7, 9, 243), new EncoreVolley(600, 0, 15, 9, 207), new EncoreVolley(800, 0, 23, 9, 171)
        };

        private static EncoreVolleys EncoreSpiral()
        {
            return new EncoreVolleys(new[] { new EncoreVolley(0, 3, 6, 60, 180) }, loopMs: 600, loopTurn: 45);
        }

        private static EncoreVolley[] EncoreBarrage(double centre)
        {
            var v = new List<EncoreVolley>();
            for (int n = 3; n <= 9; n += 2) v.Add(new EncoreVolley(v.Count == 0 ? 0 : 200, 2, n, 10, centre - 5 * (n - 1)));
            while (v.Count < 25) v.Add(new EncoreVolley(200, 2, 11, 10, centre - 50));
            return v.ToArray();
        }

        private static State EncoreBarrageSide(string name, double centre, string next)
        {
            return new State(name,
                new Flash(0x6DCFF6, 0.5, 2),
                new EncoreVolleys(EncoreBarrage(centre), firstMs: 200, loop: false),
                new TimedTransition(5030, next),
                new State(name + "guard",
                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                    new ConditionalEffect(ConditionEffectIndex.Armored),
                    new TimedTransition(1000, name + "open")
                    ),
                new State(name + "open",
                    new ConditionalEffect(ConditionEffectIndex.Armored)
                    )
                );
        }

        private static State EncoreAwakening(string name, double hold, string taunt, string next, params string[] statuesAndPuppets)
        {
            var puppets = new List<string>();
            for (int i = 1; i < statuesAndPuppets.Length; i += 2) puppets.Add(statuesAndPuppets[i]);
            return new State(name,
                new PuppetHold(hold),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new SetStyle(""),
                new Taunt(taunt),
                new EncoreAwaken(statuesAndPuppets),
                EncoreSpiral(),
                new State(name + "wake", new TimedTransition(1000, name + "fight")),
                new State(name + "fight", new EntitiesNotExistsTransition(40, next, puppets.ToArray()))
                );
        }

        private static State EncoreRageGuard(string name, string next)
        {
            return new State(name,
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new Flash(EncoreRage, 0.2, 5),
                new TimedTransition(1000, next)
                );
        }

        private const float EncoreWalk = 2.12f;

        private static State EncoreWake(float towardX, float towardY, string next)
        {
            return new State("wake",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new MoveTo(towardX * EncoreWalk, towardY * EncoreWalk, EncoreSpeed(0.75), once: true),
                new TimedTransition(4600, next)
                );
        }

        private _ PuppetEncore = () => Behav()
            .Init("Puppet Master v2",
                new State(
                    new EncoreDeath(),
                    new State("asleep",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new PlayerWithinTransition(15, "waking")
                        ),
                    new State("waking",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new TimedTransition(2700, "hello")
                        ),
                    new State("hello",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Hello, Hero. Did you truly think that I was gone forever?"),
                        new TimedTransition(2000, "story")
                        ),
                    new State("story",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("No! I cannot allow you to end my story in such a way."),
                        new Flash(0xFF0000, 0.6, 1),
                        new TimedTransition(2000, "behold"),
                        PuppetArenaPose("story", "SetAlt2", 600),
                        PuppetArenaStill("story")
                        ),
                    new State("behold",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("Behold!"),
                        new Flash(0xFFFF11, 1.0, 1),
                        new TossObject("Encore Huntress Statue", 7.778, 135, 999999),
                        new TossObject("Encore Trickster Statue", 7.778, 315, 999999),
                        new TossObject("Confuse Puppet Statue", 7.778, 45, 999999),
                        new TossObject("Bleed Puppet Statue", 7.778, 225, 999999),
                        new TimedTransition(2000, "art"),
                        PuppetArenaPose("behold", "SetAlt2", 400),
                        PuppetArenaStill("behold")
                        ),
                    new State("art",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("You fail to appreciate my puppets, hero... you do not understand my art. If you cannot be sensible of their beauty then you must die."),
                        new TimedTransition(4000, "face"),
                        PuppetArenaPose("art", "SetAlt2", 1000),
                        PuppetArenaStill("art")
                        ),
                    new State("face",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Taunt("You cannot return from whence you came. Face me now, hero and prepare to become the finest of my puppets when I am done with you!"),
                        new TimedTransition(4000, "open"),
                        new State("facewait", new TimedTransition(2000, "faceflash")),
                        new State("faceflash",
                            new Flash(0x23CE00, 1.0, 2),
                            new SetStyle("SetAlt2")
                            )
                        ),
                    new State("fight",
                        new State("blasts",
                            new PuppetSummon(new[] { "HomingFire" }, 1, 200, first: true),
                            new State("open",
                                new SetStyle(""),
                                new EncoreVolleys(EncoreRings, loop: false),
                                new EncoreVolleys(EncoreFans, firstMs: 3400, loopMs: 400),
                                new HpLessTransition(0.8, "huntress"),
                                new State("openstill", new TimedTransition(3400, "openfans")),
                                new State("openfans", new SetStyle("SetAlt1"))
                                )
                            ),
                        new State("acts",
                            new PuppetSummon(new[] { "HomingFire" }, 1, 200, first: true),
                            EncoreAwakening("huntress", 0.8, "Awaken, my dear puppet. Hunt them down!", "prized",
                                "Encore Huntress Statue", "Encore Huntress"),
                            new State("prized",
                                new Taunt("How dare you destroy my prized puppet! You shall pay for this with your life!"),
                                new SetStyle("SetAlt1"),
                                new EncoreVolleys(new[] { new EncoreVolley(0, 1, 12, 30, 270) }, loopMs: 1000),
                                new EncoreVolleys(new[] { new EncoreVolley(0, 4, 3, 9, null) }, firstMs: 3000, loopMs: 1000),
                                new HpLessTransition(0.6, "trickster"),
                                new State("prizedguard",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(2200, "prizedopen")
                                    ),
                                new State("prizedopen")
                                ),
                            EncoreAwakening("trickster", 0.6, "Awaken, my dear puppet. Fear its blades!", "suffer",
                                "Encore Trickster Statue", "Encore Trickster"),
                            new State("suffer",
                                new Taunt("No! You will suffer for destroying my precious puppets!"),
                                new Flash(0x6DCFF6, 0.5, 2),
                                new EncoreVolleys(EncoreFans, firstMs: 1000, loopMs: 400),
                                new HpLessTransition(0.4, "pair"),
                                new State("sufferguard",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new TimedTransition(1000, "sufferpose")
                                    ),
                                new State("sufferpose",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new SetStyle("SetAlt1"),
                                    new TimedTransition(200, "sufferbrace")
                                    ),
                                new State("sufferbrace",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new ConditionalEffect(ConditionEffectIndex.Armored),
                                    new TimedTransition(2000, "sufferopen")
                                    ),
                                new State("sufferopen",
                                    new ConditionalEffect(ConditionEffectIndex.Armored)
                                    )
                                )
                            ),
                        EncoreAwakening("pair", 0.4, "Awaken, my puppets, and avenge your fallen brethren. Destroy these so-called heroes, leave them to rot here and become one with the dust.",
                            "rend", "Confuse Puppet Statue", "Confuse Puppet", "Bleed Puppet Statue", "Bleed Puppet"),
                        new State("last",
                            new PuppetSummon(new[] { "HomingFire" }, 1, 200, first: true),
                            new EncoreVolleys(EncoreRings, loopMs: 600),
                            new EncoreBomb(6, 15, 120, 3.0, 1610),
                            new HpLessTransition(0.05, "dying"),
                            new State("rend",
                                new Taunt("I will rend your souls from your bodies and turn you into my puppet slaves when this is over!"),
                                new SetStyle("SetAlt2"),
                                new EncoreVolleys(new[] { new EncoreVolley(0, 4, 1, 0, null) }, loopMs: 400),
                                new EncoreVolleys(new[]
                                {
                                    new EncoreVolley(0, 2, 5, 9, 342), new EncoreVolley(1000, 2, 7, 9, 333), new EncoreVolley(1000, 2, 5, 9, 72),
                                    new EncoreVolley(1000, 2, 7, 9, 63), new EncoreVolley(1000, 2, 5, 9, 162), new EncoreVolley(1000, 2, 7, 9, 153),
                                    new EncoreVolley(1000, 2, 5, 9, 252), new EncoreVolley(1000, 2, 7, 9, 243)
                                }, loopMs: 1000),
                                new RandomTransition(8040, "barrageE", "counterE"),
                                new State("rendguard",
                                    new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                    new ConditionalEffect(ConditionEffectIndex.Armored),
                                    new TimedTransition(2200, "rendopen")
                                    ),
                                new State("rendopen",
                                    new ConditionalEffect(ConditionEffectIndex.Armored)
                                    )
                                ),
                            EncoreBarrageSide("barrageE", 0, "barrageS"),
                            EncoreBarrageSide("barrageS", 90, "barrageW"),
                            EncoreBarrageSide("barrageW", 180, "barrageN"),
                            EncoreBarrageSide("barrageN", 270, "rend"),
                            EncoreBarrageSide("counterE", 0, "counterN"),
                            EncoreBarrageSide("counterN", 270, "counterW"),
                            EncoreBarrageSide("counterW", 180, "counterS"),
                            EncoreBarrageSide("counterS", 90, "rend")
                            ),
                        new State("dying",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new SetStyle(""),
                            new Taunt("I don't understand, it wasn't supposed to end this way! Noooo!!!"),
                            new Flash(0x000000, 0.2, 20),
                            new TimedTransition(4000, "curtain"),
                            new State("dyingstill", new TimedTransition(3000, "dyingpose")),
                            new State("dyingpose", new SetStyle("SetAlt2"))
                            ),
                        new State("curtain",
                            new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                            new EncoreVolleys(new[] { new EncoreVolley(0, 4, 16, 22.5, 0) }, loop: false),
                            new TimedTransition(200, "gone")
                            ),
                        new State("gone",
                            new Suicide()
                            )
                        )
                    ),
                new ItemLoot("Wooden Box", 1),
                new ItemLoot("Wooden Box", 1),
                new ItemLoot("Potion of Attack", 1),
                new ItemLoot("Potion of Defense", 1),
                new ItemLoot("Potion of Mana", 1),
                new Threshold(0.01,
                    new ItemLoot("Tincture of Wisdom", 0.1),
                    new ItemLoot("Effusion of Wisdom", 0.05),
                    new TierLoot(10, ItemType.Weapon, 0.15),
                    new TierLoot(11, ItemType.Weapon, 0.08),
                    new TierLoot(10, ItemType.Armor, 0.15),
                    new TierLoot(11, ItemType.Armor, 0.08),
                    new TierLoot(12, ItemType.Armor, 0.04),
                    new TierLoot(5, ItemType.Ring, 0.1),
                    new ItemLoot("Wine Cellar Incantation", 0.02),
                    new ItemLoot("Shield Rune", 0.05),
                    new ItemLoot("Jaco Pet Stone", 0.004),
                    new ItemLoot("2SorcererST0", 0.006),
                    new ItemLoot("2SorcererST1", 0.006),
                    new ItemLoot("2SorcererST2", 0.006),
                    new ItemLoot("2SorcererST3", 0.006),
                    new ItemLoot("Thousand Shot", 0.002),
                    new ItemLoot("Prism of Dire Instability", 0.002)
                    )
            )
            .Init("HomingFire",
                new State(
                    new State("drift",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Wander(EncoreSpeed(5.0)),
                        new TimedTransition(400, "still")
                        ),
                    new State("still",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new TimedTransition(600, "flash")
                        ),
                    new State("flash",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new Flash(0xFFFFFF, 0.5, 1),
                        new TimedTransition(200, "open")
                        ),
                    new State("open",
                        new TimedTransition(200, "fire")
                        ),
                    new State("fire",
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 1, 0, null) }, loop: false),
                        new TimedTransition(200, "gone")
                        ),
                    new State("gone",
                        new Decay(0)
                        )
                    ))
            .Init("Encore Huntress Statue", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Encore Trickster Statue", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Confuse Puppet Statue", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Bleed Puppet Statue", new State(new ConditionalEffect(ConditionEffectIndex.Invincible)))
            .Init("Encore Huntress",
                new State(
                    EncoreWake(1, -1, "hunt"),
                    new State("hunt",
                        new Prioritize(new Orbit(EncoreSpeed(3.75), 4, 20), new Wander(0.2)),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 2, 10, null) }, loopMs: 200),
                        new TossObject("Huntress Trap", 10, coolDown: 3420),
                        new HpLessTransition(0.44, "rage")
                        ),
                    EncoreRageGuard("rage", "rageopen"),
                    new State("rageopen",
                        new Flash(EncoreRage, 5, 5000),
                        new Prioritize(new Orbit(EncoreSpeed(3.75), 4, 20), new Wander(0.2)),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 2, 12, null) }, loopMs: 200),
                        new PuppetArenaIndigo(),
                        new TossObject("Huntress Trap", 10, coolDown: 2010)
                        )
                    ),
                new Threshold(0.01, new ItemLoot("2SorcererST3", 0.002)))
            .Init("Huntress Trap",
                new State(
                    new State("armed",
                        new ConditionalEffect(ConditionEffectIndex.Invincible),
                        new PlayerWithinTransition(3.5, "trip")
                        ),
                    new State("trip",
                        new Flash(0xFFFFFF, 0.3, 5),
                        new TimedTransition(400, "blast")
                        ),
                    new State("blast",
                        new EncoreVolleys(new[] { new EncoreVolley(0, 1, 8, 45, 0) }, loop: false),
                        new TimedTransition(200, "gone")
                        ),
                    new State("gone",
                        new Decay(0)
                        )
                    ))
            .Init("Encore Trickster",
                new State(
                    EncoreWake(-1, 1, "play"),
                    new State("play",
                        new Wander(0.05),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 1, 0, null) }, loopMs: 800),
                        new PuppetThrow(12, 150, EncoreRed, new Cooldown(1800, 600), radius: 2.5),
                        new HpLessTransition(0.82, "clones")
                        ),
                    new State("clones",
                        new Spawn("Puppet Clone", 3, 1.0, 999999),
                        new Prioritize(new Charge(EncoreSpeed(5.0), 10, 1200), new Wander(0.3)),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 1, 0, null) }, loopMs: 800),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 1, 4, 90, 225) }, firstMs: 2000, loopMs: 2400),
                        new PuppetThrow(12, 150, EncoreRed, new Cooldown(1800, 600), radius: 2.5),
                        new HpLessTransition(0.44, "rage")
                        ),
                    new State("rage",
                        new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                        new Flash(EncoreRage, 0.2, 7),
                        new TimedTransition(1400, "tricks")
                        ),
                    new State("tricks",
                        new Wander(0.05),
                        new EncoreVolleys(PuppetArenaTricks(), loopMs: 400),
                        new PuppetThrow(12, 150, EncoreRed, 1200, radius: 2.5),
                        new State("cloned", new EntitiesNotExistsTransition(30, "reclone", "Puppet Clone")),
                        new State("reclone",
                            new Spawn("Puppet Clone", 1, 1.0, 999999),
                            new TimedTransition(400, "cloned")
                            )
                        )
                    ),
                new Threshold(0.01, new ItemLoot("2SorcererST3", 0.002)))
            .Init("Puppet Clone",
                new State(
                    new State("mimic",
                        new Prioritize(new Follow(EncoreSpeed(3.0), 15, 4), new Wander(0.3)),
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 5, 30, null) }, firstMs: 1000, loopMs: 1600),
                        new EntitiesNotExistsTransition(40, "fade", "Encore Trickster")
                        ),
                    new State("fade",
                        new Flash(0x000000, 0.2, 5),
                        new TimedTransition(2000, "pop")
                        ),
                    new State("pop",
                        new EncoreVolleys(new[] { new EncoreVolley(0, 0, 4, 90, 0) }, loop: false),
                        new TimedTransition(200, "gone")
                        ),
                    new State("gone",
                        new Decay(0)
                        )
                    ))
            .Init("Confuse Puppet",
                new State(
                    EncoreWake(-1, -1, "dance"),
                    new State("dance",
                        new Orbit(EncoreSpeed(3.5), 6.4, 30, "Puppet Master v2", reverse: true),
                        EncoreChaosShots(),
                        new EncoreVolleys(EncoreChaosAimed, firstMs: 4000, loopMs: 4200),
                        new HpLessTransition(0.35, "rage")
                        ),
                    EncoreRageGuard("rage", "frenzy"),
                    new State("frenzy",
                        new Flash(EncoreRage, 5, 5000),
                        new Orbit(EncoreSpeed(7.0), 6.4, 30, "Puppet Master v2", reverse: true),
                        EncoreChaosShots(),
                        new EncoreVolleys(EncoreChaosAimed, firstMs: 4000, loopMs: 4200)
                        )
                    ),
                new Threshold(0.01, new ItemLoot("2SorcererST3", 0.002)))
            .Init("Bleed Puppet",
                new State(
                    EncoreWake(1, 1, "pain"),
                    new State("pain",
                        new Orbit(EncoreSpeed(3.5), 4.6, 30, "Puppet Master v2", reverse: true),
                        new EncoreVolleys(new[]
                        {
                            new EncoreVolley(0, 0, 1, 0, null), new EncoreVolley(600, 0, 1, 0, null), new EncoreVolley(600, 0, 1, 0, null),
                            new EncoreVolley(600, 0, 1, 0, null), new EncoreVolley(200, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210),
                            new EncoreVolley(400, 1, 4, 90, 240), new EncoreVolley(400, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210),
                            new EncoreVolley(400, 1, 4, 90, 240), new EncoreVolley(400, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210),
                            new EncoreVolley(400, 1, 4, 90, 240), new EncoreVolley(400, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210)
                        }),
                        new HpLessTransition(0.35, "rage")
                        ),
                    EncoreRageGuard("rage", "agony"),
                    new State("agony",
                        new Flash(EncoreRage, 5, 5000),
                        new Orbit(EncoreSpeed(5.8), 4.6, 30, "Puppet Master v2", reverse: true),
                        new EncoreVolleys(new[]
                        {
                            new EncoreVolley(0, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210), new EncoreVolley(400, 1, 4, 90, 240)
                        }, loopMs: 400)
                        )
                    ),
                new Threshold(0.01, new ItemLoot("2SorcererST3", 0.002)));

        private static readonly EncoreVolley[] EncoreChaosAimed =
        {
            new EncoreVolley(0, 0, 1, 0, null), new EncoreVolley(600, 0, 1, 0, null), new EncoreVolley(600, 0, 1, 0, null),
            new EncoreVolley(600, 0, 1, 0, null)
        };

        private static EncoreVolleys EncoreChaosShots()
        {
            return new EncoreVolleys(new[]
            {
                new EncoreVolley(0, 2, 3, 90, null, 180), new EncoreVolley(0, 1, 4, 90, null), new EncoreVolley(800, 2, 3, 90, null, 180),
                new EncoreVolley(400, 1, 4, 90, null), new EncoreVolley(400, 2, 3, 90, null, 180)
            }, loopMs: 800);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
