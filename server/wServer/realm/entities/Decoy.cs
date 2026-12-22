using System;
using System.Collections.Generic;
using db;
using Mono.Game;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    internal class Decoy : StaticObject, IPlayer
    {
        private static Random rand => wServer.logic.Behavior.Random;

        private readonly int duration;
        private readonly Player player;
        private readonly float speed;
        private readonly Item nova;
        private readonly int shots;
        private Vector2 direction;

        private bool exploded;

        public Decoy(Player player, ushort objType, int duration, float tps, Item nova, int shots)
            : base(player.Manager, objType, duration, true, true, true)
        {
            this.player = player;
            this.duration = duration;
            speed = tps;
            this.nova = nova;
            this.shots = shots;

            Position? history = player.TryGetHistory(100);
            if (history == null)
                direction = GetRandDirection();
            else
            {
                direction = new Vector2(player.X - history.Value.X, player.Y - history.Value.Y);
                if (direction.LengthSquared() == 0)
                    direction = GetRandDirection();
                else
                    direction.Normalize();
            }
        }

        private bool IsDouble { get { return ObjectType == 0x0715; } }

        internal Player Summoner { get { return player; } }

        public void Damage(int dmg, Entity chr, bool noDef, bool toSelf = false, float pvpReduction = 0.20f)
        {
        }

        public bool IsVisibleToEnemy()
        {
            return true;
        }

        private Vector2 GetRandDirection()
        {
            double angle = rand.NextDouble()*2*Math.PI;
            return new Vector2(
                (float) Math.Cos(angle),
                (float) Math.Sin(angle)
                );
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            if (IsDouble)
            {
                stats[StatsType.Texture1] = StatBox.Int(player.Texture1);
                stats[StatsType.Texture2] = StatBox.Int(player.Texture2);
            }
            base.ExportStats(stats);
        }

        public override void Tick(RealmTime time)
        {
            if (speed > 0 && HP > duration/2)
            {
                this.ValidateAndMove(
                    X + direction.X*speed*time.thisTickTimes/1000,
                    Y + direction.Y*speed*time.thisTickTimes/1000
                    );
            }
            if (IsDouble && HP < 250 && !exploded && shots == 0)
            {
                exploded = true;
                Owner.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.AreaBlast,
                    Color = new ARGB(0xffff0000),
                    TargetId = Id,
                    PosA = new Position {X = 1}
                }, null);
            }
            if (shots > 0 && !exploded && HP - time.thisTickTimes <= 0)
            {
                exploded = true;
                if (player.Owner == Owner)
                    player.DecoyNova(time, nova, new Position { X = X, Y = Y }, shots);
            }
            base.Tick(time);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
