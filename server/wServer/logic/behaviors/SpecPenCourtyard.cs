using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class CourtyardRun
    {
        public Entity Host;
        public RealmTime Time;
        public int Tick;
        public bool Started, Done;
        public double Aim, Angle;
        public int Kind = -1;
        public int Sign = 1;

        public Random Dice => Behavior.Random;

        public void Fire(int id, double off = 0, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(Host, id, Host.X, Host.Y, Aim + off, Time, count, gap);
        }

        public void FireAt(int id, double angle, int count = 1, double gap = 0)
        {
            LibraryShots.Fire(Host, id, Host.X, Host.Y, angle, Time, count, gap);
        }

        public void FireFrom(int id, double along, double across)
        {
            double a = Aim * Math.PI / 180;
            double x = Host.X + Math.Cos(a) * along - Math.Sin(a) * across, y = Host.Y + Math.Sin(a) * along + Math.Cos(a) * across;
            LibraryShots.Fire(Host, id, x, y, Aim, Time);
        }

        public void Flash(float period, float cycles, uint colour)
        {
            LibraryShots.Flash(Host, period, cycles, colour);
        }

        public void Condition(ConditionEffectIndex effect, int ms)
        {
            Host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = ms });
        }

        public void Throw(int objectType, double fromX, double fromY, float seconds)
        {
            Host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = Host.Id, PosA = new Position { X = Host.X, Y = Host.Y },
                PosB = new Position { X = (float) fromX, Y = (float) fromY }, Color = new ARGB((uint) objectType), Duration = seconds
            }, null);
        }
    }

    internal sealed class CourtyardStep
    {
        public readonly int Ms;
        public readonly Action<CourtyardRun> Act;

        public CourtyardStep(int ms, Action<CourtyardRun> act)
        {
            Ms = ms;
            Act = act;
        }
    }

    internal class CourtyardCycle : Behavior
    {
        private readonly double range, below;
        private readonly int loopMs;
        private readonly CourtyardStep[] steps;

        public CourtyardCycle(double range, int loopMs, double below, params CourtyardStep[] steps)
        {
            this.range = range;
            this.loopMs = loopMs;
            this.below = below;
            this.steps = steps;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = state as CourtyardRun ?? new CourtyardRun { Host = host };
            var r = (CourtyardRun) state;
            r.Tick = 0;
            r.Started = false;
            r.Done = false;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as CourtyardRun;
            if (r == null || r.Done) return;
            Entity player = host.GetNearestEntity(range, null);
            if (!r.Started)
            {
                if (player == null) return;
                var enemy = host as Enemy;
                if (below > 0 && (enemy == null || enemy.MaxHP <= 0 || (double) enemy.HP / enemy.MaxHP >= below)) return;
                r.Started = true;
                r.Tick = 0;
            }
            else if (loopMs > 0 && player == null) return;
            else r.Tick++;

            LogicTicker logic = host.Manager.Logic;
            if (loopMs > 0 && r.Tick >= logic.TicksFor(loopMs)) r.Tick = 0;
            if (player != null) r.Aim = Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI;
            r.Time = time;
            int last = 0;
            foreach (CourtyardStep s in steps)
            {
                int at = s.Ms <= 0 ? 0 : logic.TicksFor(s.Ms);
                if (at > last) last = at;
                if (at == r.Tick) s.Act(r);
            }
            if (loopMs <= 0 && r.Tick >= last) r.Done = true;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
