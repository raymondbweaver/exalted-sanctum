using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{

    internal class RuthvenFight : Behavior
    {
        private const double Wake = 9.5, CoffinOut = 8.5, Corner = 6, FlySpeed = 10, CircleRadius = 5, CircleSpeed = 3;
        private const int ThrowAt = 3000, ThrowMs = 1600, RingAt = 4000, VolleyMs = 1600, FirstVolley = 3000, Volleys = 7, RingAfter = 400;
        private const int SmokeAt = 2000, NormalAt = 2200, OpenAt = 3200, TauntToOpen = 3200, LandToTaunt = 1000, DeathMs = 2000;
        private const int Dagger = 0, CoffinType = 0x1722;
        private static readonly int[][] Corners = { new[] { 1, 1 }, new[] { -1, 1 }, new[] { -1, -1 }, new[] { 1, -1 } };

        private enum Phase { Waiting, Opening, Corners, ToMiddle, Middle, Circling, Dying, Dead }

        private sealed class Fight
        {
            public Phase Phase;
            public float CX, CY;
            public long Start, RingTime, PhaseTime, LastVolley, FlightAt, NextBat, LandedAt;
            public int Volley, LastShape = -1, CornerIndex = -1;
            public bool Flying, Armed;
            public bool Thrown, CoffinsOut, Landed, Normal, Open, Taunted, OpenedCoffins, Styled;
            public float TX, TY;
            public readonly List<Entity> Coffins = new List<Entity>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var f = new Fight { CX = (float) Math.Floor(host.X) + 1, CY = (float) Math.Floor(host.Y) + 1 };
            state = f;
            LibraryShots.Condition(host, ConditionEffectIndex.Invincible, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = (Fight) state;
            var enemy = host as Enemy;
            if (host.Owner == null || enemy == null) return;
            long now = time.tickTimes;
            if (f.Phase == Phase.Waiting)
            {
                if (host.GetNearestEntity(Wake, null) == null) return;
                f.Phase = Phase.Opening;
                f.Start = now;
                LabFight.Say(host, "Come, my minions. It seems that Lord Oryx has brought us supper!");
                LabFight.Effect(host, EffectType.Flashing, 1.0f, 3, 0xFFFF0000);
                return;
            }
            if (f.Phase == Phase.Dead) return;
            enemy.HpFloor = f.Phase == Phase.Opening || f.Phase == Phase.Corners ? enemy.MaxHP / 2 : 0;
            if (f.Phase == Phase.Circling && enemy.HP <= 1)
            {
                LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
                StartFlight(host, f, now, f.CX, f.CY);
                f.Phase = Phase.Dying;
                f.PhaseTime = now;
                f.Taunted = false;
                f.Landed = false;
                return;
            }
            switch (f.Phase)
            {
                case Phase.Opening:
                    if (!f.Thrown && now - f.Start >= ThrowAt)
                    {
                        f.Thrown = true;
                        foreach (var w in new[] { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 } })
                            CursedLibraryThrow(host, f.CX + w[0] * CoffinOut, f.CY + w[1] * CoffinOut);
                    }
                    if (f.Thrown && !f.CoffinsOut && now - f.Start >= ThrowAt + ThrowMs)
                        CoffinsLand(host, f);
                    if (now - f.Start >= RingAt)
                    {
                        f.Phase = Phase.Corners;
                        Ring(host, f, now, time);
                    }
                    break;
                case Phase.Corners:
                    if (!f.CoffinsOut && now - f.Start >= ThrowAt + ThrowMs) CoffinsLand(host, f);
                    Fly(host, f, now, time);
                    CornerTick(host, f, now, time);
                    if (enemy.HP <= enemy.MaxHP / 2)
                    {
                        LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
                        StartFlight(host, f, now, f.CX, f.CY);
                        f.Phase = Phase.ToMiddle;
                        f.Landed = false;
                    }
                    break;
                case Phase.ToMiddle:
                    if (Fly(host, f, now, time) && !f.Landed)
                    {
                        f.Landed = true;
                        f.PhaseTime = now;
                        LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
                        LabFight.Effect(host, EffectType.Flashing, 0.5f, 1, 0xFFFFFFFF);
                        for (int i = 0; i < 3; i++) Spawn(host, "Vampire Bat Swarmer Ruthven", host.X, host.Y);
                    }
                    if (f.Landed && !f.Normal && now - f.PhaseTime >= 200)
                    {
                        f.Normal = true;
                        host.SetPresentationStyle("SetNormal", time);
                    }
                    if (f.Landed && now - f.PhaseTime >= LandToTaunt)
                    {
                        f.Phase = Phase.Middle;
                        f.PhaseTime = now;
                        f.OpenedCoffins = false;
                        f.Styled = false;
                        LabFight.Say(host, "I will turn your blood into my wine!");
                        LabFight.Effect(host, EffectType.Flashing, 0.5f, 6, 0xFFFF0000);
                        foreach (var c in f.Coffins)
                            if (c.Owner != null) LabFight.Effect(c, EffectType.Flashing, 0.6f, 5, 0xFFFFFFFF);
                        f.Armed = false;
                        f.LastVolley = now - VolleyMs + FirstVolley;
                    }
                    break;
                case Phase.Middle:
                    if (!f.Styled && now - f.PhaseTime >= 200)
                    {
                        f.Styled = true;
                        host.SetPresentationStyle("", time);
                    }
                    if (!f.Armed && now - f.PhaseTime >= FirstVolley)
                    {
                        f.Armed = true;
                        foreach (var c in f.Coffins) CoffinCreature.Arm(c);
                    }
                    if (!f.OpenedCoffins && now - f.PhaseTime >= TauntToOpen)
                    {
                        f.OpenedCoffins = true;
                        LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                        foreach (var c in f.Coffins) CoffinCreature.Open(c);
                    }
                    Volley(host, f, now, time);
                    if (f.OpenedCoffins && !f.Coffins.Exists(c => c.Owner != null && c.Owner == host.Owner))
                    {
                        f.Phase = Phase.Circling;
                        f.PhaseTime = now;
                        f.Open = false;
                        LabFight.Say(host, "Blasphemous vagrants! The next coffin shall be yours!");
                        LabFight.Effect(host, EffectType.Flashing, 1.0f, 3, 0xFFFFFFFF);
                        f.LastVolley = now - VolleyMs + FirstVolley;
                    }
                    break;
                case Phase.Circling:
                    if (!f.Open && now - f.PhaseTime >= TauntToOpen)
                    {
                        f.Open = true;
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                    }
                    Circle(host, f, time);
                    Volley(host, f, now, time);
                    break;
                case Phase.Dying:
                    bool there = Fly(host, f, now, time);
                    if (!f.Taunted && (there && now - f.LandedAt >= 200 || now - f.PhaseTime >= 2000))
                    {
                        f.Taunted = true;
                        f.Flying = false;
                        f.PhaseTime = now;
                        LabFight.Say(host, "DRRRRRAAT!");
                        LabFight.Effect(host, EffectType.Flashing, 0.4f, 5, 0xFF000000);
                    }
                    if (f.Taunted && !f.Normal && now - f.PhaseTime >= 200)
                    {
                        f.Normal = true;
                        host.SetPresentationStyle("SetNormal", time);
                    }
                    if (f.Taunted && !f.Landed && now - f.PhaseTime >= DeathMs - 200)
                    {
                        f.Landed = true;
                        LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
                    }
                    if (f.Taunted && now - f.PhaseTime >= DeathMs)
                    {
                        LabFight.Effect(host, EffectType.NovaNoAoe, 1.0f, 0, 0xFFFF0000);
                        for (int i = 0; i < 5; i++) Spawn(host, "Vampire Bat Swarmer Ruthven", host.X, host.Y);
                        f.Phase = Phase.Dead;
                        enemy.Death(time);
                    }
                    break;
            }
        }

        private void Ring(Entity host, Fight f, long now, RealmTime time)
        {
            LibraryShots.Fire(host, Dagger, host.X, host.Y, Random.NextDouble() * 360, time, 20, 18);
            LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
            f.CornerIndex = f.CornerIndex < 0 ? Random.Next(4) : (f.CornerIndex + (Random.Next(2) == 0 ? 1 : 3)) % 4;
            StartFlight(host, f, now, f.CX + Corners[f.CornerIndex][0] * (float) Corner, f.CY + Corners[f.CornerIndex][1] * (float) Corner);
            f.RingTime = now;
            f.Volley = 0;
            f.Normal = f.Open = false;
        }

        private void StartFlight(Entity host, Fight f, long now, float x, float y)
        {
            f.TX = x;
            f.TY = y;
            f.Flying = true;
            f.FlightAt = now + 200;
            f.NextBat = now;
            f.Normal = false;
        }

        private bool Fly(Entity host, Fight f, long now, RealmTime time)
        {
            if (!f.Flying) return true;
            if (now >= f.FlightAt)
            {
                if (host.PresentationStyle != "SetInvis")
                {
                    LibraryShots.Condition(host, ConditionEffectIndex.Invincible, true);
                    host.SetPresentationStyle("SetInvis", time);
                }
                double dx = f.TX - host.X, dy = f.TY - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
                double step = FlySpeed * time.thisTickTimes / 1000.0;
                if (host.HasConditionEffect(ConditionEffects.Paralyzed)) { }
                else if (step >= d) { host.Move(f.TX, f.TY); f.Flying = false; f.LandedAt = now; }
                else host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
                host.UpdateCount++;
            }
            if (now >= f.NextBat || !f.Flying)
            {
                f.NextBat += 200;
                Spawn(host, "Vampire Bat Swarmer Boss", host.X, host.Y);
            }
            return !f.Flying;
        }

        private void CornerTick(Entity host, Fight f, long now, RealmTime time)
        {
            long t = now - f.RingTime;
            if (!f.Landed && t >= SmokeAt)
            {
                f.Landed = true;
                LabFight.Effect(host, (EffectType) 25, 0.5f, 2.5f);
            }
            if (!f.Normal && t >= NormalAt)
            {
                f.Normal = true;
                host.SetPresentationStyle("SetNormal", time);
            }
            if (!f.Open && t >= OpenAt)
            {
                f.Open = true;
                LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
            }
            if (f.Volley < Volleys && t >= FirstVolley + f.Volley * VolleyMs)
            {
                f.Volley++;
                Shape(host, f, time);
            }
            if (f.Volley >= Volleys && t >= FirstVolley + (Volleys - 1) * VolleyMs + RingAfter)
            {
                f.Landed = false;
                Ring(host, f, now, time);
            }
        }

        private void Volley(Entity host, Fight f, long now, RealmTime time)
        {
            if (now - f.LastVolley < VolleyMs) return;
            f.LastVolley = now;
            Shape(host, f, time);
        }

        private void Shape(Entity host, Fight f, RealmTime time)
        {
            Entity target = host.GetNearestEntity(20, null);
            if (target == null) return;
            double aim = Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI;
            int shape;
            do shape = Random.Next(4); while (shape == f.LastShape);
            f.LastShape = shape;
            switch (shape)
            {
                case 0:
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim, time);
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim - 50, time, 4, 15);
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim + 50, time, 4, 15);
                    break;
                case 1:
                    foreach (int a in new[] { -80, 0, 80 }) LibraryShots.Fire(host, Dagger, host.X, host.Y, aim + a, time, 3, 15);
                    break;
                case 2:
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim - 80, time, 2, 15);
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim + 20, time, 6, 15);
                    break;
                default:
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim + 80, time, 2, 15);
                    LibraryShots.Fire(host, Dagger, host.X, host.Y, aim - 20, time, 6, 15);
                    break;
            }
        }

        private static void Circle(Entity host, Fight f, RealmTime time)
        {
            double angle = Math.Atan2(host.Y - f.CY, host.X - f.CX) + CircleSpeed / CircleRadius * time.thisTickTimes / 1000.0;
            float x = f.CX + (float) (Math.Cos(angle) * CircleRadius), y = f.CY + (float) (Math.Sin(angle) * CircleRadius);
            double dx = x - host.X, dy = y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double step = CircleSpeed * time.thisTickTimes / 1000.0;
            if (step >= d) host.Move(x, y);
            else host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
            host.UpdateCount++;
        }

        private static void CoffinsLand(Entity host, Fight f)
        {
            f.CoffinsOut = true;
            foreach (var w in new[] { new[] { 0, -1 }, new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 } })
            {
                var c = Spawn(host, "Coffin Creature", f.CX + w[0] * CoffinOut, f.CY + w[1] * CoffinOut);
                LabFight.Effect(c, EffectType.Flashing, 0.6f, 5, 0xFFFF0000);
                CoffinCreature.Close(c, w[1] < 0);
                f.Coffins.Add(c);
            }
        }

        private static void CursedLibraryThrow(Entity host, double x, double y)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = host.Id, PosA = new Position { X = (float) x, Y = (float) y },
                PosB = new Position { X = host.X, Y = host.Y }, Color = new ARGB(CoffinType), Duration = ThrowMs / 1000f
            }, null);
        }

        private static Entity Spawn(Entity host, string name, double x, double y)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            e.Move((float) x, (float) y);
            host.Owner.EnterWorld(e);
            return e;
        }
    }

    internal class CoffinCreature : Behavior
    {
        private const int CrossMs = 2000, FirstCross = 3000, AimMs = 400;
        private const double AimRange = 10;

        private sealed class Lid
        {
            public bool Open, North, Set;
            public long Born, LastCross, LastAim;
            public int Crosses;
        }

        private static readonly ConditionalWeakTable<Entity, Lid> lids = new ConditionalWeakTable<Entity, Lid>();

        internal static void Close(Entity coffin, bool north)
        {
            lids.AddOrUpdate(coffin, new Lid { North = north, Set = true });
            LibraryShots.Condition(coffin, ConditionEffectIndex.Invulnerable, true);
        }

        internal static void Arm(Entity coffin)
        {
            if (coffin.Owner == null) return;
            if (lids.TryGetValue(coffin, out var lid)) lid.Open = true;
        }

        internal static void Open(Entity coffin)
        {
            if (coffin.Owner == null) return;
            Arm(coffin);
            LibraryShots.Condition(coffin, ConditionEffectIndex.Invulnerable, false);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Lid lid = lids.GetOrCreateValue(host);
            long now = time.tickTimes;
            if (lid.Born == 0) lid.Born = now;
            if (now - lid.Born >= FirstCross && now - lid.LastCross >= CrossMs)
            {
                lid.LastCross = now;
                double a = (lid.Crosses + (lid.North ? 1 : 0)) % 2 == 0 ? 126 : 306;
                lid.Crosses++;
                LibraryShots.Fire(host, 1, host.X, host.Y, a + 144, time, 5, 72);
            }
            if (lid.Open && now - lid.LastAim >= AimMs)
            {
                Entity target = host.GetNearestEntity(AimRange, null);
                if (target != null)
                {
                    lid.LastAim = now;
                    LibraryShots.Fire(host, 0, host.X, host.Y, Math.Atan2(target.Y - host.Y, target.X - host.X) * 180 / Math.PI, time);
                }
            }
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                lids.Remove(e.Host);
            };
        }
    }

    internal class CoffinOpen : Behavior
    {
        private const double At = 0.75;
        private const int BatWaves = 11, BatsAWave = 4, WaveMs = 200, SecondMs = 1000;
        private readonly int nosferatu;

        public CoffinOpen(int nosferatu)
        {
            this.nosferatu = nosferatu;
        }

        private sealed class Opening
        {
            public long Opened = -1;
            public int Waves, Nosferatu;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Opening();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var o = (Opening) state;
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            if (o.Opened < 0)
            {
                if (enemy.HP > enemy.MaxHP * At) return;
                o.Opened = time.tickTimes;
            }
            long t = time.tickTimes - o.Opened;
            if (o.Nosferatu < nosferatu && t >= o.Nosferatu * SecondMs)
            {
                o.Nosferatu++;
                Spawn(host, "Nosferatu");
            }
            while (o.Waves < BatWaves && t >= o.Waves * WaveMs)
            {
                o.Waves++;
                for (int i = 0; i < BatsAWave; i++) Spawn(host, "Vampire Bat Swarmer");
            }
        }

        private static void Spawn(Entity host, string name)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            e.Move(host.X, host.Y);
            host.Owner.EnterWorld(e);
        }
    }

    internal class RuthvenBatLeash : CycleBehavior
    {
        private const double Far = 2, Near = 0.7, Speed = 11;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = false; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool chasing = state is bool && (bool) state;
            Status = CycleStatus.NotStarted;
            var lord = host.GetNearestEntity(40, host.Manager.GameData.IdToObjectType["Lord Ruthven"]) as Enemy;
            double d = lord == null || lord.HP <= 0 ? 0 : host.Dist(lord);
            state = chasing = d >= Far || chasing && d > Near;
            if (!chasing) return;
            Trench.Step(host, lord.X, lord.Y, Speed, time.thisTickTimes);
            Status = CycleStatus.InProgress;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
