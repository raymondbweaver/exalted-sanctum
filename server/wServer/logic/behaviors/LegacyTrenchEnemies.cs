using System;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal abstract class LegacyTrenchEnemy : Behavior
    {
        internal sealed class Mind
        {
            public int Ms, Step, Wait, WalkWait;
            public bool Awake, Flag;
            public double Tx, Ty, Tps, Hx, Hy;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Mind { Tx = host.X, Ty = host.Y, Tps = 1.5, Wait = Random.Next(400) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var m = state as Mind;
            if (m == null || host.Owner == null) return;
            m.Ms += time.thisTickTimes;
            Think(host, m, time, time.thisTickTimes);
        }

        protected abstract void Think(Entity host, Mind m, RealmTime time, int dt);

        protected static void Roam(Entity host, Mind m, int dt, double x, double y, double min, double max, double lo, double hi)
        {
            if ((m.WalkWait -= dt) <= 0)
            {
                m.WalkWait = 1000 + Random.Next(1000);
                double a = Random.NextDouble() * 2 * Math.PI, d = min + Random.NextDouble() * (max - min);
                m.Tx = x + d * Math.Cos(a);
                m.Ty = y + d * Math.Sin(a);
                m.Tps = lo + Random.NextDouble() * (hi - lo);
            }
            Trench.Step(host, m.Tx, m.Ty, m.Tps, dt);
        }

        protected static bool Stunned(Entity host) { return host.HasConditionEffect(ConditionEffects.Stunned); }
    }

    internal class LegacySeaHorse : LegacyTrenchEnemy
    {
        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            if ((m.Step -= dt) <= 0)
            {
                m.Step = 1000;
                var mare = Trench.NearestOf(host, "Sea Mare", 12);
                m.Flag = mare != null;
                if (mare != null) { m.Hx = mare.X; m.Hy = mare.Y; }
            }
            var p = host.GetNearestEntity(10, null);
            if (m.Flag)
            {
                double dx = m.Hx - host.X, dy = m.Hy - host.Y;
                if (dx * dx + dy * dy > 25) Trench.Step(host, m.Hx, m.Hy, 4, dt);
                else Roam(host, m, dt, m.Hx, m.Hy, 1, 4, 1.2, 1.8);
            }
            else if (p != null)
            {
                double d = p.Dist(host);
                if (d > 8) Trench.Step(host, p.X, p.Y, 2.5, dt);
                else if (d < 7) Trench.Step(host, 2 * host.X - p.X, 2 * host.Y - p.Y, 2.5, dt);
            }
            else Roam(host, m, dt, host.X, host.Y, 0.5, 1.5, 1.2, 1.8);
            if (p == null) return;
            if ((m.Wait -= dt) > 0) return;
            m.Wait = Math.Max(m.Wait + 600, 0);
            if (Stunned(host)) return;
            int k = Random.Next(4);
            Trench.Aimed(host, time, 0, k == 0 ? 1 : k == 3 ? 3 : 2, k == 1 ? 5 : 10, 10);
        }
    }

    internal class LegacySeaMare : LegacyTrenchEnemy
    {
        private const double Wake = 10;
        private const int DartMs = 600, Round = 2150;

        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            if (host.HasConditionEffect(ConditionEffects.Paralyzed))
            {
                if (!m.Flag) { m.Flag = true; m.WalkWait = 400; }
                else if (m.WalkWait > 0 && (m.WalkWait -= dt) <= 0 && !Stunned(host)) Trench.Aimed(host, time, 1, 1, 0, Wake);
                return;
            }
            m.Flag = false;
            var p = host.GetNearestEntity(Wake, null);
            if (m.Awake != (p != null))
            {
                m.Awake = p != null;
                m.Wait = m.Awake ? 0 : 2030;
                m.Step = 0;
            }
            if (p == null)
            {
                Roam(host, m, dt, host.X, host.Y, 0.5, 2, 1.2, 1.8);
                if ((m.Wait -= dt) > 0) return;
                m.Wait += 2030;
                if (!Stunned(host)) Trench.Fan(host, time, 1, -120, 3, 120);
                return;
            }
            m.Wait += dt;
            if (m.Wait <= DartMs) Trench.Step(host, p.X, p.Y, 7, dt, 1);
            else Roam(host, m, dt, host.X, host.Y, 0.5, 2, 1.2, 1.8);
            while (m.Step < 3 && m.Wait >= DartMs + 400 * m.Step)
            {
                if (!Stunned(host)) Trench.Fan(host, time, 1, -120 + 60 * m.Step, 3, 120);
                m.Step++;
            }
            if (m.Wait >= Round) { m.Wait -= Round; m.Step = 0; }
        }
    }

    internal class LegacyGiantSquid : LegacyTrenchEnemy
    {
        private const int TrailMs = 4000, Fans = 5, FanRound = 1600;
        private const int Rounds = 2;

        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            var p = host.GetNearestEntity(10, null);
            if (p == null)
            {
                m.Awake = false;
                Roam(host, m, dt, host.X, host.Y, 0.5, 2, 1.2, 1.8);
                return;
            }
            if (!m.Awake) { m.Awake = true; m.Wait = 0; m.Step = 0; }
            m.Wait += dt;
            if (m.Wait < TrailMs)
            {
                Trench.Step(host, p.X, p.Y, 6.2, dt, 1);
                if (m.Wait < (m.Step + 1) * LogicTicker.ExaltTickMs) return;
                m.Step = m.Wait / LogicTicker.ExaltTickMs;
                if (!Stunned(host)) LibraryShots.Fire(host, 0, host.X, host.Y, 0, time);
                return;
            }
            Trench.Step(host, p.X, p.Y, 5, dt, 2);
            int spread = m.Wait - TrailMs;
            if (!m.Flag) { m.Flag = true; m.Step = 0; }
            while (m.Step < Fans * Rounds && spread >= m.Step / Fans * FanRound + m.Step % Fans * LogicTicker.ExaltTickMs)
            {
                if (!Stunned(host)) Trench.Aimed(host, time, 1, 4, 9, 10);
                m.Step++;
            }
            if (spread >= Rounds * FanRound) { m.Wait = 0; m.Step = 0; m.Flag = false; }
        }
    }

    internal class LegacySlurp : LegacyTrenchEnemy
    {
        private static readonly int[] Gaps = { 400, 600, 600, 600, 800, 1200 };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            base.OnStateEntry(host, time, ref state);
            var m = (Mind) state;
            m.Hx = host.X;
            m.Hy = host.Y;
        }

        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            Roam(host, m, dt, m.Hx, m.Hy, 1, 4, 1.4, 2.5);
            if ((m.Wait -= dt) > 0) return;
            if (host.GetNearestEntity(8, null) == null) { m.Wait = 0; return; }
            m.Wait = Gaps[Random.Next(Gaps.Length)];
            if (!Stunned(host)) Trench.Aimed(host, time, 0, 1, 0, 8);
        }
    }

    internal class LegacySlurpHome : LegacyTrenchEnemy
    {
        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            if (m.Step == 0 && host.GetNearestEntity(8, null) == null) { m.Wait = 1600; return; }
            m.Wait -= dt;
            if (m.Wait > 0) return;
            m.Wait = m.Step == 0 ? 400 : 7600;
            foreach (var e in host.Owner.EnemiesCollision.HitTest(host.X, host.Y, 6))
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Grey Sea Slurp" && !Stunned(e))
                    Trench.Fan(e, time, 1, m.Step == 0 ? -180 : -150, 6, 60);
            m.Step = 1 - m.Step;
        }
    }

    internal class LegacyFishman : LegacyTrenchEnemy
    {
        private readonly bool warrior;

        public LegacyFishman(bool warrior) { this.warrior = warrior; }

        protected override void Think(Entity host, Mind m, RealmTime time, int dt)
        {
            var p = host.GetNearestEntity(12, null);
            if (p == null) { Roam(host, m, dt, host.X, host.Y, 0.5, 2, 1, 2); return; }
            if ((m.WalkWait -= dt) <= 0) { m.WalkWait = 1500 + Random.Next(1500); m.Tps = 5 + 3 * Random.NextDouble(); }
            Trench.Step(host, p.X, p.Y, m.WalkWait < 300 ? m.Tps : 3, dt, 1.5);
            if ((m.Wait -= dt) > 0) return;
            if (m.Step == 0) m.Flag = p.Dist(host) <= 4;
            m.Wait = Math.Max(m.Wait, -dt) + (warrior ? Warrior(host, m, time) : Fishman(host, m, time));
        }

        private static int Warrior(Entity host, Mind m, RealmTime time)
        {
            bool mute = Stunned(host);
            int step = m.Step;
            m.Step = step == 2 || !m.Flag && step == 1 ? 0 : step + 1;
            if (m.Flag)
            {
                if (!mute)
                {
                    if (step == 0) LibraryShots.Fire(host, 2, host.X, host.Y, 0, time, 6, 60);
                    else Trench.Aimed(host, time, 0, 3, 8, 12);
                }
                return step == 2 ? 1000 : 400;
            }
            if (mute) return step == 0 ? 1000 : 800;
            if (step == 0) { Trench.Aimed(host, time, 1, 1, 0, 12); return 1000; }
            var p = host.GetNearestEntity(12, null);
            if (p != null)
            {
                double a = Trench.AimAt(host, p, 0);
                LibraryShots.Fire(host, 0, host.X, host.Y, a - 4, time, 3, 8);
                LibraryShots.Fire(host, 0, host.X, host.Y, a + 4, time, 3, 8);
            }
            return 800;
        }

        private static int Fishman(Entity host, Mind m, RealmTime time)
        {
            bool mute = Stunned(host);
            if (!m.Flag)
            {
                if (!mute) Trench.Aimed(host, time, 1, 1, 0, 12);
                return 1200;
            }
            int step = m.Step;
            m.Step = (step + 1) % 3;
            if (!mute) Trench.Aimed(host, time, 0, step == 1 ? 3 : 1, 12, 12);
            return 400;
        }
    }
}
// Last modified by raymond at 8:18 PM EST December 23rd, 2026
