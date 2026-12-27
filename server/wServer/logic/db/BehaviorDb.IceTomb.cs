using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using db;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        private const int ArtifactEvery = 2410, AquaRingEvery = 5020;

        private _ IceTomb = () => Behav()
            .Init("Activator",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.StasisImmune)
                )
            )
            .Init("Ice Tomb Boss Anchor",
                new State(
                    new ConditionalEffect(ConditionEffectIndex.Invincible),
                    new SuicideAfterAbsorbing(3)
                )
            )
            .Init("Ice Tomb Support Statue",
                new State(new ConditionalEffect(ConditionEffectIndex.Invulnerable))
            )
            .Init("Ice Tomb Attacker Statue",
                new State(new ConditionalEffect(ConditionEffectIndex.Invulnerable))
            )
            .Init("Ice Tomb Defender Statue",
                new State(new ConditionalEffect(ConditionEffectIndex.Invulnerable))
            )
            .Init("Ice Tomb Defender",
                new State(
                    new PassDamageOnDeath("Ice Tomb Defender Soul"),
                    new IceTombFight()
                )
            )
            .Init("Ice Tomb Support",
                new State(
                    new PassDamageOnDeath("Ice Tomb Support Soul"),
                    new IceTombFight()
                )
            )
            .Init("Ice Tomb Attacker",
                new State(
                    new PassDamageOnDeath("Ice Tomb Attacker Soul"),
                    new IceTombFight()
                )
            )
            .Init("Ice Tomb Defender Soul", Soul(), SoulLoot("Frimarra"))
            .Init("Ice Tomb Support Soul", Soul(), SoulLoot("Enchanted Ice Shard"))
            .Init("Ice Tomb Attacker Soul", Soul(), SoulLoot("Ring of the Northern Light"))
            .Init("Ice Artifact 1", Artifact("Ice Tomb Support", null, null, IceArtifactShots))
            .Init("Ice Artifact 2", Artifact("Ice Tomb Support", "Ice Tomb Defender", "Ice Tomb Attacker", IceArtifactShots))
            .Init("Ice Artifact 3", Artifact("Ice Tomb Support", "Ice Tomb Attacker", "Ice Tomb Defender", IceArtifactShots))
            .Init("Aqua Artifact 1", Artifact("Ice Tomb Attacker", null, null, AquaArtifactShots))
            .Init("Aqua Artifact 2", Artifact("Ice Tomb Attacker", "Ice Tomb Defender", "Ice Tomb Support", AquaArtifactShots))
            .Init("Aqua Artifact 3", Artifact("Ice Tomb Attacker", "Ice Tomb Support", "Ice Tomb Defender", AquaArtifactShots))
            .Init("Shard Artifact 1", Artifact("Ice Tomb Defender", null, null, ShardArtifactShots))
            .Init("Shard Artifact 2", Artifact("Ice Tomb Defender", "Ice Tomb Support", "Ice Tomb Attacker", ShardArtifactShots))
            .Init("Shard Artifact 3", Artifact("Ice Tomb Defender", "Ice Tomb Attacker", "Ice Tomb Support", ShardArtifactShots))
            .Init("Ice Golem",
                new State(
                    new Prioritize(new Follow(2, 10, 0, land: true)),
                    new Shoot(1.4, count: 6, shootAngle: 60, projectileIndex: 1, coolDown: 1000),
                    new Shoot(1.4, count: 2, shootAngle: 9, projectileIndex: 0, coolDown: 1000)
                )
            );

        private static State Soul()
        {
            return new State(
                new ConditionalEffect(ConditionEffectIndex.Invincible),
                new PassDamageOnDeath("Ice Tomb Boss Anchor")
            );
        }

        private static ILootDef[] SoulLoot(string own)
        {
            return new ILootDef[]
            {
                new GuaranteedLoot(3, 0.1, 0,
                    new ItemLoot("Potion of Life", 1)
                ),
                new Threshold(0.01,
                    new ItemLoot("Mystery Stat Pot", 0.1),
                    new ItemLoot("Arctic Bow", 0.01),
                    new ItemLoot("Freezing Quiver", 0.01),
                    new ItemLoot(own, 0.01)
                )
            };
        }

        private static IStateChildren[] IceArtifactShots()
        {
            return new IStateChildren[]
            {
                new Shoot(16, count: 1, projectileIndex: 0, coolDown: ArtifactEvery),
                new Shoot(16, count: 2, shootAngle: 270, projectileIndex: 1, coolDown: ArtifactEvery)
            };
        }

        private static IStateChildren[] AquaArtifactShots()
        {
            return new IStateChildren[]
            {
                new Shoot(12, count: 1, projectileIndex: 0, coolDown: ArtifactEvery),
                new Shoot(12, count: 3, shootAngle: 120, projectileIndex: 0, coolDown: AquaRingEvery)
            };
        }

        private static IStateChildren[] ShardArtifactShots()
        {
            return new IStateChildren[] { new Shoot(4, count: 1, projectileIndex: 0, coolDown: 1000) };
        }

        private static State Artifact(string boss, string next, string last, System.Func<IStateChildren[]> shots)
        {
            if (next == null)
                return new State(Orbiting(boss, shots));
            return new State(
                new State("Normal", Orbiting(boss, shots, new EntityNotExistsTransition(boss, 50, "Next"))),
                new State("Next", Orbiting(next, shots, new EntityNotExistsTransition(next, 50, "Last"))),
                new State("Last", Orbiting(last, shots, new EntityNotExistsTransition(last, 50, "Suicide"))),
                new State("Suicide", new Suicide())
            );
        }

        private static IStateChildren[] Orbiting(string boss, System.Func<IStateChildren[]> shots, IStateChildren then = null)
        {
            var list = new System.Collections.Generic.List<IStateChildren> { new Prioritize(new Orbit(1.8, 3, 30, boss)) };
            list.AddRange(shots());
            if (then != null) list.Add(then);
            return list.ToArray();
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
