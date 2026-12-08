using System;
using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.logic
{
    public class DamageCounter
    {
        private Enemy enemy;
        private readonly WeakDictionary<Player, int> hitters = new WeakDictionary<Player, int>();

        public DamageCounter(Enemy enemy)
        {
            this.enemy = enemy;
        }

        public Enemy Host
        {
            get { return enemy; }
        }

        public Projectile LastProjectile { get; private set; }
        public Player LastHitter { get; private set; }

        public DamageCounter Corpse { get; set; }
        public DamageCounter Parent { get; set; }

        public int Absorbed { get; private set; }

        public void Absorb(DamageCounter other)
        {
            DamageCounter from = other.Parent ?? other;
            foreach (var i in from.hitters)
            {
                int total;
                if (!hitters.TryGetValue(i.Key, out total)) total = 0;
                hitters[i.Key] = total + i.Value;
            }
            if (from.LastHitter != null)
            {
                LastHitter = from.LastHitter;
                LastProjectile = from.LastProjectile;
            }
            Absorbed++;
        }

        public void TransferTo(DamageCounter other)
        {
            DamageCounter from = Parent ?? this, to = other.Parent ?? other;
            if (from == to) return;
            foreach (var i in from.hitters)
            {
                int total;
                if (!to.hitters.TryGetValue(i.Key, out total)) total = 0;
                to.hitters[i.Key] = total + i.Value;
            }
            if (from.LastHitter != null)
            {
                to.LastHitter = from.LastHitter;
                to.LastProjectile = from.LastProjectile;
            }
            from.hitters.Clear();
        }

        public void UpdateEnemy(Enemy enemy)
        {
            this.enemy = enemy;
        }

        public void HitBy(Player player, RealmTime time, Projectile projectile, int dmg)
        {
            int totalDmg;
            if (!hitters.TryGetValue(player, out totalDmg))
                totalDmg = 0;
            totalDmg += dmg;
            hitters[player] = totalDmg;

            LastProjectile = projectile;
            LastHitter = player;

            player.FameCounter.Hit(projectile, enemy);
        }

        public Tuple<Player, int>[] GetPlayerData()
        {
            if (Parent != null)
                return Parent.GetPlayerData();
            var dat = new List<Tuple<Player, int>>();
            foreach (var i in hitters)
            {
                if (i.Key.Owner == null) continue;
                dat.Add(new Tuple<Player, int>(i.Key, i.Value));
            }
            return dat.ToArray();
        }

        public int SoleShare(Player p)
        {
            var d = enemy.ObjectDesc;
            float exp = d.Exp != null ? d.Exp.Value : (p.Level < 21 ? d.MaxHP / 10f : 40) * (d.ExpMultiplier ?? 1);
            float cap = p.ExperienceGoal * (p.Quest == enemy ? 0.2f : 0.1f);
            return (int)Math.Min(exp, cap);
        }

        public void Death(RealmTime time)
        {
            if (Corpse != null)
            {
                Corpse.Parent = this;
                return;
            }

            var eligiblePlayers = new List<Tuple<Player, int>>();
            int totalDamage = 0;
            int totalPlayer = 0;
            Enemy enemy = (Parent ?? this).enemy;
            foreach (var i in (Parent ?? this).hitters)
            {
                if (i.Key.Owner == null) continue;
                totalDamage += i.Value;
                totalPlayer++;
                eligiblePlayers.Add(new Tuple<Player, int>(i.Key, i.Value));
            }
            if (totalPlayer != 0)
            {
                int lvUps = 0;
                foreach (var i in eligiblePlayers)
                {
                    float totalExp;
                    if (enemy.ObjectDesc.Exp != null)
                        totalExp = totalPlayer * enemy.ObjectDesc.Exp.Value;
                    else if (i.Item1.Level < 21)
                        totalExp = totalPlayer * (enemy.ObjectDesc.MaxHP / 10f) * (enemy.ObjectDesc.ExpMultiplier ?? 1);
                    else
                        totalExp = totalPlayer * (40) * (enemy.ObjectDesc.ExpMultiplier ?? 1);

                    float playerXp = totalExp*i.Item2/totalDamage;
                    float lowerLimit = totalExp/totalPlayer*0.1f;

                    float upperLimit = i.Item1.ExperienceGoal*0.1f;
                    if (i.Item1.Quest == enemy)
                        upperLimit = i.Item1.ExperienceGoal*0.2f;

                    if (playerXp < lowerLimit) playerXp = lowerLimit;
                    if (playerXp > upperLimit) playerXp = upperLimit;

                    bool killer = (Parent ?? this).LastHitter == i.Item1;
                    if (i.Item1.EnemyKilled(enemy, (int)playerXp, killer, LastProjectile != null ? LastProjectile.SlotId : -1) && !killer)
                        lvUps++;
                }
                (Parent ?? this).LastHitter?.FameCounter?.LevelUpAssist(lvUps);
            }

            int dungeon = FameCounter.DungeonStat(enemy);
            if (dungeon >= 0)
                foreach (var p in enemy.Owner.Players.Values)
                {
                    p.FameCounter.DungeonCompleted(dungeon);
                    p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Victory, Text = enemy.ObjectDesc.DisplayId ?? enemy.ObjectDesc.ObjectId });
                }

            foreach (var i in eligiblePlayers)
                i.Item1.ExaltationKill(enemy);

            foreach (var i in eligiblePlayers)
                i.Item1.BossDust(enemy, i.Item2);

            if (enemy.Owner is GameWorld)
                (enemy.Owner as GameWorld).EnemyKilled(enemy, (Parent ?? this).LastHitter);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
