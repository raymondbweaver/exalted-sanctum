using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    public class FameCounter
    {
        private readonly Player player;
        private readonly HashSet<Projectile> projs = new HashSet<Projectile>();

        private readonly FameStats stats;
        private int elapsed;

        public FameCounter(Player player)
        {
            this.player = player;
            stats = player.Client.Character.FameStats;
        }

        public Player Host
        {
            get { return player; }
        }

        public void Shoot(Projectile proj)
        {
            stats.Shots++;
            projs.Add(proj);
        }

        public void Hit(Projectile proj, Enemy enemy)
        {
            if (projs.Contains(proj))
            {
                projs.Remove(proj);
                stats.ShotsThatDamage++;
            }
        }

        const int GodKillsStat = 8, CubeKillsStat = 10, OryxKillsStat = 11;

        public void Killed(Enemy enemy, bool killer, int slotId)
        {
            var kinds = new HashSet<int>();
            int[] listed;
            if (player.Manager.GameData.KillStats.TryGetValue(enemy.ObjectDesc.ObjectId, out listed))
                kinds.UnionWith(listed);
            if (enemy.ObjectDesc.God) kinds.Add(GodKillsStat);
            if (enemy.ObjectDesc.Cube) kinds.Add(CubeKillsStat);
            if (enemy.ObjectDesc.Oryx) kinds.Add(OryxKillsStat);
            bool god = kinds.Contains(GodKillsStat);

            if (god)
                stats.GodAssists++;
            else
                stats.MonsterAssists++;
            if (player.Quest == enemy)
                stats.QuestsCompleted++;
            if (killer)
            {
                if (!god)
                    stats.MonsterKills++;
                foreach (var k in kinds)
                    stats.Add(k);
            }
        }

        public void DungeonCompleted(int stat)
        {
            stats.Add(stat);
        }

        public static int DungeonStat(Enemy enemy)
        {
            if (enemy.Owner == null || enemy.Manager == null) return -1;
            var data = enemy.Manager.GameData;
            if (!data.DungeonBosses.Contains(enemy.ObjectDesc.ObjectId)) return -1;
            return data.DungeonStat(enemy.Owner.Name);
        }

        public void RemoveProjectile(Projectile projectile)
        {
            if(projs.Contains(projectile))
                projs.Remove(projectile);
        }

        public void LevelUpAssist(int count)
        {
            stats.LevelUpAssists += count;
        }

        public void TileSent(int num)
        {
            stats.TilesUncovered += num;
        }

        public void Teleport()
        {
            stats.Teleports++;
        }

        public void UseAbility()
        {
            stats.SpecialAbilityUses++;
        }

        public void DrinkPot()
        {
            stats.PotionsDrunk++;
        }

        public void Tick(RealmTime time)
        {
            elapsed += time.thisTickTimes;
            if (elapsed > 1000*60)
            {
                elapsed -= 1000*60;
                stats.MinutesActive++;
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
