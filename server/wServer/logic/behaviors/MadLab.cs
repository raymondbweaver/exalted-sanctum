using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class LabDeath : Behavior
    {
        private readonly Action<MadLab, Entity> onDeath;

        public LabDeath(Action<MadLab, Entity> onDeath)
        {
            this.onDeath = onDeath;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var lab = e.Host.Owner as MadLab;
                if (lab != null) onDeath(lab, e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class VatHex : Behavior
    {
        private static readonly ConditionEffectIndex[] Hex = { ConditionEffectIndex.Hexed, ConditionEffectIndex.Speedy, ConditionEffectIndex.Stunned };
        private const double Range = 6;
        private readonly bool hex;

        public VatHex(bool hex)
        {
            this.hex = hex;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (host.Owner == null || host.Owner.Players == null) return;
            foreach (var p in host.Owner.Players.Values)
            {
                if (p.Dist(host) > Range || p.HasConditionEffect(ConditionEffects.Hexed) == hex || !InVat(p, hex ? "Lab Bad Vat Rug" : "Lab Good Vat Rug")) continue;
                foreach (var e in Hex)
                    p.ApplyConditionEffect(new ConditionEffect { Effect = e, DurationMS = hex ? -1 : 0 });
            }
        }

        internal static bool InVat(Player p, string water)
        {
            var map = p.Owner.Map;
            int x = (int) p.X, y = (int) p.Y;
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) return false;
            var tile = map[x, y];
            if (tile.ObjType != 0 && tile.ObjectDesc != null && tile.ObjectDesc.ProtectFromSink) return false;
            return p.Manager.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && desc.ObjectId == water;
        }
    }

    internal static class LabFight
    {
        internal static void Say(Entity host, string text)
        {
            host.Owner?.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static void Effect(Entity host, EffectType type, float ax, float ay, uint colour = 0xFFFFFFFF, float duration = 0, float bx = 0, float by = 0)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = type, TargetId = host.Id, PosA = new Position { X = ax, Y = ay }, PosB = new Position { X = bx, Y = by },
                Color = new ARGB(colour), Duration = duration
            }, null);
        }

        internal static void Resize(Entity host, int size)
        {
            host.Size = size;
            host.UpdateCount++;
        }

        internal static bool Passable(Entity host, float x, float y)
        {
            var w = host.Owner;
            if (w == null || x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return false;
            return w.IsPassable((int) x, (int) y, true, true);
        }

        internal static void Ring(Entity host, int id, double start, RealmTime time, int count, double gap)
        {
            LibraryShots.Fire(host, id, host.X, host.Y, start + gap * (count - 1) / 2, time, count, gap);
        }

        internal static Player Nearest(Entity host, double range)
        {
            return host.GetNearestEntity(range, null) as Player;
        }
    }

    internal class DrTerribleFight : Behavior
    {
        private const int RoundMs = 40000, FightMs = 20000, GasWarnMs = 5000, GasEveryMs = 2000, PotionFirstMs = 1800, PotionEveryMs = 2000;
        private static readonly int[] TurretAt = { 9600, 18600 };
        private const int ThrowMs = 1600, BubbleBlinkMs = 600, CageFirstMs = 2000, CageEveryMs = 4000, BubbleWalkMs = 1000;
        private const double Wake = 12;
        private const double ThrowRange = 4.7, Throwable = 10;
        private const int PickMs = 200;
        private const double GridStep = 0.6, ChaseStep = 0.9, HomeStep = 1.0, Box = 3, ChaseFrom = 3;

        private static readonly string[] Gas = { "Red Gas Spawner UL", "Red Gas Spawner UR", "Red Gas Spawner LL", "Red Gas Spawner LR" };
        private static readonly string[] FightTaunts =
        {
            "Have a deadly potion!", "My automatic turret will destroy you!", "Side effects may include your death!",
            "Don't worry, your death will be documented closely.", "If my calculations are correct, this will hurt you.",
            "You must have eaten your apple today.", "This isn't going to plan at all!", "What a terrible situation."
        };
        private static readonly string[] BubbleTaunts =
        {
            "Time to feed my pets!", "You'll make a nice snack for my creations.", "Time to delegate your death to my minions.",
            "Great Scott! I must retreat.", "You've beaten me back.", "At least my final creation is safe..."
        };

        private sealed class Fight
        {
            public bool Awake;
            public long Start;
            public float SX, SY;
            public readonly List<Entity> Spawners = new List<Entity>(), Cages = new List<Entity>(), Firing = new List<Entity>();
            public Entity Bubble;
            public bool InBubble;
            public int LastGas = -1, LastPotion = -1, LastBlink = -1, LastCage = -1;
            public int Turrets;
            public readonly List<Tuple<long, string, float, float>> Throws = new List<Tuple<long, string, float, float>>();
            public int PickLeft;
            public float VX, VY;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight { SX = host.X, SY = host.Y };
            LibraryShots.Condition(host, ConditionEffectIndex.Invincible, true);
        }

        private static void Find(Entity host, Fight f)
        {
            foreach (var e in host.Owner.Enemies.Values)
            {
                if (e.Dist(host) > 14 || e.ObjectDesc == null) continue;
                if (Array.IndexOf(Gas, e.ObjectDesc.ObjectId) >= 0) f.Spawners.Add(e);
            }
            foreach (var e in host.Owner.StaticObjects.Values)
            {
                if (e.Dist(host) > 14 || e.ObjectDesc == null) continue;
                if (e.ObjectDesc.ObjectId == "Monster Cage") f.Cages.Add(e);
                else if (e.ObjectDesc.ObjectId == "Dr Terrible Bubble") f.Bubble = e;
            }
            foreach (var e in host.Owner.Enemies.Values)
            {
                if (e.Dist(host) > 14 || e.ObjectDesc == null) continue;
                if (e.ObjectDesc.ObjectId == "Monster Cage" && !f.Cages.Contains(e)) f.Cages.Add(e);
                else if (e.ObjectDesc.ObjectId == "Dr Terrible Bubble" && f.Bubble == null) f.Bubble = e;
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = (Fight) state;
            if (host.Owner == null) return;
            if (!f.Awake)
            {
                if (host.GetNearestEntity(Wake, null) == null) return;
                f.Awake = true;
                Find(host, f);
                LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
                StartFight(host, f, time);
                return;
            }
            Land(host, f, time);
            int t = (int) ((time.tickTimes - f.Start) % RoundMs);
            if (!f.InBubble && t >= FightMs) StartBubble(host, f, time);
            else if (f.InBubble && t < FightMs) EndBubble(host, f, time);
            if (f.InBubble) BubbleTick(host, f, t - FightMs, time);
            else FightTick(host, f, t, time);
        }

        private void StartFight(Entity host, Fight f, RealmTime time)
        {
            f.Start = time.tickTimes - (f.Start == 0 ? 0 : (time.tickTimes - f.Start) % RoundMs);
            f.LastGas = f.LastPotion = -1;
            f.Turrets = 0;
            f.Firing.Clear();
            var pool = new List<Entity>(f.Spawners.FindAll(s => s.Owner != null));
            while (pool.Count > 0 && f.Firing.Count < 3)
            {
                var s = pool[Random.Next(pool.Count)];
                pool.Remove(s);
                f.Firing.Add(s);
            }
            foreach (var s in f.Firing)
            {
                LabFight.Effect(s, EffectType.Flashing, 0.5f, 10);
                LabFight.Effect(s, EffectType.CircleTelegraph, GasWarnMs / 1000f, 0.75f);
            }
        }

        private void FightTick(Entity host, Fight f, int t, RealmTime time)
        {
            if (t >= GasWarnMs)
            {
                int n = (t - GasWarnMs) / GasEveryMs;
                if (n != f.LastGas)
                {
                    if (f.LastGas < 0)
                        foreach (var s in f.Firing) LabFight.Effect(s, EffectType.Flashing, 0.5f, 40);
                    f.LastGas = n;
                    foreach (var s in f.Firing)
                        if (s.Owner != null) LabFight.Ring(s, 0, 270, time, 18, 20);
                }
            }
            if (t >= PotionFirstMs)
            {
                int n = (t - PotionFirstMs) / PotionEveryMs;
                if (n != f.LastPotion)
                {
                    f.LastPotion = n;
                    Throw(host, f, "Green Potion", time);
                }
            }
            if (f.Turrets < TurretAt.Length && t >= TurretAt[f.Turrets])
            {
                f.Turrets++;
                Throw(host, f, "Turret Attack", time);
            }
            if (t >= PotionFirstMs && (t - PotionFirstMs) % PotionEveryMs < time.thisTickTimes && Random.Next(8) == 0)
                LabFight.Say(host, FightTaunts[Random.Next(FightTaunts.Length)]);
            Wander(host, f, time);
        }

        private void Wander(Entity host, Fight f, RealmTime time)
        {
            int dt = time.thisTickTimes;
            f.PickLeft -= dt;
            if (f.PickLeft <= 0)
            {
                f.PickLeft += PickMs;
                if (f.PickLeft <= 0) f.PickLeft = PickMs;
                Pick(host, f);
            }
            float part = (float) Math.Min(dt, PickMs) / PickMs;
            if (!LabFight.Passable(host, host.X + f.VX * part, host.Y + f.VY * part))
            {
                int first = Random.Next(8), k = 0;
                for (; k < 8; k++)
                {
                    Grid(f, (first + k) % 8);
                    if (LabFight.Passable(host, host.X + f.VX * part, host.Y + f.VY * part)) break;
                }
                if (k == 8) { f.VX = f.VY = 0; return; }
            }
            host.Move(host.X + f.VX * part, host.Y + f.VY * part);
            host.UpdateCount++;
        }

        private void Pick(Entity host, Fight f)
        {
            double hx = f.SX - host.X, hy = f.SY - host.Y, hd = Math.Sqrt(hx * hx + hy * hy);
            if (Math.Abs(hx) > Box || Math.Abs(hy) > Box)
            {
                double k = Math.Min(1, HomeStep / hd);
                f.VX = (float) (hx * k); f.VY = (float) (hy * k);
                return;
            }
            var p = LabFight.Nearest(host, Throwable);
            if (p != null && p.Dist(host) >= ChaseFrom && Random.Next(3) == 0)
            {
                double px = p.X - host.X, py = p.Y - host.Y, pd = Math.Sqrt(px * px + py * py);
                f.VX = (float) (px / pd * ChaseStep); f.VY = (float) (py / pd * ChaseStep);
                return;
            }
            Grid(f, Random.Next(8));
        }

        private static void Grid(Fight f, int dir)
        {
            f.VX = (float) ((dir == 0 || dir == 1 || dir == 7 ? 1 : dir >= 3 && dir <= 5 ? -1 : 0) * GridStep);
            f.VY = (float) ((dir >= 1 && dir <= 3 ? 1 : dir >= 5 ? -1 : 0) * GridStep);
        }

        private void Throw(Entity host, Fight f, string what, RealmTime time)
        {
            var p = LabFight.Nearest(host, Throwable);
            if (p == null) return;
            double dx = p.X - host.X, dy = p.Y - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            double a = Random.NextDouble() * Math.PI * 2, off = Random.NextDouble() * 1.2;
            double tx = p.X + Math.Cos(a) * off, ty = p.Y + Math.Sin(a) * off;
            dx = tx - host.X; dy = ty - host.Y; d = Math.Sqrt(dx * dx + dy * dy);
            if (d > ThrowRange) { tx = host.X + dx / d * ThrowRange; ty = host.Y + dy / d * ThrowRange; }
            if (!LabFight.Passable(host, (float) tx, (float) ty)) { tx = p.X; ty = p.Y; }
            LabFight.Effect(host, EffectType.Throw, (float) tx, (float) ty, 0x00FFC600, ThrowMs / 1000f, host.X, host.Y);
            f.Throws.Add(Tuple.Create(time.tickTimes + ThrowMs, what, (float) tx, (float) ty));
        }

        private static void Land(Entity host, Fight f, RealmTime time)
        {
            for (int i = f.Throws.Count - 1; i >= 0; i--)
            {
                var th = f.Throws[i];
                if (time.tickTimes < th.Item1) continue;
                f.Throws.RemoveAt(i);
                LibraryShots.Spawn(host, th.Item2, th.Item3, th.Item4);
            }
        }

        private void StartBubble(Entity host, Fight f, RealmTime time)
        {
            f.InBubble = true;
            f.LastBlink = f.LastCage = -1;
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            foreach (var c in f.Cages) c.SetPresentationStyle("SetAlt2", time);
            LabFight.Say(host, BubbleTaunts[Random.Next(BubbleTaunts.Length)]);
            if (Random.Next(2) == 0) LabFight.Say(host, "Time to delegate your death to my minions.");
        }

        private void BubbleTick(Entity host, Fight f, int t, RealmTime time)
        {
            double dx = f.SX - host.X, dy = f.SY - host.Y, d = Math.Sqrt(dx * dx + dy * dy), step = 5.0 * time.thisTickTimes / 1000;
            if (d > 0.01 && t < BubbleWalkMs)
            {
                if (d <= step) host.Move(f.SX, f.SY);
                else host.Move((float) (host.X + dx / d * step), (float) (host.Y + dy / d * step));
                host.UpdateCount++;
            }
            if (t >= 2000) foreach (var c in f.Cages) c.SetPresentationStyle("", time);
            if (t >= 1000)
            {
                host.SetPresentationStyle("SetAlt1", time);
                int n = (t - 1000) / BubbleBlinkMs;
                if (n != f.LastBlink && f.Bubble != null)
                {
                    f.LastBlink = n;
                    f.Bubble.SetPresentationStyle(n % 2 == 0 ? "SetAlt1" : "SetAlt2", time);
                }
            }
            if (t >= CageFirstMs)
            {
                int n = (t - CageFirstMs) / CageEveryMs;
                if (n != f.LastCage)
                {
                    f.LastCage = n;
                    foreach (var c in f.Cages)
                        if (n == 0 || Random.Next(3) == 0) Release(host, c);
                }
            }
        }

        private void Release(Entity host, Entity cage)
        {
            if (host.Owner.Enemies.Count > 0)
            {
                int alive = 0;
                foreach (var e in host.Owner.Enemies.Values)
                    if (e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("Dr Terrible ") && e.Dist(host) < 20) alive++;
                if (alive >= 10) return;
            }
            int r = Random.Next(20);
            string kind = r < 9 ? "Dr Terrible Rampage Cyborg" : r < 18 ? "Dr Terrible Escaped Experiment" : "Dr Terrible Mini Bot";
            LibraryShots.Spawn(host, kind, cage.X, cage.Y);
        }

        private void EndBubble(Entity host, Fight f, RealmTime time)
        {
            f.InBubble = false;
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            host.SetPresentationStyle("", time);
            if (f.Bubble != null) f.Bubble.SetPresentationStyle("", time);
            foreach (var c in f.Cages) c.SetPresentationStyle("SetAlt1", time);
            LabFight.Say(host, "For Science!");
            StartFight(host, f, time);
        }
    }

    internal class CreationFight : Behavior
    {
        private const int WaveId = 1, BlastRingId = 6, SlowId = 3, EnergyId = 4, ShockId = 5, BlastId = 6;
        private const double Wake = 10, ChargeRange = 9, Step8 = 0.45, LeapSpeed = 15;
        private const int PickMs = 200;
        private static readonly string[] Taunts =
        {
            "You no hurt me.", "Attacks no hurt me!!!", "Little people's attacks tickle.", "Me can do this all day!", "You hurt master!",
            "What, you scared???"
        };

        private enum Mode { Asleep, Walk, Leap, Charged, Stream, Pet, ToBlue, Blue }

        private sealed class Fight
        {
            public Mode Mode;
            public int Ms;
            public int Size = 200;
            public int Rings, RingsDone;
            public int NextAttack = 1500;
            public int Attack;
            public int Shots;
            public int ChargeCool;
            public float TX, TY;
            public int RunDir = 1;
            public int PickMs, WX, WY;
            public bool HalfDone;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight();
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
        }

        private static bool OnGround(Entity host, string prefix)
        {
            var tile = host.Owner.Map[(int) host.X, (int) host.Y];
            string g;
            return host.Owner.Manager.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && (g = desc.ObjectId) != null && g.StartsWith(prefix);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = (Fight) state;
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            f.Ms += dt;
            f.ChargeCool -= dt;
            var p = LabFight.Nearest(host, 20);
            switch (f.Mode)
            {
                case Mode.Asleep:
                    if (LabFight.Nearest(host, Wake) == null) return;
                    To(f, Mode.Walk);
                    f.ChargeCool = 0;
                    return;
                case Mode.Walk:
                    if (p == null) return;
                    if (f.ChargeCool <= 0 && host.Dist(p) <= ChargeRange)
                    {
                        f.TX = p.X; f.TY = p.Y;
                        To(f, Mode.Leap);
                        return;
                    }
                    Walk(host, f, dt);
                    f.NextAttack -= dt;
                    if (f.NextAttack <= 0) StartAttack(host, enemy, f, p, time);
                    else if (f.Attack > 0) AttackTick(host, f, p, time);
                    return;
                case Mode.Leap:
                    if (Step(host, f.TX, f.TY, LeapSpeed, dt, 0.3) || f.Ms > 1500)
                    {
                        LabFight.Ring(host, ShockId, 270, time, 8, 45);
                        if (OnGround(host, "Lab Bad Vat")) { BecomePet(host, f, time); return; }
                        f.Rings = enemy.HP > enemy.MaxHP * 2 / 3 ? 2 : 3;
                        f.RingsDone = 0;
                        To(f, Mode.Charged);
                    }
                    return;
                case Mode.Charged:
                    ChargedTick(host, enemy, f, time);
                    return;
                case Mode.Stream:
                    if (f.Ms >= 2000 && (f.Ms - 2000) / 400 >= f.Shots)
                    {
                        if (f.Shots == 0) host.SetPresentationStyle("SetAlt1", time);
                        f.Shots++;
                        if (p != null) LibraryShots.Fire(host, BlastId, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, time);
                        if (f.Shots >= 11)
                        {
                            host.SetPresentationStyle("", time);
                            f.ChargeCool = 0;
                            To(f, Mode.Walk);
                        }
                    }
                    return;
                case Mode.Pet:
                    if (f.Ms >= 3000)
                    {
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                        if ((f.Ms - 3000) / 400 != (f.Ms - 3000 - dt) / 400)
                        {
                            float nx = host.X + 2 * f.RunDir;
                            if (LabFight.Passable(host, nx, host.Y)) { host.Move(nx, host.Y); host.UpdateCount++; }
                            f.RunDir = -f.RunDir;
                        }
                    }
                    if (f.Ms >= 7000)
                    {
                        float bx, by;
                        if (FindBlue(host, out bx, out by)) { f.TX = bx; f.TY = by; }
                        else { f.TX = host.X; f.TY = host.Y; }
                        To(f, Mode.ToBlue);
                    }
                    return;
                case Mode.ToBlue:
                    if (Step(host, f.TX, f.TY, 10, dt, 0.3) || f.Ms > 1500) To(f, Mode.Blue);
                    return;
                case Mode.Blue:
                    if (f.Ms >= 1200)
                    {
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                        host.SetPresentationStyle("", time);
                        if (p != null) LibraryShots.Fire(host, WaveId, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, time, 3, 25, aimed: true);
                        f.ChargeCool = 3000;
                        f.NextAttack = 600;
                        f.Attack = 0;
                        To(f, Mode.Walk);
                    }
                    return;
            }
        }

        private static void To(Fight f, Mode m)
        {
            f.Mode = m;
            f.Ms = 0;
            f.Shots = 0;
        }

        private static bool Step(Entity host, float tx, float ty, double speed, int dt, double stop)
        {
            double dx = tx - host.X, dy = ty - host.Y, d = Math.Sqrt(dx * dx + dy * dy);
            if (d <= stop) return true;
            double step = Math.Min(d, speed * dt / 1000);
            float nx = (float) (host.X + dx / d * step), ny = (float) (host.Y + dy / d * step);
            if (!LabFight.Passable(host, nx, ny)) return true;
            host.Move(nx, ny);
            host.UpdateCount++;
            return d - step <= stop;
        }

        private static void Walk(Entity host, Fight f, int dt)
        {
            f.PickMs -= dt;
            if (f.PickMs <= 0)
            {
                f.PickMs += PickMs;
                if (f.PickMs <= 0) f.PickMs = PickMs;
                int dir = Random.Next(8);
                f.WX = dir == 0 || dir == 1 || dir == 7 ? 1 : dir >= 3 && dir <= 5 ? -1 : 0;
                f.WY = dir >= 1 && dir <= 3 ? 1 : dir >= 5 ? -1 : 0;
            }
            if (f.WX == 0 && f.WY == 0) return;
            float part = (float) (Step8 * Math.Min(dt, PickMs) / PickMs);
            float nx = host.X + f.WX * part, ny = host.Y + f.WY * part;
            if (!LabFight.Passable(host, nx, ny) || Green(host, nx, ny)) { f.WX = f.WY = 0; return; }
            host.Move(nx, ny);
            host.UpdateCount++;
        }

        private static bool Green(Entity host, float x, float y)
        {
            var tile = host.Owner.Map[(int) x, (int) y];
            return host.Owner.Manager.GameData.Tiles.TryGetValue(tile.TileId, out var desc) && desc.ObjectId != null && desc.ObjectId.StartsWith("Lab Bad Vat");
        }

        private void StartAttack(Entity host, Enemy enemy, Fight f, Player p, RealmTime time)
        {
            int n = enemy.HP < enemy.MaxHP * 0.6 ? 3 : 2;
            f.Attack = 1 + Random.Next(n);
            f.Shots = 0;
            f.NextAttack = 4500 + Random.Next(3000);
            if (f.Attack == 3)
            {
                f.Attack = 0;
                LibraryShots.Flash(host, 0.1f, 20, 0xF7C0C1);
                if (Random.Next(2) == 0) LabFight.Say(host, Random.Next(2) == 0 ? "You stay still!" : "RAHHHHHHH!");
                To(f, Mode.Stream);
                return;
            }
            AttackTick(host, f, p, time);
        }

        private void AttackTick(Entity host, Fight f, Player p, RealmTime time)
        {
            int every = f.Attack == 1 ? 700 : 1000, count = f.Attack == 1 ? 3 : 5;
            if (f.Shots >= count) { f.Attack = 0; return; }
            if ((time.tickTimes / every) == ((time.tickTimes - time.thisTickTimes) / every) && f.Shots > 0) return;
            f.Shots++;
            if (f.Attack == 1) LibraryShots.Fire(host, WaveId, host.X, host.Y, Math.Atan2(p.Y - host.Y, p.X - host.X) * 180 / Math.PI, time, 3, 25, aimed: true);
            else LabFight.Ring(host, ShockId, 270, time, 8, 45);
        }

        private void ChargedTick(Entity host, Enemy enemy, Fight f, RealmTime time)
        {
            int t = f.Ms;
            if (f.Shots == 0 && t >= 400)
            {
                f.Shots = 1;
                LabFight.Say(host, Taunts[Random.Next(Taunts.Length)]);
                LibraryShots.Flash(host, 0.1f, 20, 0xF7C0C1);
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                LibraryShots.Condition(host, ConditionEffectIndex.Invincible, true);
            }
            int ringStart = f.RingsDone == 0 ? 600 : 600 + 2000 + (f.RingsDone - 1) * 1800 + 800;
            if (f.Shots >= 1 && f.RingsDone < f.Rings && t >= ringStart)
            {
                int grownBy = Math.Min(10, (t - ringStart) / 200 + 1);
                int want = f.Size + grownBy * 2;
                if (host.Size < want) LabFight.Resize(host, want);
                if (t >= ringStart + 1800)
                {
                    LabFight.Ring(host, EnergyId, f.RingsDone % 2 == 0 ? 202.5 : 180, time, 8, 45);
                    f.Size += 20;
                    f.Size = Math.Min(f.Size, 300);
                    f.RingsDone++;
                    if (f.RingsDone == 1)
                    {
                        LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                    }
                    host.SetPresentationStyle("SetAlt1", time);
                    if (f.RingsDone == 3) LabFight.Ring(host, BlastRingId, 180, time, 8, 45);
                    if (f.RingsDone < f.Rings) LibraryShots.Flash(host, 0.1f, 10, 0xF7C0C1);
                }
            }
            else if (f.RingsDone > 0 && t >= ringStart - 800 + 800 && f.RingsDone < f.Rings) host.SetPresentationStyle("", time);
            if (f.RingsDone >= f.Rings && t >= ringStart + 800)
            {
                host.SetPresentationStyle("", time);
                LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                f.ChargeCool = 8000;
                f.NextAttack = 2000;
                To(f, Mode.Walk);
            }
        }

        private void BecomePet(Entity host, Fight f, RealmTime time)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            host.SetPresentationStyle("SetAlt" + (2 + Random.Next(6)), time);
            f.Attack = 0;
            To(f, Mode.Pet);
        }

        private static bool FindBlue(Entity host, out float bx, out float by)
        {
            bx = by = 0;
            double best = double.MaxValue;
            int cx = (int) host.X, cy = (int) host.Y;
            for (int y = cy - 14; y <= cy + 14; y++)
                for (int x = cx - 18; x <= cx + 18; x++)
                {
                    if (x < 0 || y < 0 || x >= host.Owner.Map.Width || y >= host.Owner.Map.Height) continue;
                    var tile = host.Owner.Map[x, y];
                    if (!host.Owner.Manager.GameData.Tiles.TryGetValue(tile.TileId, out var desc) || desc.ObjectId == null || !desc.ObjectId.StartsWith("Lab Good Vat")) continue;
                    double d = (x + 0.5 - host.X) * (x + 0.5 - host.X) + (y + 0.5 - host.Y) * (y + 0.5 - host.Y);
                    if (d < best) { best = d; bx = x + 0.5f; by = y + 0.5f; }
                }
            return best < double.MaxValue;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
