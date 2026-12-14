using System;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class TrenchDart : CycleBehavior
    {
        private readonly double[] speeds;
        private readonly int[] speedCounts, starts, ticks, lengths, offs;
        private readonly double leash;

        private sealed class Dart
        {
            public int Ms, Left;
            public double Heading, Speed;
        }

        public TrenchDart(double[] speeds, int[] speedCounts, int[] starts, int[] ticks, int[] lengths, int[] offs, double leash)
        {
            this.speeds = speeds;
            this.speedCounts = speedCounts;
            this.starts = starts;
            this.ticks = ticks;
            this.lengths = lengths;
            this.offs = offs;
            this.leash = leash;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Dart(); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var d = state as Dart ?? (Dart) (state = new Dart());
            Status = CycleStatus.NotStarted;
            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) { d.Left = 0; return; }
            var rand = Behavior.Random;
            d.Ms += time.thisTickTimes;
            if (d.Ms >= LogicTicker.ExaltTickMs)
            {
                d.Ms -= LogicTicker.ExaltTickMs;
                var p = host.GetNearestEntity(starts.Length * 2, null);
                if (p == null) d.Left = 0;
                else
                {
                    if (d.Left == 0)
                    {
                        int band = Math.Min((int) (p.Dist(host) / 2), starts.Length - 1);
                        if (ticks[band] > 0 && rand.Next(ticks[band]) < starts[band]) d.Left = Draw(lengths, rand) + 1;
                    }
                    if (d.Left > 0)
                    {
                        double off = (Draw(offs, rand) + rand.NextDouble()) * 15 * (rand.Next(2) == 0 ? -1 : 1);
                        d.Heading = Math.Atan2(p.Y - host.Y, p.X - host.X) + off * Math.PI / 180;
                        d.Speed = speeds[Draw(speedCounts, rand)];
                        d.Left--;
                    }
                    else d.Speed = 0;
                }
            }
            if (d.Speed <= 0) return;
            double step = d.Speed * time.thisTickTimes / 1000.0;
            float nx = host.X + (float) (Math.Cos(d.Heading) * step), ny = host.Y + (float) (Math.Sin(d.Heading) * step);
            var e = host as Enemy;
            if (e != null && Math.Sqrt(Sq(nx - e.SpawnPoint.X) + Sq(ny - e.SpawnPoint.Y)) > leash) { d.Speed = 0; d.Left = 0; return; }
            host.ValidateAndMove(nx, ny);
            host.UpdateCount++;
            Status = CycleStatus.InProgress;
        }

        private static double Sq(double v) { return v * v; }

        private static int Draw(int[] weights, Random rand)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            int r = rand.Next(total);
            for (int i = 0; i < weights.Length; i++)
            {
                if (r < weights[i]) return i;
                r -= weights[i];
            }
            return weights.Length - 1;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
