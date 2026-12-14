using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const float PuppetArenaWalkEnd = 3.38f;

        static partial void OryxmaniaPuppetForms()
        {
            ArenaForm("Puppet Master v2", PuppetArenaMaster(), PuppetArenaLoot());
            ArenaForm("Encore Huntress", PuppetArenaHuntress(), PuppetArenaPuppetLoot());
            ArenaForm("Encore Trickster", PuppetArenaTrickster(), PuppetArenaPuppetLoot());
            ArenaForm("Puppet Clone", PuppetArenaClone());
            ArenaForm("Confuse Puppet", PuppetArenaChaos(), PuppetArenaPuppetLoot());
            ArenaForm("Bleed Puppet", PuppetArenaPain(), PuppetArenaPuppetLoot());
        }

        private static State PuppetArenaPose(string name, string style, int ms)
        {
            return new State(name + "pose", new SetStyle(style), new TimedTransition(ms, name + "still"));
        }

        private static State PuppetArenaStill(string name)
        {
            return new State(name + "still", new SetStyle(""));
        }

        private static State PuppetArenaAwakening(string name, double hold, string taunt, string next, params string[] statuesAndPuppets)
        {
            var puppets = new string[statuesAndPuppets.Length / 2];
            for (int i = 1; i < statuesAndPuppets.Length; i += 2) puppets[i / 2] = statuesAndPuppets[i];
            return new State(name,
                new PuppetHold(hold),
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new SetStyle(""),
                new Taunt(taunt),
                new EncoreAwaken(statuesAndPuppets),
                EncoreSpiral(),
                new State(name + "wake", new TimedTransition(1000, name + "fight")),
                new State(name + "fight", new EntitiesNotExistsTransition(40, next, puppets))
                );
        }

        private static State PuppetArenaWake(float endX, float endY, string next)
        {
            return new State("wake",
                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                new MoveTo(endX, endY, EncoreSpeed(0.75), once: true, isMapPosition: true),
                new TimedTransition(4600, next)
                );
        }

        private static HeroicHealthScale PuppetArenaScale()
        {
            return new HeroicHealthScale(HeroicHealthScale.DungeonBossShare);
        }

        private static State PuppetArenaMaster()
        {
            return new State(
                new PuppetArenaDeath(),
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
                            new HpLessTransition(0.8, "huntress")
                            )
                        ),
                    new State("acts",
                        new PuppetSummon(new[] { "HomingFire" }, 1, 200, first: true),
                        PuppetArenaAwakening("huntress", 0.8, "Awaken, my dear puppet. Hunt them down!", "prized",
                            "Encore Huntress Statue", "Encore Huntress"),
                        new State("prized",
                            new Taunt("How dare you destroy my prized puppet! You shall pay for this with your life!"),
                            new SetStyle("SetAlt1"),
                            new EncoreVolleys(new[] { new EncoreVolley(0, 1, 12, 30, 270) }, loopMs: 1000),
                            new EncoreVolleys(new[] { new EncoreVolley(0, 4, 3, 9, null) }, loopMs: 1000),
                            new HpLessTransition(0.6, "trickster"),
                            new State("prizedguard",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(2200, "prizedopen")
                                ),
                            new State("prizedopen")
                            ),
                        PuppetArenaAwakening("trickster", 0.6, "Awaken, my dear puppet. Fear its blades!", "suffer",
                            "Encore Trickster Statue", "Encore Trickster"),
                        new State("suffer",
                            new Taunt("No! You will suffer for destroying my precious puppets!"),
                            new Flash(0x6DCFF6, 0.5, 2),
                            new EncoreVolleys(EncoreFans, firstMs: 1000, loopMs: 400),
                            new HpLessTransition(0.4, "pair"),
                            new State("sufferguard",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new TimedTransition(1200, "sufferbrace")
                                ),
                            new State("sufferbrace",
                                new ConditionalEffect(ConditionEffectIndex.Invulnerable),
                                new ConditionalEffect(ConditionEffectIndex.Armored),
                                new SetStyle("SetAlt1"),
                                new TimedTransition(2000, "sufferopen")
                                ),
                            new State("sufferopen",
                                new ConditionalEffect(ConditionEffectIndex.Armored)
                                )
                            )
                        ),
                    PuppetArenaAwakening("pair", 0.4, "Awaken, my puppets, and avenge your fallen brethren. Destroy these so-called heroes, leave them to rot here and become one with the dust.",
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
                            new TimedTransition(8040, "barrageE"),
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
                        EncoreBarrageSide("barrageN", 270, "rend")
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
                );
        }

        private static State PuppetArenaHuntress()
        {
            return new State(
                PuppetArenaScale(),
                PuppetArenaWake(PuppetArena.BossX - PuppetArenaWalkEnd, PuppetArena.BossY + PuppetArenaWalkEnd, "hunt"),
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
                );
        }

        private static State PuppetArenaTrickster()
        {
            return new State(
                PuppetArenaScale(),
                PuppetArenaWake(PuppetArena.BossX + PuppetArenaWalkEnd, PuppetArena.BossY - PuppetArenaWalkEnd, "play"),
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
                );
        }

        private static EncoreVolley[] PuppetArenaTricks()
        {
            var v = new System.Collections.Generic.List<EncoreVolley>();
            for (int round = 0; round < 6; round++)
            {
                double first = round < 3 ? 350 : 35;
                for (int k = 0; k < 4; k++)
                    v.Add(new EncoreVolley(k == 0 && round > 0 ? 400 : 0, 1, 3, 10, first + 90 * k));
            }
            return v.ToArray();
        }

        private static State PuppetArenaClone()
        {
            return new State(
                PuppetArenaScale(),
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
                );
        }

        private static State PuppetArenaChaos()
        {
            return new State(
                PuppetArenaScale(),
                PuppetArenaWake(PuppetArena.BossX + PuppetArenaWalkEnd, PuppetArena.BossY + PuppetArenaWalkEnd, "dance"),
                new State("dance",
                    new Orbit(EncoreSpeed(3.5), 6.4, 30, "Puppet Master v2"),
                    EncoreChaosShots(),
                    new EncoreVolleys(EncoreChaosAimed, firstMs: 4000, loopMs: 4200),
                    new HpLessTransition(0.35, "rage")
                    ),
                EncoreRageGuard("rage", "frenzy"),
                new State("frenzy",
                    new Flash(EncoreRage, 5, 5000),
                    new Orbit(EncoreSpeed(10.5), 4.1, 30, "Puppet Master v2", reverse: true),
                    EncoreChaosShots(),
                    new EncoreVolleys(EncoreChaosAimed, firstMs: 4000, loopMs: 4200)
                    )
                );
        }

        private static State PuppetArenaPain()
        {
            return new State(
                PuppetArenaScale(),
                PuppetArenaWake(PuppetArena.BossX - PuppetArenaWalkEnd, PuppetArena.BossY - PuppetArenaWalkEnd, "pain"),
                new State("pain",
                    new Orbit(EncoreSpeed(4.7), 2.5, 30, "Puppet Master v2", reverse: true),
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
                    new Orbit(EncoreSpeed(7.7), 4.1, 30, "Puppet Master v2", reverse: true),
                    new EncoreVolleys(new[]
                    {
                        new EncoreVolley(0, 1, 4, 90, 180), new EncoreVolley(400, 1, 4, 90, 210), new EncoreVolley(400, 1, 4, 90, 240)
                    }, loopMs: 400)
                    )
                );
        }

        private static ILootDef[] PuppetArenaLoot()
        {
            return new ILootDef[]
            {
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
            };
        }

        private static ILootDef[] PuppetArenaPuppetLoot()
        {
            return new ILootDef[] { new Threshold(0.01, new ItemLoot("2SorcererST3", 0.002)) };
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
