using System;
using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class HorsemanRide : Behavior
    {
        private readonly float centerDistance, turn, minRadius, maxRadius, minSpeed, maxSpeed, trotFactor;
        private readonly int stillMs;
        private readonly string gallop, trot;

        public HorsemanRide(string gallop, string trot, double centerDistance = 13.4, double turn = 36, double minRadius = 5.4,
            double maxRadius = 6.4, double minSpeed = 6.7, double maxSpeed = 10.6, double trotFactor = 0.56, int stillMs = 1000)
        {
            this.gallop = gallop;
            this.trot = trot;
            this.centerDistance = (float) centerDistance;
            this.turn = (float) (turn*Math.PI/180);
            this.minRadius = (float) minRadius;
            this.maxRadius = (float) maxRadius;
            this.minSpeed = (float) minSpeed;
            this.maxSpeed = (float) maxSpeed;
            this.trotFactor = (float) trotFactor;
            this.stillMs = stillMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new RideState
            {
                Still = stillMs + time.thisTickTimes,
                Radius = minRadius + (float) Random.NextDouble()*(maxRadius - minRadius),
                Speed = minSpeed + (float) Random.NextDouble()*(maxSpeed - minSpeed)
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = (RideState) state;
            if (!s.HasCenter)
            {
                Entity player = host.GetNearestEntity(30, null);
                double away = player != null && (player.X.CompareTo(host.X) != 0 || player.Y.CompareTo(host.Y) != 0)
                    ? Math.Atan2(host.Y - player.Y, host.X - player.X) : Random.NextDouble()*2*Math.PI;
                away += turn;
                s.CenterX = host.X + (float) (Math.Cos(away)*centerDistance);
                s.CenterY = host.Y + (float) (Math.Sin(away)*centerDistance);
                s.HasCenter = true;
            }
            if (s.Still > 0) { s.Still -= time.thisTickTimes; return; }
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            string leaf = host.CurrentState?.Name ?? "";
            float speed = leaf.StartsWith(gallop) ? s.Speed : leaf.StartsWith(trot) ? s.Speed*trotFactor : 0;
            if (speed <= 0) return;

            double dt = time.thisTickTimes/1000.0;
            double angle = Math.Atan2(host.Y - s.CenterY, host.X - s.CenterX) - speed/s.Radius*dt;
            double tx = s.CenterX + Math.Cos(angle)*s.Radius - host.X;
            double ty = s.CenterY + Math.Sin(angle)*s.Radius - host.Y;
            double len = Math.Sqrt(tx*tx + ty*ty);
            if (len < 1e-4) return;
            double step = Math.Min(len, speed*dt);
            host.ValidateAndMove(host.X + (float) (tx/len*step), host.Y + (float) (ty/len*step));
            host.UpdateCount++;
        }

        private sealed class RideState
        {
            public bool HasCenter;
            public float CenterX, CenterY, Radius, Speed;
            public int Still;
        }
    }

    internal class SpawnUpTo : Behavior
    {
        private readonly ushort children;
        private readonly int maxAlive, total;
        private readonly double adoptRange;
        private Cooldown coolDown;

        public SpawnUpTo(string children, int maxAlive, int total, Cooldown coolDown = new Cooldown(), double adoptRange = 0)
        {
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            this.maxAlive = maxAlive;
            this.total = total;
            this.adoptRange = adoptRange;
            this.coolDown = coolDown.Normalize(0);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as KeptState;
            if (s == null)
            {
                s = new KeptState { Cool = Cooldown.OnEntry(0, time) };
                if (adoptRange > 0)
                    foreach (Entity e in host.GetNearestEntities(adoptRange, children))
                        s.Children.Add(e);
                state = s;
            }
            if (!Cooldown.Elapse(ref s.Cool, time)) return;
            s.Children.RemoveAll(e => !e.IsValid() || e is Enemy en && en.HP <= 0);
            if (s.Children.Count < maxAlive && s.Made < total)
            {
                Entity entity = Entity.Resolve(host.Manager, children);
                entity.Move(host.X, host.Y);
                host.Owner.EnterWorld(entity);
                s.Children.Add(entity);
                s.Made++;
            }
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
        }

        private sealed class KeptState
        {
            public readonly List<Entity> Children = new List<Entity>();
            public int Made;
            public int Cool;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
