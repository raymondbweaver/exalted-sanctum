using System;
using System.Collections.Generic;
using db;
using Mono.Game;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    internal class Decoy : StaticObject, IPlayer
    {
        private readonly Player player;
        private readonly float speed;
        private readonly Item nova;
        private readonly int shots;
        private Vector2 direction;
        private float left;

        private bool exploded;

        public Decoy(Player player, ushort objType, int duration, float tps, float distance, float angleOffset, Item nova, int shots)
            : base(player.Manager, objType, duration, true, true, true)
        {
            this.player = player;
            speed = tps;
            left = distance;
            this.nova = nova;
            this.shots = shots;

            direction = player.DecoyWay();
            double turn = angleOffset * Math.PI / 180, c = Math.Cos(turn), s = Math.Sin(turn);
            direction = new Vector2((float)(direction.X * c - direction.Y * s), (float)(direction.X * s + direction.Y * c));
        }

        private bool IsDouble { get { return ObjectType == 0x0715; } }

        internal Player Summoner { get { return player; } }

        public void Damage(int dmg, Entity chr, bool noDef)
        {
        }

        public bool IsVisibleToEnemy()
        {
            return true;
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
            if (speed > 0 && left > 0)
            {
                float step = Math.Min(left, speed*time.thisTickTimes/1000);
                left -= step;
                this.ValidateAndMove(X + direction.X*step, Y + direction.Y*step);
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
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
