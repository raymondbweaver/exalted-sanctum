using System;
using System.Linq;
using wServer.logic.behaviors;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int Second = 1000;

        private _ Allies = () =>
        {
            Ally("Esben Undead", () => new State(new AllyChase(6, 8, 2), new AllyShoot(600, 3, 18)));
            Ally("Healing Mushroom Extra Proc", () => new State(new AllyLife(6 * Second), new AllySpores()));
            Ally("Primal Propagation Proc", () => new State(new AllyLife(AllyPropagation.LifeMS), new AllyPropagation()));
            Ally("Mimic Crystal Clone", () => new State(new AllyLife(10 * Second), new AllyShoot(200)));
            foreach (var undead in InitDb.Manager.GameData.ObjectsOfClass("Undead"))
                Ally((string)undead.Value.Attribute("id"), () => new State(new AllyChase(6, 8, 2), new AllyShoot(800)));

            Ally("Acid Puddle", () => new State(new AllyLife(3 * Second), new AllyPulse(300, 300, 1.5f, Second, color: 0x66ff33)));
            Ally("Chocolate Puddle", () => new State(new AllyLife(3 * Second), new AllyPulse(300, 300, 1.5f, Second, color: 0x7b3f00)));
            foreach (var trap in new[] { "Aether Trap", "Tornado Trap" })
                Ally(trap, () => new State(new AllyLife(5 * Second),
                    new AllyAura(ConditionEffectIndex.Slowed, Second, 4.5f, 500, true),
                    new AllyAura(ConditionEffectIndex.Paralyzed, Second, 2.5f, 500, true)));
            Ally("Cranium Effect", () => new State(new AllyLife(5 * Second), new AllyFollow(8),
                new AllyPulse(150, 150, 6, 200, zap: true, color: 0x9b30ff)));
            foreach (var beam in new[] { "Divinity Effect", "Eternal Echo Effect" })
                Ally(beam, () => new State(new AllyPulse(600, 800, 2.25f, 0, count: 1, attackScaled: true, color: 0xfff5c7)));
            Ally("Homing Square", () => new State(new AllyLife(1600), new AllyChase(6, 6),
                new AllyPulse(80, 115, 1, 200, attackScaled: true)));
            Ally("Helping Hands", () => new State(new AllyLife(3 * Second),
                new AllyPulse(150, 150, 6, Second, cond: ConditionEffectIndex.Slowed, condMS: 800, color: 0xc0c0c0)));
            Ally("Genesis Spell Portal Rand", () => new State(new AllyLife(4 * Second), new AllyPulse(125, 125, 5, 400, zap: true, color: 0xb469ff)));
            Ally("Wood Totems Equipment Helper Object", () => new State(new AllyPulse(250, 250, 4, 0, count: 1, color: 0x3fa9ff)));
            var storm = new[] { new[] { 100, 200 }, new[] { 100, 200 }, new[] { 120, 240 }, new[] { 140, 280 } };
            for (int i = 0; i < 4; i++)
            {
                var dmg = storm[i];
                Ally("Storm Totem " + (i + 1), () => new State(new AllyLife(10 * Second),
                    new AllyPulse(dmg[0], dmg[1], 5, Second, cond: ConditionEffectIndex.Paralyzed, condMS: 300, zap: true, color: 0x7df9ff)));
            }
            Ally("Storm2BardST1A", () => new State(new AllyPulse(1200, 1200, 3, 0, count: 1, color: 0x7df9ff)));
            Ally("Storm2BardST1B", () => new State(new AllyPulse(200, 250, 2, 150, count: 7, color: 0x7df9ff)));
            Ally("Totem", () => new State(new AllyPulse(100, 100, 5, 3 * Second, delayMS: 3 * Second)));
            Ally("Totem A", () => new State(new AllyPulse(200, 200, 5, 3 * Second, delayMS: 3 * Second)));
            Ally("Totem B", () => new State(new AllyPulse(200, 200, 5, 3 * Second, delayMS: 3 * Second)));
            Ally("Pollen Poison Object", () => new State(new AllyLife(3 * Second), new AllyPulse(120, 200, 10, Second, color: 0xffd700)));

            Ally("Healing Shroom", () => new State(new AllyLife(6 * Second), new AllyAura(ConditionEffectIndex.Healing, Second, 6, 500, false)));
            Ally("Killer Shroom", () => new State(new AllyLife(4800), new AllyPulse(1000, 1000, 3, 1200, delayMS: 1200, color: 0xff1919)));
            Ally("Crystal Sentry", () => new State(new AllyLife(5 * Second), new AllyStrike(450, 450, 8, 800)));
            foreach (var pet in new[] { "Concertina Big Parrot", "Ghost Bell Big Fish", "Joker Timbrel Big Jester" })
                Ally(pet, () => new State(new AllyLife(3 * Second), new AllyLoop(2, 180, Second), new AllyPulse(450, 450, 2, Second)));
            foreach (var bottle in new[] { "CR Friendly Cnidarian", "Lemonade Glass" })
                Ally(bottle, () => new State(new AllyPulse(833, 834, 4, Second, count: 3, color: 0xffa447)));
            Ally("Bottled Lightning", () => new State(new AllyPulse(300, 300, 2, 0, count: 1, cond: ConditionEffectIndex.Stasis, condMS: 1800,
                color: 0x7df9ff)));
            for (int i = 0; i < 4; i++)
            {
                int corner = i;
                Ally("Genesis Spell Portal " + (i + 1), () => new State(new AllyLife(4 * Second), new AllyOffset(2, 45 + 90 * corner),
                    new AllyPulse(350, 350, 6, 400, zap: true, color: 0xb469ff)));
            }
            foreach (var bomb in new[] { "Hanagasaku Bud Bomb", "Igneous Starblossom Bomb" })
                Ally(bomb, () => new State(new AllyPulse(1000, 1000, 3.5f, 0, delayMS: 800, count: 1, color: 0xffce00)));
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                Ally("AoOPoison Cluster " + (i + 1), () => new State(new AllyOffset(1.5f, 90 + 120 * k),
                    new AllyPulse(550, 550, 2.5f, 0, count: 1, color: 0xa31026)));
            }
            Ally("Lullaby Pharaoh Mask", () => new State(new AllyLife(4 * Second), new AllyAura(ConditionEffectIndex.Weak, 3 * Second, 3, Second, true)));
            Ally("Motivational Megaphone Effect", () => new State(new AllyAura(ConditionEffectIndex.Berserk, 4 * Second, 4, 0, false, count: 1)));
            Ally("Mouse Trap Rat", () => new State(new AllyLife(6 * Second), new AllyStrike(100, 100, 4, Second)));
            Ally("Mouse Trap Object", () => new State(new AllyLife(12 * Second)));
            Ally("Oryx's Escutcheon Effect 1", () => new State(new AllyPulse(1000, 1200, 2.75f, 400, count: 3, cond: ConditionEffectIndex.Stunned,
                condMS: 2 * Second, color: 0xfff5c7)));
            Ally("Jotunn Sword Spike", () => new State(new AllyLife(11 * Second),
                new State("armed", new AllyNearTransition(0.75f, "burst"), new TimedTransition(10 * Second, "burst")),
                new State("burst", new AllyPulse(200, 300, 2, 0, count: 1, attackScaled: true, color: 0x9fd8ff))));
            Ally("Painbow Bomb", () => new State(new AllyLife(7200), new AllyPulse(10, 60, 2, 600)));
            Ally("Runic Tundra Spell Object", () => new State(new AllyLife(6 * Second), new AllyPulse(110, 160, 5, 600, color: 0x9fd8ff)));
            foreach (var blast in new[] { "S.H.E.A.T.H. Blast", "Vindication Sheath Blast" })
                Ally(blast, () => new State(new AllyPulse(450, 450, 4, 0, count: 1, color: 0x88ff00)));
            Ally("Ocular Entrapment Eyebawl", () => new State(new AllyLife(10 * Second), new AllyEyebawl()));

            foreach (var turret in new[] { "Gun Turret", "Gun Critter" })
            {
                Ally(turret, () => new State(new AllyLife(6 * Second), new AllyShoot(200)));
                Ally(turret + " Boost", () => new State(new AllyLife(6 * Second), new AllyShoot(200)));
            }
            foreach (var turret in new[] { "Heavy Gun Turret", "Heavy Gun Critter" })
            {
                Ally(turret, () => new State(new AllyLife(6 * Second), new AllyShoot(Second, 3, 15)));
                Ally(turret + " Boost", () => new State(new AllyLife(6 * Second), new AllyShoot(Second, 3, 15)));
            }
            foreach (var turret in new[] { "Shield Turret", "Shield Snowflake" })
            {
                Ally(turret, () => new State(new AllyLife(6 * Second), new AllyRing(400, Flail(3), spinDegrees: 30, need: 12)));
                Ally(turret + " Boost", () => new State(new AllyLife(6 * Second), new AllyRing(400, Flail(5), spinDegrees: 30, need: 12)));
            }
            foreach (var decoy in new[] { "", " W", " A", " R", " WA", " WR", " AR", " WAR" })
                Ally("Daeva Decoy" + decoy, () => new State(new AllyDecoy(), new AllyShoot(500)));
            Ally("EH Ability Bee 1", () => new State(new AllyLife(6 * Second), new AllyFollow(8),
                new AllyStrike(120, 120, 4, 600, ConditionEffectIndex.Curse, 4 * Second, condAfterMS: 1600)));
            for (int i = 2; i <= 3; i++)
                Ally("EH Ability Bee " + i, () => new State(new AllyLife(6 * Second), new AllyFollow(8), new AllyStrike(120, 120, 4, 600)));
            Ally("Death Caster", () => new State(new AllyFollow(6), new AllyPulse(100, 150, 4.5f, 600, armorPierce: true, color: 0x6a0dad)));
            Ally("Light Caster", () => new State(new AllyHeal(80, 5, Second, 5)));
            foreach (var circle in new[] { "Ritual Circle Helper 1", "Love Witch Circle Helper 1" })
                Ally(circle, () => new State(new AllyPulse(225, 275, 3, Second, centreMin: 1350, centreMax: 1650, color: 0x8b0000, fadePercent: 15),
                    new AllyAura(ConditionEffectIndex.Healing, Second, 3, 500, false), new AllyAura(ConditionEffectIndex.Berserk, Second, 3, 500, false)));
            foreach (var circle in new[] { "Ritual Circle Helper 2", "Love Witch Circle Helper 2" })
                Ally(circle, () => new State(new AllyPulse(225, 275, 3, Second, centreMin: 1350, centreMax: 1650, color: 0x8b0000, fadePercent: 15),
                    new AllyAura(ConditionEffectIndex.Healing, Second, 3, 500, false), new AllyAura(ConditionEffectIndex.Slowed, Second, 3, 500, true)));
            Ally("Laser Rifle Homing Rocket", () => new State(new AllyLife(3 * Second), new AllyChase(8, 10),
                new AllyPulse(400, 500, 3, 0, count: 1, attackScaled: true, trigger: 1, color: 0xff6600)));
            Ally("Neo Laser Rifle Homing Rocket", () => new State(new AllyLife(3 * Second), new AllyChase(8, 10),
                new AllyPulse(450, 550, 3, 0, count: 1, attackScaled: true, trigger: 1, color: 0xff6600)));
            Ally("tD Cloak Burst", () => new State(new AllyFollow(0), new AllyPulse(600, 600, 4.5f, 400, color: 0x4b0082)));
            Ally("Wandering Soul", () => new State(new AllyLife(6 * Second), new AllyStrike(250, 250, 4, Second)));
            Ally("Slowing Aura", () => new State(new AllyLife(9 * Second), new AllyAura(ConditionEffectIndex.Slowed, Second, 6, 500, true)));
            foreach (var shard in new[] { "ConflictSummon", "TerrorSummon" })
                Ally(shard, () => new State(new AllyLife(8 * Second), new AllyChase(1.5f, 10), new AllyPulse(300, 300, 5, 1200)));
            foreach (var cuboid in new[] { "Bow Cuboid", "Dagger Cuboid", "Katana Cuboid", "Staff Cuboid", "Sword Cuboid", "Wand Cuboid" })
                Ally(cuboid, () => new State(new AllyLife(8 * Second), new AllyStrike(0, 0, 0, 200)));
            foreach (var star in new[] { "Friendly Neighborhood Gemstone", "Friendly Neighborhood Gemstone Valentine's Set" })
                Ally(star, () => new State(new AllyLife(5 * Second), new AllyStrike(250, 300, 0, Second, ConditionEffectIndex.Exposed, 3 * Second)));
            Ally("2RogueSTBat", () => new State(new AllyStrike(60, 80, 0, 400)));
            foreach (var prism in new[] { "Echoes Prism Summon", "Vindication Prism Summon" })
                Ally(prism, () => new State(new AllyLife(4 * Second), new AllyDecoy(), new AllyFollow(8), new AllyShoot(100, kinds: new[] { 1, 2 })));
            Ally("Summon Skeleton Defend", () => new State(new AllyLife(10 * Second), new AllyShoot(800), new AllyBurst(50, 5)));
            foreach (var golem in new[] { "2SummonerST1A", "2SummonerST1B", "Chocolate Golem 1", "Chocolate Golem 2" })
                Ally(golem, () => new State(new AllyReflect()));
            Ally("Barnacle Summon", () => new State(new AllyLife(8 * Second), new AllyFollow(6), new AllyBarnacle(500)));

            foreach (var pet in new[] { "Summon Bear", "Summon Cat", "Summon Fox", "Summon Hydroflow", "Summon Legion Elite Familiar",
                "Summon Panther", "Summon Polar Bear", "Summon Raccoon", "Summon Rat", "Summon Squirrel", "Summon T8", "Summon Wolf",
                "Summon Fiery Dragon", "Summon Steed", "Summon Minotaur", "Summon Rabbit", "Recursion Mace LargeSummon" })
                Ally(pet, () => new State(new AllyWander(5, 8, 2), new AllyShoot(Second)));
            foreach (var bird in new[] { "HWizSTCreepSTSkull", "HWizSTCreepSTStaff", "WizSTCreepSTFire", "WizSTCreepSTIce",
                "Frozen Golem Shard Summon", "Frozen Golem Frost Summon" })
                Ally(bird, () => new State(new AllyLife(4800), new AllyWander(5, 8, 2), new AllyShoot(Second)));
            Ally("Summon Royal Knight", () => new State(new AllyWander(5, 8, 2), new AllyShoot(Second, kinds: new[] { 0, 1, 2 })));
            Ally("Summon Royal Knight (Rehearsal)", () => new State(new AllyWander(5, 8, 2), new AllyShoot(Second, kinds: new[] { 0, 1, 2 })));
            foreach (var orb in new[] { "Vindication Orb Summon", "Vision of Draconis Summon" })
                Ally(orb, () => new State(new AllyWander(5, 8, 2), new AllyShoot(300, growMS: 100),
                    new AllyPulse(140, 140, 2.5f, Second, cond: ConditionEffectIndex.Curse, condMS: 2 * Second, color: 0x8b00ff)));
            Ally("Shroud Slime", () => new State(new AllyLife(4 * Second), new AllyChase(6, 8, 2),
                new AllyShoot(Second, pick: new[] { new[] { 0 }, new[] { 1 } })));
            Ally("Summon Skeleton Attack", () => new State(new AllyLife(5 * Second), new AllyChase(6, 8, 2), new AllyShoot(800), new AllyBurst(50, 5)));
            Ally("Summon Spider", () => new State(new AllyCircle(2, 2), new AllyShoot(400)));
            Ally("Summon Scarecrow", () => new State(new AllyDecoy(), new AllyShoot(Second, kinds: new[] { 0, 1, 2, 3 }, reach: 6, activeMS: 6 * Second)));
            Ally("Summon Berdtha", () => new State(new AllyShoot(Second, kinds: new[] { 0, 1, 2, 3, 4 })));
            Ally("2Kensei ST Summon", () => new State(new AllyShoot(300, kinds: new[] { 0, 1, 2 })));
            Ally("Summon Komainu", () => new State(new AllyLife(8 * Second),
                new AllyAura(ConditionEffectIndex.Armored, Second, 3, 500, false), new AllyAura(ConditionEffectIndex.Damaging, Second, 3, 500, false)));
            Ally("Summon Duality Ring", () => new State(new AllyHeal(200, 4, Second, 10, count: 1),
                new AllyAura(ConditionEffectIndex.Healing, Second, 4, 500, false), new AllyShoot(Second, kinds: new[] { 0, 1 })));
            foreach (var pick in new[] { "Stone", "Iron", "Emerald", "Diamond" })
                Ally(pick + " Pickaxe Helper Object", () => new State(new AllyIdle()));

            foreach (var merv in new[] { "CreepST1", "HCreepST1" })
                Ally(merv, () => new State(
                    new State("stable", new AllyWander(5, 8, 2), new AllyShoot(Second, kind: 1), new TimedTransition(5 * Second, "unstable")),
                    new State("unstable", new AllyShoot(600, 3, 20, volleys: 3, leave: false), new TimedTransition(1800, "explode")),
                    new State("explode", new AllyPulse(1250, 1250, 4.5f, 0, count: 1, color: 0xff6600))));
            Ally("Rectangular Prism Summon", () => new State(
                new State("chase", new AllyWander(6, 4, 0.3f), new AllyIdle(), new AllyNearTransition(0.5f, "implode"),
                    new TimedTransition(4 * Second, "implode")),
                new State("implode", new AllyDecoy(), new AllyRing(Second, new[] { new[] { 0, 4, 0 }, new[] { 1, 8, 22 }, new[] { 2, 4, 45 } }, volleys: 1,
                    leave: false), new TimedTransition(5 * Second, "gone")),
                new State("gone", new AllyLeave())));
            Ally("Esben Spell Icicle", () => new State(new AllyRing(0, new[] { new[] { 0, 6, 0 } }, delayMS: Second, volleys: 1, leave: false),
                new AllyRing(0, new[] { new[] { 1, 12, 15 } }, delayMS: Second, volleys: 1, armorPierce: true)));
            Ally("Kogbold Firework", () => new State(
                new AllyRing(300, new[] { new[] { 4, 8, 0 } }, volleys: 6, leave: false, armorPierce: true),
                new AllyRing(300, new[] { new[] { 0, 8, 0 }, new[] { 1, 8, 0 }, new[] { 2, 8, 0 }, new[] { 3, 8, 0 } }, volleys: 6,
                    scatter: 2, pickOne: true)));
            var swords = new[] { "A", "B", "C" };
            for (int i = 0; i < 3; i++)
            {
                int k = i;
                foreach (var rehearsal in new[] { "", " (Rehearsal)" })
                    Ally("Sentinel Waki Object " + swords[k] + rehearsal, () => new State(new AllyOffset(1, 90 + 120 * k),
                        new AllyShoot(Second, kind: 2, delayMS: 500, volleys: 1)));
            }
            foreach (var impact in new[] { "Egg Basher Impact", "Seismic Flail Impact" })
                Ally(impact, () => new State(new AllyPulse(330, 395, 1.5f, 0, count: 1, cond: ConditionEffectIndex.Stunned, condMS: 1500,
                    color: 0xc8a165)));

            foreach (var mark in new[] { "Polarity Poison Effect 1", "Polarity Poison Effect 2", "Polarity Poison Effect 3", "Polarity Poison Effect 4" })
                foreach (var twin in new[] { "", " (Rehearsal)" })
                    Ally(mark + twin, () => new State(new AllyLife(1500), new AllyIdle()));
            Ally("Chaotic Scripture Effect", () => new State(new AllyLife(Second), new AllyIdle()));
            Ally("Command Cornea Glyph", () => new State(new AllyLife(2 * Second), new AllyIdle()));
            foreach (var costume in new[] { "Heavy A", "Heavy B", "Leather A", "Leather B", "Robe A", "Robe B" })
                Ally("Halloween 2024 " + costume + " Helper", () => new State(new AllyLife(Second), new AllyIdle()));
            foreach (var bag in new[] { "Fake White Bag", "Real White Bag" })
                Ally(bag, () => new State(new AllyLife(10 * Second), new AllyIdle()));

            Ally("Bachelor's Tuxedo Coin", () => new State(new AllyPulse(500, 600, 4, 500, count: 6, color: 0xffd700)));
            Ally("Holy Order's Habit Cross", () => new State(new AllyLife(6 * Second), new AllyMana(200),
                new AllyAura(ConditionEffectIndex.Healing, Second, 5.5f, 500, false)));
            Ally("Red Riding Dress Bomb", () => new State(new AllyPulse(2400, 2600, 3, 0, count: 1, armorPierce: true, color: 0xff3030)));
            Ally("Haori of the Wind Sakura Flower", () => new State(new AllyLife(5 * Second), new AllyShoot(100, kinds: new[] { 0, 1 })));

            Ally("tastyTreat", () => new State(new AllyLife(10 * Second), new AllyPickup()));
            Ally("Gambler's Fate Effect", () => new State(new AllyLife(20 * Second), new AllyCoin()));

            Ally("Friendly Ase", () => new State(new AllyLife(8 * Second), new AllyAura(ConditionEffectIndex.Berserk, Second, 3, 500, false)));
            Ally("tD Cloak Burst Dummy", () => new State(new AllyLife(8 * Second), new AllyIdle()));

            Ally("Spooky Boi Proc Base", () => new State(new AllyLife(4 * Second), new AllyChase(7, 10),
                new AllyPulse(150, 150, 2, 0, count: 1, trigger: 0.75f, color: 0xc8f0ff)));
            Ally("Spooky Boi Proc Armor", () => new State(new AllyLife(4 * Second), new AllyChase(7, 10),
                new AllyPulse(300, 300, 2, 0, count: 1, trigger: 0.75f, color: 0xc8f0ff)));
            Ally("Spooky Boi Proc Ring", () => new State(new AllyLife(4 * Second), new AllyChase(7, 10),
                new AllyPulse(150, 150, 2, 0, count: 1, trigger: 0.75f, cond: ConditionEffectIndex.Curse, condMS: 3 * Second, color: 0xc8f0ff)));
            Ally("Spooky Boi Proc Full", () => new State(new AllyLife(4 * Second), new AllyChase(7, 10),
                new AllyPulse(300, 300, 2, 0, count: 1, trigger: 0.75f, cond: ConditionEffectIndex.Curse, condMS: 3 * Second, color: 0xc8f0ff)));

            foreach (var leech in new[] { "Plague Leech", "Void Leech" })
            {
                Ally(leech, () => new State(new AllyDrain(50, 6, 500), new AllyBurst(150, 4)));
                Ally(leech + " Heal Zap", () => new State(new AllyDrain(50, 6, 500, healZap: 3), new AllyBurst(150, 4)));
                Ally(leech + " Damage AOE", () => new State(new AllyDrain(50, 6, 500), new AllyBurst(150, 4, 300, 300, 4)));
                Ally(leech + " Damage AOE and Zap", () => new State(new AllyDrain(50, 6, 500, healZap: 3), new AllyBurst(150, 4, 300, 300, 4)));
            }
            Ally("Friendly Ice Sculpture", () => new State(new AllyLife(20200), new AllySculpture(1600)));
            Ally("Friendly Ice Sculpture 2", () => new State(new AllyLife(20200), new AllySculpture(1200)));
            Ally("Invisileech", () => new State(new AllyDetonate("Leech")));

            Ally("Sigil Head", () => new State(new AllyLife(9 * Second), new AllyPulse(100, 100, 1.5f, 500, color: 0xe8e0c8)));

            Ally("MV Hanabi Summon", () => new State(new AllyWander(6, 8, 2), new AllySpirit()));
            foreach (var pile in new[] { "Tezutsu Hanabi Object 0", "Tezutsu Hanabi 2 Object" })
                Ally(pile, () => new State(new AllyLife(5 * Second), new AllyIdle()));

            Ally("Communal Sapling", () => new State(new AllySapling()));
            Ally("Summon Sprite Tree", () => new State(new AllySpriteTree(5 * Second)));

            foreach (var eye in new[] { "AoO Summon", "AoO Summon Big" })
                Ally(eye, () => new State(new AllyBeam(Second, 5)));

            Ally("RefractionSummon1", () => new State(new AllyLife(5 * Second), new AllyMirror(2, 3, 0, 400)));
            Ally("RefractionSummon2", () => new State(new AllyLife(5 * Second), new AllyMirror(2, 3, 180, 400)));

            Ally("Kensei ST Summon", () => new State(new AllyFollow(6), new AllyRing(200, new[] { new[] { 0, 1, 0 } }, spinDegrees: 45, need: 10)));

            Ally("Summon Bee", () => new State(new AllyShoot(800)));
            foreach (var beast in new[] { "Summon Raptor", "Summon Raptor Strong", "Summon Skeletosaur", "Summon Skeletosaur Strong" })
                Ally(beast, () => new State(new AllyShoot(500)));
            foreach (var twin in new[] { "", " (Rehearsal)" })
            {
                Ally("Summon Royal Archer" + twin, () => new State(new AllyShoot(Second)));
                Ally("Summon Royal Raider" + twin, () => new State(new AllyShoot(500)));
            }
            foreach (var season in new[] { "Spring", "Summer", "Autumn", "Winter" })
                Ally("MV Sheath Summon " + season, () => new State(new AllyShoot(Second, kinds: Enumerable.Range(0, 15).ToArray(), volleys: 1, leave: false)));
            return Behav();
        };

        private static int[][] Flail(int pieces)
        {
            return Enumerable.Range(0, pieces).Select(k => new[] { k, 4, 0 }).ToArray();
        }

        private static void Ally(string id, Func<State> state)
        {
            var ids = InitDb.Manager.GameData.IdToObjectType;
            foreach (var name in new[] { id, id + " Shiny" })
                if (name != null && ids.ContainsKey(name) && !InitDb.Definitions.ContainsKey(ids[name]))
                    Behav().Init(name, state());
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
