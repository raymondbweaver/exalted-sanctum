using System;
using Mono.Game;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class Follow : CycleBehavior
    {
        private readonly float acquireRange;
        private readonly int duration;
        private readonly float range;
        private readonly float speed;
        private readonly double skipStart;
        private readonly double skipEach;
        private readonly bool land;
        private Cooldown coolDown;

        private const double SkipGoesOn = 0.25;
        private const double RunModelMax = 0.5;

        public Follow(double speed, double acquireRange = 10, double range = 6,
            int duration = 0, Cooldown coolDown = new Cooldown(), double skip = 0, bool land = false)
        {
            this.speed = (float) speed;
            this.land = land;
            this.acquireRange = (float) acquireRange;
            this.range = (float) range;
            this.duration = duration;
            this.coolDown = coolDown.Normalize(duration == 0 ? 0 : 1000);
            skipStart = skip > 0 && skip <= RunModelMax ? (1 - SkipGoesOn) * skip / (1 - skip) : 0;
            skipEach = skip > RunModelMax ? skip : 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            FollowState s;
            if (state == null) s = new FollowState();
            else s = (FollowState) state;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            if (s.Stepping && !BehaviorMath.Repick(time.tickTimes, s.StepAt, LogicTicker.ExaltTickMs))
            {
                Status = CycleStatus.InProgress;
                if (s.RemainingTime > 0) s.RemainingTime -= time.thisTickTimes;
                float half = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                host.ValidateAndMove(host.X + s.Dx*half, host.Y + s.Dy*half);
                host.UpdateCount++;
                state = s;
                return;
            }
            s.Stepping = false;
            if (s.Handed && !BehaviorMath.Repick(time.tickTimes, s.StepAt, LogicTicker.ExaltTickMs))
            {
                Status = CycleStatus.Completed;
                state = s;
                return;
            }
            s.Handed = false;

            var player = host.GetNearestEntity(acquireRange, null);
            float dx, dy;
            switch (s.State)
            {
                case F.DontKnowWhere:
                    if (s.RemainingTime > 0)
                        s.RemainingTime -= time.thisTickTimes;
                    if (player != null && s.RemainingTime <= 0)
                    {
                        s.State = F.Acquired;
                        if (duration > 0)
                            s.RemainingTime = duration;
                        goto case F.Acquired;
                    }
                    break;
                case F.Acquired:
                    if (player == null)
                    {
                        s.State = F.DontKnowWhere;
                        s.RemainingTime = 0;
                        break;
                    }
                    if (s.RemainingTime <= 0 && duration > 0)
                    {
                        s.State = F.DontKnowWhere;
                        s.RemainingTime = coolDown.Next(Random);
                        Status = CycleStatus.Completed;
                        break;
                    }
                    if (s.RemainingTime > 0)
                        s.RemainingTime -= time.thisTickTimes;

                    if (BehaviorMath.ChaseStep(host.X, host.Y, player.X, player.Y, range, out dx, out dy))
                    {
                        if ((skipStart > 0 && Random.NextDouble() < (s.Skipping ? SkipGoesOn : skipStart)) || (skipEach > 0 && Random.NextDouble() < skipEach))
                        {
                            s.Skipping = true;
                            if (Random.NextDouble() < 0.5)
                            {
                                Status = CycleStatus.InProgress;
                                s.Stepping = true; s.StepAt = time.tickTimes; s.Dx = s.Dy = 0;
                            }
                            else
                            {
                                Status = CycleStatus.Completed;
                                s.Handed = true; s.StepAt = time.tickTimes;
                            }
                            break;
                        }
                        s.Skipping = false;
                        Status = CycleStatus.InProgress;
                        float full = host.GetSpeed(speed)*(LogicTicker.ExaltTickMs/1000f), reach = full;
                        if (land) reach = Math.Min(full, (float) Math.Sqrt((player.X - host.X)*(player.X - host.X) + (player.Y - host.Y)*(player.Y - host.Y)));
                        if (!ChaseCrowd.Clear(host, reach, time.tickTimes, ref dx, ref dy)) dx = dy = 0;
                        else if (reach < full) { dx *= reach/full; dy *= reach/full; }
                        float dist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                        host.ValidateAndMove(host.X + dx*dist, host.Y + dy*dist);
                        host.UpdateCount++;
                        s.Stepping = true; s.StepAt = time.tickTimes; s.Dx = dx; s.Dy = dy;
                    }
                    else
                    {
                        Status = CycleStatus.Completed;
                        s.State = F.Resting;
                        s.RemainingTime = 0;
                    }
                    break;
                case F.Resting:
                    if (player == null)
                    {
                        s.State = F.DontKnowWhere;
                        if (duration > 0)
                            s.RemainingTime = duration;
                        break;
                    }
                    Status = CycleStatus.Completed;
                    if (BehaviorMath.ChaseStep(host.X, host.Y, player.X, player.Y, range, out dx, out dy))
                    {
                        s.State = F.Acquired;
                        s.RemainingTime = duration;
                        goto case F.Acquired;
                    }
                    break;
            }

            state = s;
        }

        private enum F
        {
            DontKnowWhere,
            Acquired,
            Resting
        }

        private sealed class FollowState
        {
            public int RemainingTime;
            public F State;
            public long StepAt = -1000000;
            public float Dx, Dy;
            public bool Stepping;
            public bool Skipping;
            public bool Handed;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
