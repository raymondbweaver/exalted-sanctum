using Mono.Game;
using wServer.realm;
using db;

namespace wServer.logic.behaviors
{
    internal class Protect : CycleBehavior
    {
        private readonly float acquireRange;
        private readonly ushort protectee;
        private readonly float protectionRange;
        private readonly float reprotectRange;
        private readonly float speed;

        public Protect(double speed, string protectee, double acquireRange = 10, double protectionRange = 2,
            double reprotectRange = 1)
        {
            this.speed = (float) speed;
            this.protectee = BehaviorDb.InitGameData.IdToObjectType[protectee];
            this.acquireRange = (float) acquireRange;
            this.protectionRange = (float) protectionRange;
            this.reprotectRange = (float) reprotectRange;
        }

        private sealed class Held { public ProtectState S; public long StepAt = -1000000; public float Dx, Dy; public bool Stepping; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var held = state as Held ?? new Held();
            state = held;
            ProtectState s = held.S;

            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            if (held.Stepping && !BehaviorMath.Repick(time.tickTimes, held.StepAt, LogicTicker.ExaltTickMs))
            {
                Status = CycleStatus.InProgress;
                float half = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                host.ValidateAndMove(host.X + held.Dx*half, host.Y + held.Dy*half);
                host.UpdateCount++;
                return;
            }
            held.Stepping = false;

            Entity entity = host.GetNearestEntity(acquireRange, protectee);
            Vector2 vect;
            switch (s)
            {
                case ProtectState.DontKnowWhere:
                    if (entity != null)
                    {
                        s = ProtectState.Protecting;
                        goto case ProtectState.Protecting;
                    }
                    break;
                case ProtectState.Protecting:
                    if (entity == null)
                    {
                        s = ProtectState.DontKnowWhere;
                        break;
                    }
                    vect = new Vector2(entity.X - host.X, entity.Y - host.Y);
                    if (vect.Length() > reprotectRange)
                    {
                        Status = CycleStatus.InProgress;
                        vect.Normalize();
                        float dx = vect.X, dy = vect.Y;
                        if (!ChaseCrowd.Clear(host, host.GetSpeed(speed)*(LogicTicker.ExaltTickMs/1000f), time.tickTimes, ref dx, ref dy)) dx = dy = 0;
                        float dist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
                        host.ValidateAndMove(host.X + dx*dist, host.Y + dy*dist);
                        host.UpdateCount++;
                        held.Stepping = true; held.StepAt = time.tickTimes; held.Dx = dx; held.Dy = dy;
                    }
                    else
                    {
                        Status = CycleStatus.Completed;
                        s = ProtectState.Protected;
                    }
                    break;
                case ProtectState.Protected:
                    if (entity == null)
                    {
                        s = ProtectState.DontKnowWhere;
                        break;
                    }
                    Status = CycleStatus.Completed;
                    vect = new Vector2(entity.X - host.X, entity.Y - host.Y);
                    if (vect.Length() > protectionRange)
                    {
                        s = ProtectState.Protecting;
                        goto case ProtectState.Protecting;
                    }
                    break;
            }

            held.S = s;
        }

        private enum ProtectState
        {
            DontKnowWhere,
            Protecting,
            Protected,
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
