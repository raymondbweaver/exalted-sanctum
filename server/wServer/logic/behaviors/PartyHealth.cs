using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using db;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal static class PartyHealth
    {
        internal enum Rule { None, Boss, Minion, Encounter, Helper, RealmMinion, SculptorHelper, Sculptor, Sarcophagus }

        internal const int LookMs = 3000;
        private const double Near = 50;
        private const int NearFree = 4;
        private const double SarcophagusNear = 30;

        internal static int TestPlayers = 0;

        private static readonly Dictionary<string, Rule> named = new Dictionary<string, Rule>();
        private static readonly ConcurrentDictionary<ushort, Rule> rules = new ConcurrentDictionary<ushort, Rule>();

        static PartyHealth()
        {
            Add(Rule.Sarcophagus, "Active Sarcophagus");
            Add(Rule.Encounter, "New Pentaract Tower", "New Crystal Prisoner", "Jotunn", "GC Death Morel");
            Add(Rule.Helper, "Aerial Warship Crew", "Baneserpent Head 1", "Baneserpent Head 2", "Baneserpent Head 3", "Barnacle Rock",
                "Beached Cannon", "Bloodroot Heart White Blood Cell", "Deity Blaster", "Deity Defender", "Deity Overseer",
                "Flying Behemoth Tornado", "Galleon Parrot", "Goblin Patriarch Fire", "Goblin Patriarch Villager", "Legion Major",
                "Lich King Grave", "Mammoth City Rat", "New Hermit God Tentacle", "Possessed Small Pumpkin", "Resurrected Corpse",
                "Skeletal Centipede Segment A", "Skeletal Centipede Segment B", "Skeletal Centipede Segment C", "The Plague Doctor Cure A",
                "Tower Blue Cube", "Tower Bottom", "Tower Green Cube", "Tower Red Cube", "Tower Top", "Tower Yellow Cube");
            Add(Rule.RealmMinion, "EH Event Hive");
            Add(Rule.Sculptor, "Ice Sculptor Easy", "Ice Sculptor Hard", "Easy Ice Sculpture", "Hard Ice Sculpture");
            Add(Rule.SculptorHelper, "Ice Sculpture Minion");
            Add(Rule.Boss, "CR Gold Cnidarian", "Haunted Cemetery Boss Skuld Large Zombie", "Glowing Egg", "Glowing Egg 2",
                "Blue Son of Arachna Giant Egg Sac", "Green Son of Arachna Giant Egg Sac", "Red Son of Arachna Giant Egg Sac",
                "Silver Son of Arachna Giant Egg Sac", "Tomb Attacker", "Tomb Defender", "Tomb Support", "Confuse Puppet",
                "Encore Huntress", "Encore Trickster", "Puppet Clone");
            Add(Rule.Minion, "ExaltationBanner", "ExaltationBanner_ATT", "ExaltationBanner_DEF", "ExaltationBanner_DEX", "ExaltationBanner_LIFE",
                "ExaltationBanner_MANA", "ExaltationBanner_SPD", "ExaltationBanner_VIT", "ExaltationBanner_WIS");
            Add(Rule.Minion, "Haunted Cemetery Gates Large Pathfinder", "Haunted Cemetery Gates Large Possessed Child",
                "Haunted Cemetery Gates Large Werewolf", "Haunted Cemetery Graves Large Brawler", "Haunted Cemetery Graves Large Mummy",
                "Haunted Cemetery Graves Large Warrior", "KSW Mini Missile", "md2 CreepyHands", "md2 CreepyHead", "SulfW CatTail",
                "SulfW Root", "SulfW Rose Blue", "SulfW Rose Green", "SulfW Sludge", "SulfW Sludget", "SulfW Thornbush",
                "Crawling Creeper Spider", "Crawling Goliath Spider", "Crawling Hunter Spider", "Crawling Stalker Spider",
                "Crawling Weaver Spider");
        }

        private static void Add(Rule rule, params string[] ids)
        {
            foreach (var id in ids) named[id] = rule;
        }

        internal static Rule RuleOf(ObjectDesc desc)
        {
            return rules.GetOrAdd(desc.ObjectType, _ =>
            {
                Rule rule;
                if (named.TryGetValue(desc.ObjectId, out rule)) return rule;
                if (desc.HasLabel("ENCOUNTER") || desc.HasLabel("ADEPT_ENCOUNTER") || desc.HasLabel("VETERAN_ENCOUNTER")) return Rule.Encounter;
                return desc.HasLabel("HPSCALEONENTRY") ? Rule.Boss : Rule.None;
            });
        }

        internal static void Tick(Enemy enemy, Rule rule, RealmTime time, ref int left)
        {
            var world = enemy.Owner;
            if (world == null || world is Nexus || enemy.StateStorage.ContainsKey(HeroicHealthScale.Key)) return;
            if (rule == Rule.Sarcophagus)
            {
                if ((left -= time.thisTickTimes) > 0) return;
                left = LookMs;
                long more = Math.Max(0, PlayersNear(enemy, SarcophagusNear) - 1);
                enemy.ScaleTo((int) (enemy.BaseMaxHP * (100 + 50 * more + 4 * more * more) / 100));
                return;
            }
            bool sculptor = rule == Rule.Sculptor || rule == Rule.SculptorHelper;
            bool byPlace = sculptor || rule == Rule.Encounter || rule == Rule.Helper;
            if (world is GameWorld ? rule == Rule.Boss || rule == Rule.Minion : byPlace && !sculptor)
            {
                if (world is GameWorld || !enemy.ObjectDesc.HasLabel("HPSCALEONENTRY")) return;
                rule = Rule.Boss;
                byPlace = false;
            }
            if (byPlace)
            {
                if ((left -= time.thisTickTimes) > 0) return;
                left = LookMs;
                bool half = rule == Rule.Helper || rule == Rule.SculptorHelper;
                enemy.ScaleTo(BehaviorMath.EncounterMaxHp(enemy.BaseMaxHP, PlayersNear(enemy) - NearFree, half));
                return;
            }
            int players = PlayersIn(world);
            if (players == left) return;
            left = players;
            if (rule == Rule.Boss) HeroicHealthScale.Scale(enemy, HeroicHealthScale.DungeonBossShare, players);
            else MinionHealthScale.Scale(enemy, players, true);
        }

        internal static int PlayersIn(World world)
        {
            return TestPlayers > 0 ? TestPlayers : Math.Max(1, world.Players.Count);
        }

        private static int PlayersNear(Enemy enemy, double near = Near)
        {
            if (TestPlayers > 0) return TestPlayers;
            int n = 0;
            foreach (var p in enemy.Owner.Players.Values)
                if (p.Dist(enemy) <= near) n++;
            return n;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
