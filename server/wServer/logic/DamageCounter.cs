using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using wServer.networking.svrPackets;
using wServer.realm.worlds;
using db;

namespace wServer.logic
{
    public partial class DamageCounter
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
            TakeLinked(from);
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
            to.TakeLinked(from);
            if (from.LastHitter != null)
            {
                to.LastHitter = from.LastHitter;
                to.LastProjectile = from.LastProjectile;
            }
            from.hitters.Clear();
            from.linked = null;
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
            if (dmg > 0) Enter(player.AccountId, enemy.HP + (long)dmg);

            player.FameCounter.Hit(projectile, enemy);
        }

        public void BledBy(Player player, int dmg)
        {
            int total;
            hitters.TryGetValue(player, out total);
            hitters[player] = total + dmg;
            LastHitter = player;
            if (dmg > 0) Enter(player.AccountId, enemy.HP);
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
            AddLinked(dat);
            return dat.ToArray();
        }

        public int SoleShare(Player p) { return ShareOf(enemy, p); }

        public const float XpRadius = 15;

        public static HashSet<Player> NearEnemy(Enemy enemy)
        {
            var near = new HashSet<Player>();
            if (enemy.Owner == null) return near;
            foreach (Entity e in enemy.Owner.PlayersCollision.HitTest(enemy.X, enemy.Y, XpRadius))
            {
                var p = e as Player;
                if (p != null && p.Owner == enemy.Owner && enemy.Dist(p) <= XpRadius) near.Add(p);
            }
            return near;
        }

        static int ShareOf(Enemy enemy, Player p)
        {
            var d = enemy.ObjectDesc;
            float exp = d.Exp != null ? d.Exp.Value : (p.Level < 21 ? d.MaxHP / 10f : 40) * (d.ExpMultiplier ?? 1);
            if (p.Level >= 20 && d.Exp != null) return (int)exp;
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
            Enemy enemy = (Parent ?? this).enemy;
            foreach (var i in (Parent ?? this).hitters)
                if (i.Key.Owner != null) eligiblePlayers.Add(new Tuple<Player, int>(i.Key, i.Value));
            (Parent ?? this).AddLinked(eligiblePlayers);
            if (eligiblePlayers.Count != 0)
            {
                var near = NearEnemy(enemy);
                foreach (var p in near) p.EarnKillAccountXp(enemy);
                int lvUps = 0;
                foreach (var p in eligiblePlayers.Select(i => i.Item1))
                {
                    bool killer = (Parent ?? this).LastHitter == p;
                    int exp = near.Remove(p) ? ShareOf(enemy, p) : 0;
                    if (p.EnemyKilled(enemy, exp, killer, LastProjectile != null ? LastProjectile.SlotId : -1) && !killer)
                        lvUps++;
                }
                foreach (var p in near)
                    p.KillXpNearby(ShareOf(enemy, p));
                (Parent ?? this).LastHitter?.FameCounter?.LevelUpAssist(lvUps);
            }

            int dungeon = FameCounter.DungeonStat(enemy);
            if (dungeon >= 0)
                foreach (var p in enemy.Owner.Players.Values)
                {
                    p.FameCounter.DungeonCompleted(dungeon);
                    p.MissionDungeonCompleted(enemy.Owner.Name);
                    p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Victory, Text = enemy.ObjectDesc.DisplayId ?? enemy.ObjectDesc.ObjectId });
                }

            foreach (var i in eligiblePlayers)
                i.Item1.ExaltationKill(enemy);

            foreach (var i in eligiblePlayers)
                i.Item1.BossDust(enemy, i.Item2);

            ModSpawnOnDeath.Death(enemy, eligiblePlayers);

            if (enemy.Owner is GameWorld)
                (enemy.Owner as GameWorld).EnemyKilled(enemy, (Parent ?? this).LastHitter);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
