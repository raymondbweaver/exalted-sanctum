using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal static class LibraryShots
    {
        internal static void Fire(Entity host, int id, double x, double y, double angle, RealmTime time, int count = 1, double gap = 0,
            bool turning = false, bool afterMove = false)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(id);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, wServer.logic.Behavior.Random.Next(desc.MinDamage, desc.MaxDamage));
            double rad = angle * Math.PI / 180, step = gap * Math.PI / 180;
            double start = rad - step * (count - 1) / 2;
            Action<Position> fire = at =>
            {
                double from = start;
                int shots = DazedVolley.Cut(host, count, step, turning, ref from);
                byte first = 0;
                for (int i = 0; i < shots; i++)
                {
                    Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, at, (float) (from + step * i));
                    host.Owner.EnterWorld(prj);
                    if (i == 0) first = prj.ProjectileId;
                }
                host.Owner.BroadcastPacket(new MultiShootPacket
                {
                    BulletId = first, OwnerId = host.Id, Position = at, Angle = (float) from, Damage = (short) dmg,
                    BulletType = (byte) desc.BulletType, AngleIncrement = (float) step, NumShots = (byte) shots
                }, null);
            };
            if (afterMove) ShotStart.Fire(host, true, fire);
            else ShotStart.Fire(host, desc, x, y, fire);
        }

        internal static void Waves(Entity host, int id, double cx, double cy, int holeWidth, RealmTime time, Random random)
        {
            if (((float)cx).CompareTo(host.X) == 0 && ((float)cy).CompareTo(host.Y) == 0)
            {
                ShotStart.Fire(host, host.ObjectDesc.ProjectileById(id), c => WavesAt(host, id, c.X, c.Y, holeWidth, time, random));
                return;
            }
            WavesAt(host, id, cx, cy, holeWidth, time, random);
        }

        private static void WavesAt(Entity host, int id, double cx, double cy, int holeWidth, RealmTime time, Random random)
        {
            int[][] ways = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } };
            double[] angles = { 0, 90, 180, 270 };
            for (int w = 0; w < 4; w++)
            {
                int hole = random.Next(5 - holeWidth + 1) - 2;
                for (int k = -2; k <= 2; k++)
                {
                    if (k >= hole && k < hole + holeWidth) continue;
                    double x = cx + ways[w][0] * 2 + ways[w][1] * k, y = cy + ways[w][1] * 2 + ways[w][0] * k;
                    Fire(host, id, x, y, angles[w], time);
                }
            }
        }

        internal static void Throw(Entity host, double toX, double toY, double fromX, double fromY, float seconds)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = (EffectType) 16, TargetId = host.Id, PosA = new Position { X = (float) toX, Y = (float) toY },
                PosB = new Position { X = (float) fromX, Y = (float) fromY }, Color = new ARGB(0xab79), Duration = seconds
            }, null);
        }

        internal static void Flash(Entity host, float period, float cycles, uint colour)
        {
            host.Owner?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = host.Id, PosA = new Position { X = period, Y = cycles }, Color = new ARGB(colour)
            }, null);
        }

        internal static Entity Spawn(Entity host, string name, double x, double y)
        {
            Entity e = Entity.Resolve(host.Manager, name);
            e.Move((float) x, (float) y);
            host.Owner.EnterWorld(e);
            return e;
        }

        internal static void Condition(Entity host, ConditionEffectIndex effect, bool on)
        {
            host.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = on ? -1 : 0 });
        }
    }

    internal class LibraryDeath : Behavior
    {
        private readonly Action<CursedLibrary, Entity> onDeath;

        public LibraryDeath(Action<CursedLibrary, Entity> onDeath)
        {
            this.onDeath = onDeath;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var library = e.Host.Owner as CursedLibrary;
                if (library != null) onDeath(library, e.Host);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class BookBombFuse : Behavior
    {
        private const int WaveId = 1;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = (int) state, now = before + time.thisTickTimes;
            state = now;
            if (before < 200 && now >= 200) LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            if (before < 600 && now >= 600)
            {
                LibraryShots.Throw(host, host.X, host.Y, host.X, host.Y, 1.0f);
                LibraryShots.Flash(host, 2.0f, 1.0f, 0xFFCE332C);
            }
            if (before < 1600 && now >= 1600)
            {
                var at = new Position { X = host.X, Y = host.Y };
                host.Owner.BroadcastPacket(new AOEPacket
                {
                    Position = at, Radius = 4.5f, Damage = 125, Effects = ConditionEffectIndex.Silenced, EffectDuration = 4,
                    OriginType = host.ObjectType
                }, null);
                host.Owner.FoesAOE(at, 4.5f, p =>
                {
                    p.Damage(125, host as Character, false);
                    (p as Player)?.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Silenced, DurationMS = 4000 });
                });
                LibraryShots.Waves(host, WaveId, host.X, host.Y, 2, time, Random);
            }
            if (now >= 1800 && host.Owner != null) host.Owner.LeaveWorld(host);
        }
    }

    internal class AvalonFight : Behavior
    {
        private const int WaveId = 1, FireballA = 2, FireballB = 3, FireballC = 4;
        private const double Pitch = 14, Speed = 9, Wake = 10;
        private const double Phase2 = 0.70, Phase3 = 0.35;

        private sealed class Fight
        {
            public int Phase;
            public double CX, CY;
            public int SX, SY;
            public bool Moving;
            public int Wait;
            public int Step;
            public int Side;
            public Entity Candle;
            public readonly List<Tuple<int, double, double>> Bombs = new List<Tuple<int, double, double>>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight { CX = host.X, CY = host.Y };
            LibraryShots.Condition(host, ConditionEffectIndex.Invincible, true);
        }

        private static void Say(Entity host, string text)
        {
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = (Fight) state;
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            for (int i = f.Bombs.Count - 1; i >= 0; i--)
            {
                var b = f.Bombs[i];
                if (b.Item1 - dt > 0) { f.Bombs[i] = Tuple.Create(b.Item1 - dt, b.Item2, b.Item3); continue; }
                f.Bombs.RemoveAt(i);
                LibraryShots.Spawn(host, "Library Book Bomb", b.Item2, b.Item3);
            }

            if (f.Phase == 0)
            {
                if (host.GetNearestEntity(Wake, null) == null) return;
                f.Phase = 1;
                Say(host, "Stay back! You have no business here!");
                LibraryShots.Condition(host, ConditionEffectIndex.Invincible, false);
                f.Candle = LibraryShots.Spawn(host, "Library Avalon Candle Helper", host.X, host.Y);
                f.Side = Random.Next(2) == 0 ? -1 : 1;
                f.Step = 0;
                LeaveSquare(host, f);
                return;
            }

            if (f.Phase == 1 && enemy.HP <= enemy.MaxHP * Phase2) StartPhase2(host, enemy, f);
            else if (f.Phase == 2 && enemy.HP <= enemy.MaxHP * Phase3) StartPhase3(host, enemy, f, time);

            if (f.Candle != null && f.Candle.Owner != null)
            {
                double a = time.tickTimes / 300.0;
                f.Candle.Move(host.X + (float) (Math.Cos(a) * 0.4), host.Y + (float) (Math.Sin(a) * 0.4));
                f.Candle.UpdateCount++;
            }

            if (f.Moving)
            {
                double tx = f.CX + f.SX * Pitch, ty = f.CY + f.SY * Pitch;
                double dx = tx - host.X, dy = ty - host.Y, dist = Math.Sqrt(dx * dx + dy * dy);
                double step = Speed * dt / 1000.0;
                if (dist <= step)
                {
                    host.Move((float) tx, (float) ty);
                    f.Moving = false;
                    Arrived(host, enemy, f, time);
                }
                else host.Move((float) (host.X + dx / dist * step), (float) (host.Y + dy / dist * step));
                host.UpdateCount++;
                return;
            }

            f.Wait -= dt;
            if (f.Wait > 0) return;
            switch (f.Phase)
            {
                case 1:
                    LeaveSquare(host, f);
                    break;
                case 2:
                    Phase2Volley(host, f, time);
                    break;
                case 3:
                    if (f.Step == -1)
                    {
                        Phase3Stop(host, f, time);
                        break;
                    }
                    LibraryShots.Condition(host, ConditionEffectIndex.Armored, false);
                    LibraryShots.Condition(host, ConditionEffectIndex.ArmorBroken, true);
                    var next = Neighbours(f.SX, f.SY);
                    var pick = next[Random.Next(next.Count)];
                    GoTo(f, pick[0], pick[1]);
                    break;
            }
        }

        private static readonly int[][] Round = { new[] { 1, 0 }, new[] { 1, -1 }, new[] { 0, -1 }, new[] { 0, 0 }, new[] { -1, 0 }, new[] { -1, 1 }, new[] { 0, 1 }, new[] { 0, 0 } };

        private void LeaveSquare(Entity host, Fight f)
        {
            LibraryShots.Spawn(host, "Library Book Bomb", f.CX + f.SX * Pitch, f.CY + f.SY * Pitch);
            int[] to = Round[f.Step % Round.Length];
            f.Step++;
            GoTo(f, to[0] * f.Side, to[1]);
        }

        private static void GoTo(Fight f, int sx, int sy)
        {
            f.SX = sx;
            f.SY = sy;
            f.Moving = true;
        }

        private void Arrived(Entity host, Enemy enemy, Fight f, RealmTime time)
        {
            switch (f.Phase)
            {
                case 1:
                    f.Wait = 400;
                    break;
                case 2:
                    f.Wait = 1600;
                    break;
                case 3:
                    f.Wait = 200;
                    f.Step = -1;
                    break;
            }
        }

        private void StartPhase2(Entity host, Enemy enemy, Fight f)
        {
            f.Phase = 2;
            if (enemy.HP < enemy.MaxHP * Phase2) enemy.HP = (int) (enemy.MaxHP * Phase2);
            Say(host, "Leave me be!");
            LibraryShots.Flash(host, 0.5f, 6.0f, 0xFF0000FF);
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            if (f.Candle != null && f.Candle.Owner != null) host.Owner.LeaveWorld(f.Candle);
            f.Candle = null;
            f.Step = 0;
            GoTo(f, 0, 0);
            f.Wait = 0;
        }

        private void Phase2Volley(Entity host, Fight f, RealmTime time)
        {
            if (host.HasConditionEffect(ConditionEffects.Invulnerable)) LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            int[][] order = { new[] { 0, -1 }, new[] { 0, 1 }, new[] { 1, 0 }, new[] { -1, 0 } };
            int[] sq = order[f.Step % 4];
            f.Step++;
            ThrowBook(host, f, sq[0], sq[1]);
            var me = host;
            host.Owner.Timers.Add(new WorldTimer(200, (w, t) => { if (me.Owner != null) Fireballs(me, t); }));
            host.Owner.Timers.Add(new WorldTimer(400, (w, t) => { if (me.Owner != null) LibraryShots.Waves(me, WaveId, me.X, me.Y, 1, t, Random); }));
            f.Wait = 1410;
        }

        private void ThrowBook(Entity host, Fight f, int sx, int sy)
        {
            double x = f.CX + sx * Pitch, y = f.CY + sy * Pitch;
            LibraryShots.Throw(host, x, y, host.X, host.Y, 1.6f);
            f.Bombs.Add(Tuple.Create(1600, x, y));
        }

        private static void Fireballs(Entity host, RealmTime time)
        {
            LibraryShots.Fire(host, FireballA, host.X, host.Y, 0, time, 4, 90);
            foreach (double a in new[] { 247.5, 67.5, 337.5, 157.5 })
                LibraryShots.Fire(host, FireballB, host.X, host.Y, a, time, 2, 45);
            LibraryShots.Fire(host, FireballC, host.X, host.Y, 45, time, 4, 90);
        }

        private void StartPhase3(Entity host, Enemy enemy, Fight f, RealmTime time)
        {
            f.Phase = 3;
            if (enemy.HP < enemy.MaxHP * Phase3) enemy.HP = (int) (enemy.MaxHP * Phase3);
            enemy.UpdateCount++;
            LibraryShots.Waves(host, WaveId, host.X, host.Y, 1, time, Random);
            LibraryShots.Flash(host, 0.5f, 2.0f, 0xFF0000FF);
            Say(host, "I cast off you mongrels! Do not tamper with my collection!");
            Summon(host);
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
            LibraryShots.Condition(host, ConditionEffectIndex.ArmorBroken, true);
            f.Moving = false;
            f.Step = -1;
            f.Wait = 2030;
        }

        private static readonly string[] Soulless = { "Library Soulless Scribe", "Library Soulless Scholar", "Library Soulless Student" };

        private void Summon(Entity host)
        {
            LibraryShots.Spawn(host, Soulless[Random.Next(Soulless.Length)], host.X, host.Y);
        }

        private static List<int[]> Neighbours(int sx, int sy)
        {
            var list = new List<int[]>();
            foreach (var d in new[] { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } })
                if (Math.Abs(sx + d[0]) <= 1 && Math.Abs(sy + d[1]) <= 1) list.Add(new[] { sx + d[0], sy + d[1] });
            return list;
        }

        private void Phase3Stop(Entity host, Fight f, RealmTime time)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            LibraryShots.Condition(host, ConditionEffectIndex.ArmorBroken, false);
            LibraryShots.Condition(host, ConditionEffectIndex.Armored, true);
            LibraryShots.Flash(host, 1.0f, 3.0f, 0xFF8B0000);
            Fireballs(host, time);
            var next = Neighbours(f.SX, f.SY);
            int books = 1 + Random.Next(2);
            for (int i = 0; i < books && next.Count > 0; i++)
            {
                int k = Random.Next(next.Count);
                ThrowBook(host, f, next[k][0], next[k][1]);
                next.RemoveAt(k);
            }
            var me = host;
            host.Owner.Timers.Add(new WorldTimer(200, (w, t) => { if (me.Owner != null) LibraryShots.Waves(me, WaveId, me.X, me.Y, 1, t, Random); }));
            Summon(host);
            f.Step = 0;
            f.Wait = 2620;
        }
    }

    internal class PhantomFight : Behavior
    {
        private const int Bolt = 0, Star = 1, Spinner = 2;
        private const double Room = 9;
        private static readonly string[] Wisps =
        {
            "Library Corruption Phantom Wisp Charger", "Library Corruption Phantom Wisp Stalker", "Library Corruption Phantom Wisp Watcher",
            "Library Corruption Phantom Wisp Ravager"
        };

        private sealed class Fight
        {
            public int Phase;
            public double EX, EY, Angle, Radius = 1.5, Turn = 19, Spiral;
            public int Wave, Wait, ShootCool, SpinnerCool = 1000, StarCool, AuraCool, HealCool, BombCool, Stars;
            public int Size = 150, SizeGoal = 150;
            public double SizeStep;
            public readonly List<Entity> Alive = new List<Entity>();
            public bool Pleaded;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight { EX = host.X, EY = host.Y };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = (Fight) state;
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            double ticks = dt / 200.0;

            if (f.Phase == 2 && Random.NextDouble() < dt / 10000.0) f.Turn = -f.Turn;
            f.Angle += f.Turn * ticks;
            double goal = f.Phase == 2 ? 4 : 1.5;
            f.Radius += Math.Max(-0.6 * ticks, Math.Min(0.6 * ticks, goal - f.Radius));
            double rad = f.Angle * Math.PI / 180;
            host.Move((float) (f.EX + Math.Cos(rad) * f.Radius), (float) (f.EY + Math.Sin(rad) * f.Radius));
            host.UpdateCount++;
            if (f.Size != f.SizeGoal)
            {
                f.SizeStep += 3 * ticks;
                int by = (int) f.SizeStep;
                f.SizeStep -= by;
                f.Size += Math.Sign(f.SizeGoal - f.Size) * Math.Min(by, Math.Abs(f.SizeGoal - f.Size));
                host.Size = f.Size;
            }

            var library = host.Owner as CursedLibrary;
            Entity near = host.GetNearestEntity(Room, null);
            if (f.Phase == 0)
            {
                if (near == null && enemy.HP >= enemy.MaxHP) return;
                if (!f.Pleaded)
                {
                    f.Pleaded = true;
                    if (library != null) library.Plead();
                    f.Wait = 400;
                }
                f.Wait -= dt;
                if (f.Wait > 0) return;
                f.Phase = 1;
                NextWave(host, f);
                return;
            }

            Aura(host, f, dt);
            f.ShootCool -= dt;
            if (f.ShootCool <= 0)
            {
                f.ShootCool += 200;
                double way = f.Angle - 8 * Math.Sign(f.Turn);
                if (f.Phase == 1) LibraryShots.Fire(host, Bolt, host.X, host.Y, way, time, afterMove: true);
                else
                {
                    f.Spiral += 10 * Math.Sign(f.Turn);
                    LibraryShots.Fire(host, Bolt, host.X, host.Y, f.Spiral, time, 4, 90, turning: true);
                }
            }

            if (f.Phase == 1)
            {
                f.Alive.RemoveAll(e => e.Owner == null);
                if (f.Alive.Count > 0) return;
                if (f.Wave < Wisps.Length) { NextWave(host, f); return; }
                if (f.Wave == Wisps.Length)
                {
                    f.Wave++;
                    LibraryShots.Flash(host, 0.5f, 4.0f, 0xFF8B0000);
                    f.Wait = 2240;
                    return;
                }
                f.Wait -= dt;
                if (f.Wait > 0) return;
                f.Phase = 2;
                f.Turn = 10;
                f.Spiral = f.Angle;
                f.StarCool = 0;
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                return;
            }

            f.SpinnerCool -= dt;
            if (f.SpinnerCool <= 0 && near != null)
            {
                f.SpinnerCool += 1016;
                LibraryShots.Fire(host, Spinner, host.X, host.Y, Math.Atan2(near.Y - host.Y, near.X - host.X) * 180 / Math.PI, time);
            }
            f.StarCool -= dt;
            if (f.StarCool <= 0)
            {
                f.StarCool += 8100;
                bool eight = f.Stars++ % 2 == 0;
                LibraryShots.Fire(host, Star, host.X, host.Y, 180, time, eight ? 8 : 5, eight ? 45 : 72);
            }
        }

        private void NextWave(Entity host, Fight f)
        {
            f.Wave++;
            LibraryShots.Flash(host, 2.0f, 1.0f, 0xFF8B0000);
            for (int i = 0; i < f.Wave; i++)
                f.Alive.Add(LibraryShots.Spawn(host, Wisps[i], host.X, host.Y));
            var me = host;
            host.Owner.Timers.Add(new WorldTimer(200, (w, t) => { if (me.Owner != null) LibraryShots.Condition(me, ConditionEffectIndex.Invulnerable, true); }));
            f.SizeGoal = 150 - 20 * f.Wave;
        }

        private void Aura(Entity host, Fight f, int dt)
        {
            f.AuraCool -= dt;
            f.HealCool -= dt;
            f.BombCool -= dt;
            bool curse = f.AuraCool <= 0, heal = f.HealCool <= 0, bomb = f.BombCool <= 0;
            if (curse) f.AuraCool += 1000;
            if (heal) f.HealCool += 1600;
            if (bomb) f.BombCool += 1000;
            if (!curse && !heal && !bomb) return;
            foreach (var p in host.Owner.Players.Values)
            {
                double d = Math.Sqrt((p.X - f.EX) * (p.X - f.EX) + (p.Y - f.EY) * (p.Y - f.EY));
                if (d <= Room)
                {
                    if (curse) p.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Curse, DurationMS = 2000 });
                    int max = p.Stats[0] + p.Boost[0];
                    if (heal && p.HP < max && p.CanBeHealed) { p.HP = Math.Min(max, p.HP + 50); p.UpdateCount++; }
                }
                else if (bomb && d <= 13)
                {
                    var at = new Position { X = p.X, Y = p.Y };
                    var me = host;
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw, TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y }, PosA = at, Color = new ARGB(0xFF8B0000), Duration = 1.0f
                    }, null);
                    host.Owner.Timers.Add(new WorldTimer(1000, (w, t) =>
                    {
                        if (me.Owner == null) return;
                        w.BroadcastPacket(new AOEPacket
                        {
                            Position = at, Radius = 1.5f, Damage = 0, Effects = ConditionEffectIndex.Sick, EffectDuration = 3,
                            OriginType = me.ObjectType, Color = 0x8B0000
                        }, null);
                        w.FoesAOE(at, 1.5f, q =>
                        {
                            var hit = q as Player;
                            if (hit != null) hit.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Sick, DurationMS = 3000 });
                        });
                    }));
                }
            }
        }
    }

    internal class WispGuard : Behavior
    {
        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            bool someone = host.GetNearestEntity(12, null) != null;
            bool shielded = host.HasConditionEffect(ConditionEffects.Invulnerable);
            if (someone == shielded) LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, !someone);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
