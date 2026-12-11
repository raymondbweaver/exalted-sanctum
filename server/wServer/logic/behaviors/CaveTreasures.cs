using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.logic.loot;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{

    internal class TrackRoll : Behavior
    {
        private const float Speed = 5f;
        private const int RestMs = 600, StyleMs = 200;
        private static readonly string[] Styles = { "SetAlt1", "SetAlt2", "SetAlt3", "" };
        private static readonly HashSet<string> Vertical = new HashSet<string> { "Track V Path", "Track N End", "Track S End" };
        private static readonly HashSet<string> Horizontal = new HashSet<string> { "Track H Path", "Track E End", "Track W End" };

        private sealed class Roll
        {
            public bool Ready, Across;
            public float Lo, Hi, Line;
            public int Dir, Rest, Style, StyleClock;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Roll();
        }

        private static string Ground(Entity host, int x, int y)
        {
            var map = host.Owner.Map;
            if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) return null;
            string id;
            return host.Manager.GameData.TileTypeToId.TryGetValue(map[x, y].TileId, out id) ? id : null;
        }

        private static void Lay(Entity host, Roll r)
        {
            int x = (int) host.X, y = (int) host.Y;
            string here = Ground(host, x, y);
            r.Across = here != null && Horizontal.Contains(here);
            var kinds = r.Across ? Horizontal : Vertical;
            int lo = r.Across ? x : y, hi = lo;
            while (kinds.Contains(Ground(host, r.Across ? lo - 1 : x, r.Across ? y : lo - 1) ?? "")) lo--;
            while (kinds.Contains(Ground(host, r.Across ? hi + 1 : x, r.Across ? y : hi + 1) ?? "")) hi++;
            r.Lo = lo + 0.5f;
            r.Hi = hi + 0.5f;
            r.Line = r.Across ? host.Y : host.X;
            float at = r.Across ? host.X : host.Y;
            r.Dir = r.Hi - at >= at - r.Lo ? 1 : -1;
            r.Ready = true;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Roll ?? new Roll();
            state = r;
            if (!r.Ready) Lay(host, r);
            if (r.Hi <= r.Lo) return;
            if (r.Rest > 0)
            {
                r.Rest -= time.thisTickTimes;
                return;
            }
            float at = r.Across ? host.X : host.Y;
            at += r.Dir * Speed * time.thisTickTimes / 1000f;
            if (at >= r.Hi || at <= r.Lo)
            {
                at = r.Dir > 0 ? r.Hi : r.Lo;
                r.Dir = -r.Dir;
                r.Rest = RestMs;
            }
            if (r.Across) host.Move(at, r.Line);
            else host.Move(r.Line, at);
            host.UpdateCount++;
            r.StyleClock -= time.thisTickTimes;
            if (r.StyleClock <= 0)
            {
                r.StyleClock += StyleMs;
                host.SetPresentationStyle(Styles[r.Style], time);
                r.Style = (r.Style + 1) % Styles.Length;
            }
        }
    }

    internal class BoulderRoll : Behavior
    {
        private const float Speed = 7.8f;
        private const int StyleMs = 200, MaxMs = 10000;
        private static readonly string[] Styles = { "SetAlt3", "SetAlt2", "SetAlt1", "" };

        private sealed class Roll
        {
            public int Age, Style, StyleClock = StyleMs;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Roll();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var r = state as Roll ?? new Roll();
            state = r;
            r.Age += time.thisTickTimes;
            float y = host.Y + Speed * time.thisTickTimes / 1000f;
            var map = host.Owner.Map;
            int tx = (int) host.X, ty = (int) y;
            string ground = null;
            if (ty < map.Height) host.Manager.GameData.TileTypeToId.TryGetValue(map[tx, ty].TileId, out ground);
            if (r.Age > MaxMs || ground == null || ground == "Tunnel Hole M" || ground == "Black" || map[tx, ty].ObjType != 0 && Blocks(host, map[tx, ty].ObjType))
            {
                host.Owner.LeaveWorld(host);
                return;
            }
            host.Move(host.X, y);
            host.UpdateCount++;
            r.StyleClock -= time.thisTickTimes;
            if (r.StyleClock <= 0)
            {
                r.StyleClock += StyleMs;
                host.SetPresentationStyle(Styles[r.Style], time);
                r.Style = (r.Style + 1) % Styles.Length;
            }
        }

        private static bool Blocks(Entity host, ushort type)
        {
            ObjectDesc desc;
            return host.Manager.GameData.ObjectDescs.TryGetValue(type, out desc) && (desc.OccupySquare || desc.FullOccupy || desc.Class == "Wall");
        }
    }

    internal class FlameCycle : Behavior
    {
        private const double Wake = 10;
        private const int FrameMs = 200, Frames = 5;
        private readonly int periodMs;

        public FlameCycle(int periodMs)
        {
            this.periodMs = periodMs;
        }

        private sealed class Cycle
        {
            public bool Lit;
            public int Clock, Frame = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Cycle();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var c = state as Cycle ?? new Cycle();
            state = c;
            if (!c.Lit)
            {
                if (host.GetNearestEntity(Wake, null) == null) return;
                c.Lit = true;
                c.Clock = 0;
            }
            else c.Clock += time.thisTickTimes;
            int frame = (c.Clock % periodMs) / FrameMs;
            if (frame > Frames) frame = Frames;
            if (frame == c.Frame) return;
            c.Frame = frame;
            host.SetPresentationStyle(frame < Frames ? "SetAlt" + (frame + 1) : "", time);
            if (frame < Frames) LibraryShots.Fire(host, 0, host.X, host.Y, 0, time);
        }
    }

    internal class MimicGuard : Behavior
    {
        private const double Reach = 10;
        private const int CoinId = 0;

        private sealed class Guard
        {
            public int Ms;
            public bool Open;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Guard();
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var g = state as Guard;
            if (g == null) return;
            g.Ms += time.thisTickTimes;
            if (g.Ms < LogicTicker.ExaltTickMs) return;
            if (g.Open)
            {
                g.Open = false;
                g.Ms = 0;
                LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                return;
            }
            Entity player = host.GetNearestEntity(Reach, null);
            if (player == null || host.HasConditionEffect(ConditionEffects.Stunned)) return;
            g.Open = true;
            g.Ms = 0;
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
            LibraryShots.Fire(host, CoinId, host.X, host.Y, Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI, time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
        }
    }

    internal class RobberVanish : Behavior
    {
        private const double Below = 0.75;
        private const int StepMs = 200, HiddenMs = 3000;

        private sealed class Fade
        {
            public bool Done;
            public int Clock = -1;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fade();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fade ?? new Fade();
            state = f;
            var enemy = host as Enemy;
            if (enemy == null || f.Done) return;
            if (f.Clock < 0)
            {
                if (enemy.HP >= enemy.MaxHP * Below) return;
                f.Clock = 0;
                var player = host.GetNearestEntity(10, null);
                double aim = player != null ? Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI : 90;
                LibraryShots.Fire(host, 0, host.X, host.Y, aim + 180, time, 9, 40);
                LibraryShots.Fire(host, 0, host.X, host.Y, aim, time);
                host.SetPresentationStyle("SetAlt1", time);
                return;
            }
            int before = f.Clock;
            f.Clock += time.thisTickTimes;
            for (int step = 2; step <= 6; step++)
                if (before < (step - 1) * StepMs && f.Clock >= (step - 1) * StepMs)
                {
                    host.SetPresentationStyle("SetAlt" + step, time);
                    if (step == 6) LibraryShots.Condition(host, ConditionEffectIndex.Invisible, true);
                }
            if (f.Clock >= 5 * StepMs + HiddenMs)
            {
                LibraryShots.Condition(host, ConditionEffectIndex.Invisible, false);
                host.SetPresentationStyle("", time);
                f.Done = true;
            }
        }
    }

    internal class HealRobbers : Behavior
    {
        private const double Range = 7.2;
        private const int Amount = 300, CoolMs = 2000;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = CoolMs;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (state is int ? (int) state : CoolMs) - time.thisTickTimes;
            state = cool;
            if (cool > 0) return;
            ushort robber = host.Manager.GameData.IdToObjectType["Treasure Robber"];
            var target = host.GetNearestEntities(Range, robber).OfType<Enemy>().Where(e => e.HP < e.MaxHP).OrderBy(e => e.HP).FirstOrDefault();
            if (target == null) { state = 200; return; }
            state = CoolMs;
            target.HP = Math.Min(target.MaxHP, target.HP + Amount);
            target.UpdateCount++;
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Trail, TargetId = target.Id, PosA = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xffffffff)
            }, null);
            host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = target.Id, Color = new ARGB(0xffffffff) }, null);
        }
    }

    internal class ThiefDrops : Behavior
    {
        private const int CoolMs = 1600;

        private sealed class Drops
        {
            public int Hits = -1, Cool;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Drops();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var d = state as Drops ?? new Drops();
            state = d;
            var enemy = host as Enemy;
            if (enemy == null) return;
            if (d.Hits < 0) d.Hits = enemy.HitsTaken;
            d.Cool -= time.thisTickTimes;
            if (enemy.HitsTaken == d.Hits || d.Cool > 0) return;
            d.Hits = enemy.HitsTaken;
            d.Cool = CoolMs;
            LibraryShots.Spawn(host, "Treasure Dropper", host.X, host.Y);
        }
    }

    internal class EffigyFight : Behavior
    {
        private const int TossMs = 1600, Fireball = 2, BombDamage = 70;
        private const double Restore = 0.80, Phase2 = 0.60;
        private const string Planet = "Gold Planet", Defender = "Treasure Oryx Defender";
        private static readonly string[] Taunts =
        {
            "You destroy my guardians in my house? Blasphemy!", "No! I'm weakened!", "My protectors!", "What have you done?",
            "My protectors are no more!", "You mongrels are ruining my beautiful treasure!", "You won't leave with your pilfered loot!"
        };
        private static readonly double[][] BombKinds = { new[] { 3.0, 0, 1 }, new[] { 3.0, 45, 1 }, new[] { 6.0, 0, 3 }, new[] { 6.0, 45, 3 } };

        private enum Stage { Asleep, Guarded, Open, Phase2 }

        private sealed class Fight
        {
            public Stage Stage;
            public int Round;
            public int Clock;
            public int SizeTarget = 225;
            public int SizeClock;
            public int Hits = -1;
            public bool Restoring;
            public int Blink;
            public int Part, PartClock, Bombs, BombWait;
            public int Angle = 270, Sweep = -10, Shot;
            public int Heals;
            public readonly List<Tuple<int, float, float, float>> Landing = new List<Tuple<int, float, float, float>>();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new Fight();
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner == null) return;
                foreach (var p in Of(host, Planet)) host.Owner.LeaveWorld(p);
                LibraryShots.Spawn(host, "Realm Portal", host.X, host.Y - 2);
            };
        }

        private static IEnumerable<Enemy> Of(Entity host, string kind)
        {
            ushort type = host.Manager.GameData.IdToObjectType[kind];
            return host.Owner.Enemies.Values.Where(en => en.ObjectType == type && en.Dist(host) < 30).ToList();
        }

        private static void Say(Entity host, string text)
        {
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        private static void Throw(Entity host, float x, float y, uint colour)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(colour), TargetId = host.Id, PosB = new Position { X = host.X, Y = host.Y }, PosA = new Position { X = x, Y = y },
                Duration = TossMs / 1000f
            }, null);
        }

        private static void Toss(Entity host, string kind, int count, double range)
        {
            for (int i = 0; i < count; i++)
            {
                double a = i * 2 * Math.PI / count;
                float x = host.X + (float) (range * Math.Cos(a)), y = host.Y + (float) (range * Math.Sin(a));
                Throw(host, x, y, 0xffffc600);
                host.Owner.Timers.Add(new WorldTimer(TossMs, (w, t) =>
                {
                    if (host.Owner == null) return;
                    LibraryShots.Spawn(host, kind, x, y);
                }));
            }
        }

        private static void Guard(Entity host, Fight f, RealmTime time, bool planets)
        {
            f.Stage = Stage.Guarded;
            f.Clock = 0;
            f.Restoring = false;
            f.Round++;
            f.SizeTarget = f.Round == 1 ? 180 : 160;
            if (f.Round == 1) host.Size = 200;
            host.UpdateCount++;
            if (planets) Toss(host, Planet, 8, 7);
            Toss(host, Defender, 4, 3);
            host.SetPresentationStyle("", time);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var f = state as Fight ?? new Fight();
            state = f;
            var me = host as Enemy;
            if (me == null || host.Owner == null) return;
            int dt = time.thisTickTimes;
            int before = f.Clock;
            f.Clock += dt;

            f.SizeClock -= dt;
            if (f.SizeClock <= 0)
            {
                f.SizeClock += 200;
                if (host.Size > f.SizeTarget && f.Stage != Stage.Asleep) { host.Size--; host.UpdateCount++; }
            }
            if (f.Blink > 0)
            {
                int was = f.Blink;
                f.Blink -= dt;
                if (was / 200 != Math.Max(0, f.Blink) / 200) host.SetPresentationStyle((Math.Max(0, f.Blink) / 200) % 2 == 1 ? "SetAlt2" : "", time);
            }

            switch (f.Stage)
            {
                case Stage.Asleep:
                    if (f.Hits < 0) f.Hits = me.HitsTaken;
                    if (me.HitsTaken == f.Hits) return;
                    Guard(host, f, time, true);
                    return;

                case Stage.Guarded:
                    if (before < 200 && f.Clock >= 200) LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                    if (f.Clock < TossMs + 400 || Of(host, Defender).Any()) return;
                    f.Stage = Stage.Open;
                    f.Clock = 0;
                    LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                    f.Blink = 800;
                    if (Random.NextDouble() < 5 / 6.0) Say(host, Taunts[Random.Next(Taunts.Length)]);
                    return;

                case Stage.Open:
                    if (before < 900 && f.Clock >= 900 && !f.Restoring) host.SetPresentationStyle("SetAlt1", time);
                    double share = me.HP / (double) me.MaxHP;
                    if (f.Restoring)
                    {
                        if (f.Clock >= 600) Guard(host, f, time, false);
                        return;
                    }
                    if (share < Phase2 && f.Clock >= 800)
                    {
                        f.Stage = Stage.Phase2;
                        f.Clock = 0;
                        f.Blink = 800;
                        LibraryShots.Flash(host, 0.1f, 10, 0xff0000ff);
                        foreach (var p in Of(host, Planet)) Near(p, time);
                        return;
                    }
                    if (share < Restore && f.Round == 1 && f.Clock >= 800)
                    {
                        f.Restoring = true;
                        f.Clock = 0;
                        f.Blink = 800;
                    }
                    return;

                case Stage.Phase2:
                    f.Restoring = false;
                    if (before < 900 && f.Clock >= 900) host.SetPresentationStyle("SetAlt1", time);
                    Bombs(host, f, dt);
                    PhaseTwo(host, me, f, time, dt);
                    return;
            }
        }

        private static void Near(Entity planet, RealmTime time)
        {
            State root = planet.Manager.Behaviors.Definitions[planet.ObjectType].Item1;
            State near = Find(root, "Near");
            if (near == null || planet.CurrentState == null || planet.CurrentState.Is(near)) return;
            planet.ExitState(time);
            planet.SwitchTo(near);
        }

        private static State Find(State state, string name)
        {
            if (state.Name == name) return state;
            foreach (State s in state.States)
            {
                State found = Find(s, name);
                if (found != null) return found;
            }
            return null;
        }

        private static void Bombs(Entity host, Fight f, int dt)
        {
            for (int i = f.Landing.Count - 1; i >= 0; i--)
            {
                var b = f.Landing[i];
                int left = b.Item1 - dt;
                if (left > 0) { f.Landing[i] = Tuple.Create(left, b.Item2, b.Item3, b.Item4); continue; }
                f.Landing.RemoveAt(i);
                var at = new Position { X = b.Item2, Y = b.Item3 };
                float radius = b.Item4;
                host.Owner.BroadcastPacket(new AOEPacket { Position = at, Radius = radius, Damage = BombDamage, OriginType = host.ObjectType }, null);
                host.Owner.FoesAOE(at, radius, p => p.Damage(BombDamage, host as Character, false));
            }
        }

        private void PhaseTwo(Entity host, Enemy me, Fight f, RealmTime time, int dt)
        {
            int was = f.PartClock;
            f.PartClock += dt;
            switch (f.Part)
            {
                case 0:
                    f.BombWait -= dt;
                    if (f.BombWait <= 0 && f.PartClock < 8000)
                    {
                        f.BombWait += f.Bombs % 2 == 0 ? 1000 : 600;
                        double[] kind = BombKinds[(f.Bombs / 2) % BombKinds.Length];
                        f.Bombs++;
                        Throw(host, host.X, host.Y, 0xffff0000);
                        f.Landing.Add(Tuple.Create(TossMs, host.X, host.Y, 0.5f));
                        for (int i = 0; i < 4; i++)
                        {
                            double a = (kind[1] + 90 * i) * Math.PI / 180;
                            float x = host.X + (float) (kind[0] * Math.Cos(a)), y = host.Y + (float) (kind[0] * Math.Sin(a));
                            Throw(host, x, y, 0xffff0000);
                            f.Landing.Add(Tuple.Create(TossMs, x, y, (float) kind[2]));
                        }
                    }
                    if (f.PartClock >= 8000) Next(host, f, time);
                    return;
                case 1:
                    if (was / 200 != f.PartClock / 200)
                    {
                        LibraryShots.Fire(host, Fireball, host.X, host.Y, f.Angle + 135, time, 4, 90, turning: true);
                        f.Shot++;
                        int next = f.Angle + f.Sweep;
                        if (next < 180 || next > 270)
                        {
                            f.Sweep = -f.Sweep;
                            LibraryShots.Fire(host, Fireball, host.X, host.Y, 270 + 157.5, time, 8, 45);
                            next = f.Angle + f.Sweep;
                        }
                        f.Angle = next;
                    }
                    if (f.PartClock >= 7200) Next(host, f, time);
                    return;
                default:
                    if (was == 0) LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, true);
                    if (was / 1000 != f.PartClock / 1000 && f.PartClock <= 3000)
                    {
                        me.HP = Math.Min(me.MaxHP, me.HP + 200);
                        me.UpdateCount++;
                        host.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Trail, TargetId = host.Id, PosA = new Position { X = host.X, Y = host.Y }, Color = new ARGB(0xffffffff)
                        }, null);
                        host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = host.Id, Color = new ARGB(0xffffffff) }, null);
                        f.Heals++;
                    }
                    if (f.PartClock >= 3000)
                    {
                        LibraryShots.Condition(host, ConditionEffectIndex.Invulnerable, false);
                        Next(host, f, time);
                    }
                    return;
            }
        }

        private static void Next(Entity host, Fight f, RealmTime time)
        {
            f.Part = (f.Part + 1) % 3;
            f.PartClock = 0;
            f.BombWait = 0;
            f.Angle = 270;
            f.Sweep = -10;
            if (f.Part != 1) LibraryShots.Flash(host, 0.1f, 10, 0xff0000ff);
        }

        internal static string StageOf(Entity host)
        {
            var behaviours = host.Manager.Behaviors.Definitions[host.ObjectType].Item1;
            object st;
            foreach (var b in behaviours.Behaviors)
                if (b is EffigyFight && host.StateStorage.TryGetValue(b, out st) && st is Fight)
                {
                    var f = (Fight) st;
                    return f.Stage.ToString().ToLower() + " " + f.Round + (f.Stage == Stage.Phase2 ? " part " + f.Part + " heals " + f.Heals + " bombs " + f.Bombs + " shots " + f.Shot : "");
                }
            return "?";
        }
    }

    internal class PortalDrop : ILootDef
    {
        private readonly string portal;
        private readonly double probability;
        [ThreadStatic] private static Enemy lastRolled;

        public PortalDrop(string portal, double probability)
        {
            this.portal = portal;
            this.probability = probability;
        }

        public void Populate(RealmManager manager, Enemy enemy, Tuple<Player, int> playerDat, Random rand, IList<LootDef> lootDefs)
        {
            if (enemy == null || playerDat != null || enemy == lastRolled || enemy.Owner == null) return;
            lastRolled = enemy;
            double p = probability;
            if (rand.NextDouble() >= p) return;
            var entity = Entity.Resolve(manager, portal);
            if (entity == null) return;
            entity.Move(enemy.X, enemy.Y);
            var door = entity as Portal;
            if (door != null && door.Descriptor.DungeonName != null) door.Open(door.Descriptor.TimeoutTime * 1000);
            enemy.Owner.EnterWorld(entity);
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
