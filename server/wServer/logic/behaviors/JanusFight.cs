using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class JanusFight : Behavior
    {
        internal const string Key = "JanusFight";
        private const int Asleep = 0, Star = 1, Pull = 2, Hourglass = 3, Last = 4;
        private const double LastAt = 0.25, HalfAngle = 35, EdgeOut = 7.5, PullOut = 2, OrbitOut = 5;
        private const int WakeMs = 3000, StarMs = 8000, PullMs = 5000, WarnMs = 2000, BeatMs = 3200, Beats = 4, GuardMs = 3000;
        private const int HealAKey = 2000;
        private static readonly string[] Hour =
        {
            "Laughable attempt. I will erase you from this world.", "You think that disabling the keys will stop me?",
            "I shall never open to the likes of you!", "I will protect the Court of Oryx with my life!"
        };
        private static readonly string[] End =
        {
            "I AM THE DOORWARDEN! YOU SHALL NOT ENTER!", "Sorcery! Brutality! I will not falter!", "I cast you off, fools! Do not come near."
        };

        private sealed class Mind
        {
            public int Phase, Ms, Was, Pulls, Volley, Seen = -1;
            public double Turn;
            public readonly List<Entity> Keys = new List<Entity>();
            public readonly Dictionary<Entity, int> Slot = new Dictionary<Entity, int>();

            public bool At(int t) { return Ms >= t && Was < t; }
            public bool Every(int period, int first)
            {
                return Ms >= first && (Was < first || (Ms - first) / period != (Was - first) / period);
            }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Mind();
            host.StateStorage[Key] = Asleep;
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            BelladonnaFight.Picture(host, 2);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var m = state as Mind;
            var me = host as Enemy;
            if (m == null || me == null || host.Owner == null) return;
            m.Was = m.Ms;
            m.Ms += time.thisTickTimes;
            m.Keys.RemoveAll(k => k.Owner != host.Owner);
            switch (m.Phase)
            {
                case Asleep: Sleep(me, m); break;
                case Star: Stars(me, m, time); break;
                case Pull: Pulled(me, m, time); break;
                case Hourglass: Glass(me, m, time); break;
                default: Final(me, m, time); break;
            }
        }

        private static void Enter(Enemy me, Mind m, int phase)
        {
            m.Phase = phase;
            m.Volley = 0;
            m.Ms = m.Was = -1;
            me.StateStorage[Key] = phase;
            LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, phase != Hourglass);
            me.HpFloor = phase == Last ? 0 : (int) (LastAt * me.MaxHP);
            if (phase == Hourglass) ThessalFight.Say(me, Hour[Random.Next(Hour.Length)], 0);
            if (phase == Last) ThessalFight.Say(me, End[Random.Next(End.Length)], 0);
        }

        private static void Sleep(Enemy me, Mind m)
        {
            if (m.Seen < 0)
            {
                if (!me.Owner.Players.Values.Any(p => Math.Abs(p.X - me.X) <= OryxCastle.JanusHalf && Math.Abs(p.Y - me.Y) <= OryxCastle.JanusHalf)) return;
                m.Seen = m.Ms = m.Was = 0;
                ThessalFight.Say(me, "You bear witness to Janus, Doorwarden of Oryx. You will soon regret your decisions, your soul sealed away - forever.", 0);
                return;
            }
            for (int k = 3; k <= 8; k++)
                if (m.At(WakeMs * (k - 2) / 7)) BelladonnaFight.Picture(me, k);
            if (m.Ms < WakeMs) return;
            BelladonnaFight.Picture(me, 0);
            Summon(me, m);
        }

        private static void Summon(Enemy me, Mind m)
        {
            Enter(me, m, Star);
            ThessalFight.Say(me, "Keys, protect your master.", 0);
            m.Pulls = 0;
            Keys(me, m);
        }

        private static void Keys(Enemy me, Mind m)
        {
            string pre = me.ObjectDesc.ObjectId.StartsWith("Infested ", StringComparison.Ordinal) ? "Infested " : "";
            Drop(me, m);
            for (int i = 0; i < 8; i++)
            {
                double x, y;
                Edge(me, i, out x, out y);
                var key = LibraryShots.Spawn(me, pre + (i % 2 == 0 ? "md LightKey" : "md DarkKey"), x, y);
                m.Keys.Add(key);
                m.Slot[key] = i;
            }
        }

        private static void Edge(Entity me, int i, out double x, out double y)
        {
            double a = 45 * i;
            x = me.X + EdgeOut * Math.Sign(Math.Round(Cos(a), 3));
            y = me.Y + EdgeOut * Math.Sign(Math.Round(Sin(a), 3));
        }

        private static void Drop(Enemy me, Mind m)
        {
            foreach (var k in m.Keys) me.Owner.LeaveWorld(k);
            m.Keys.Clear();
            m.Slot.Clear();
        }

        private static void Stars(Enemy me, Mind m, RealmTime time)
        {
            if (m.Keys.Count == 0) { Enter(me, m, Hourglass); return; }
            foreach (var k in m.Keys)
            {
                double x, y;
                Edge(me, m.Slot[k], out x, out y);
                Trench.Step(k, x, y, 8, time.thisTickTimes);
            }
            if (m.Every(1200, 1000)) ThessalFight.Fan(me, time, 0, 18 * (m.Volley++ % 2), 10, 36);
            if (m.Every(1000, 800)) foreach (var k in m.Keys) ThessalFight.Fan(k, time, 0, 0, 15, 24);
            if (m.Ms >= StarMs) Enter(me, m, Pull);
        }

        private static void Pulled(Enemy me, Mind m, RealmTime time)
        {
            if (m.Keys.Count == 0) { Enter(me, m, Hourglass); return; }
            if (m.At(0) && ++m.Pulls % 2 == 0)
                me.HP = Math.Min(me.MaxHP, me.HP + HealAKey * m.Keys.Count);
            foreach (var k in m.Keys)
            {
                double a = 45 * m.Slot[k];
                Trench.Step(k, me.X + PullOut * Cos(a), me.Y + PullOut * Sin(a), 8, time.thisTickTimes);
            }
            if (m.Every(1000, 1500))
                foreach (var k in m.Keys)
                    for (int i = 0; i < 15; i++) LibraryShots.Fire(k, 0, k.X, k.Y, Random.NextDouble() * 360, time);
            if (m.Ms >= PullMs) Enter(me, m, Star);
        }

        private static void Glass(Enemy me, Mind m, RealmTime time)
        {
            var castle = me.Owner as OryxCastle;
            if (me.HP <= LastAt * me.MaxHP)
            {
                castle?.Unpaint();
                Enter(me, m, Last);
                Keys(me, m);
                return;
            }
            int beat = m.Ms / BeatMs, now = m.Ms % BeatMs, was = now - (m.Ms - m.Was);
            if (beat >= Beats)
            {
                castle?.Unpaint();
                Summon(me, m);
                return;
            }
            bool standing = beat % 2 == 0;
            Func<int, bool> at = t => now >= t && was < t;
            if (at(0) || at(800) || at(1600)) castle?.PaintHourglass(standing, HalfAngle);
            if (at(400) || at(1200) || at(WarnMs + 800)) castle?.Unpaint();
            for (int v = 0; v < 3; v++)
                if (at(WarnMs + 350 * v))
                    for (int side = 0; side < 2; side++)
                        LibraryShots.Fire(me, 1, me.X, me.Y, (standing ? 90 : 0) + 180 * side + (v % 2 == 0 ? 0 : 3.5), time, 11, 7);
        }

        private static void Final(Enemy me, Mind m, RealmTime time)
        {
            if (m.At(GuardMs)) LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, false);
            if (m.Every(500, 500))
            {
                double first = m.Volley++ % 2 == 0 ? 90 : 0;
                for (int side = 0; side < 2; side++) LibraryShots.Fire(me, 0, me.X, me.Y, first + 180 * side, time, 5, 10);
            }
            m.Turn += 45.0 * time.thisTickTimes / 1000;
            bool ring = m.Every(2000, 1500);
            foreach (var k in m.Keys)
            {
                double a = 45 * m.Slot[k] + m.Turn;
                Trench.Step(k, me.X + OrbitOut * Cos(a), me.Y + OrbitOut * Sin(a), 10, time.thisTickTimes);
                if (ring) ThessalFight.Fan(k, time, 1, 0, 15, 24);
            }
        }

        private static double Cos(double degrees) { return Math.Cos(degrees * Math.PI / 180); }
        private static double Sin(double degrees) { return Math.Sin(degrees * Math.PI / 180); }

        internal static void Fell(Entity host)
        {
            ThessalFight.Say(host, "I...I am dying. I...I have failed...", 0);
            (host.Owner as OryxCastle)?.Unpaint();
            foreach (var e in host.Owner.Enemies.Values.ToArray())
                if (e.ObjectDesc.ObjectId.EndsWith("md LightKey", StringComparison.Ordinal) || e.ObjectDesc.ObjectId.EndsWith("md DarkKey", StringComparison.Ordinal))
                    host.Owner.LeaveWorld(e);
        }
    }

    internal class JanusFell : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => { if (e.Host.Owner != null) JanusFight.Fell(e.Host); };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
