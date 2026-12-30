using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.logic.behaviors;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{
    partial class PluginFight
    {
        private const int MaxBeside = 100, MaxEnemies = 1000;

        private PluginSum.Values Now(int round)
        {
            return new PluginSum.Values { Round = round, Players = InRoom().Count(), Hp = Foe.Share(host), Dice = Behavior.Random };
        }

        private IEnumerable<int> Run(BossDef.Step[] steps, int round)
        {
            foreach (var s in steps)
            {
                if (s.Has("needs") && !unused.Remove(s.Text("needs")))
                {
                    if (PluginBossKinds.Steps[s.Name].TakesTime) yield return 0;
                    continue;
                }
                var v = Now(round);
                switch (s.Name)
                {
                    case "wait": yield return s.Whole("ms", v); break;
                    case "repeat":
                        int times = s.Has("times") ? s.Whole("times", v) : -1;
                        for (int i = 0; times < 0 || i < times; i++)
                            foreach (int ms in Run(s.Steps, i)) yield return ms;
                        break;
                    case "beside":
                        world.PluginPeaks.Used(PluginPeaks.Beside, beside + 1, MaxBeside);
                        if (beside >= MaxBeside) { world.PluginPeaks.Dropped(PluginPeaks.Beside, MaxBeside, "boss " + def.Name); TooMany("runs more than " + MaxBeside + " things beside each other"); break; }
                        beside++;
                        script.Run(Beside(s.Steps, round));
                        break;
                    case "sweep": foreach (int ms in Sweep(s, v)) yield return ms; break;
                    case "warn": foreach (int ms in Warn(s, v, round)) yield return ms; break;
                    case "move": foreach (int ms in Move(s, v)) yield return ms; break;
                    case "dash": foreach (int ms in Dash(s, v)) yield return ms; break;
                    default: if (Do(s, v)) Mark(s); break;
                }
            }
        }

        private IEnumerable<int> Beside(BossDef.Step[] steps, int round)
        {
            foreach (int ms in Run(steps, round)) yield return ms;
            beside--;
        }

        private void TooMany(string what)
        {
            if (saidTooMany) return;
            saidTooMany = true;
            log.WarnFormat("Plugin boss {0}, phase \"{1}\": it {2}; the rest is left out", def.Name, phase.Name, what);
        }

        private bool Do(BossDef.Step s, PluginSum.Values v)
        {
            switch (s.Name)
            {
                case "shoot": return Shoot(s, v);
                case "capture": Capture(s, v); break;
                case "pick": return Pick(s, v);
                case "hurt": return Hurt(s, v);
                case "ring":
                    int n = s.Whole("count", v);
                    var flights = new List<bool>();
                    foreach (var at in Spots(s.At("from"), v).ToList())
                        foreach (double aim in s.Has("aim") ? Aims(s, at, v) : NoAim)
                            flights.Add(Volley(s, at, aim + s.Num("turn", v) + 180 - 180.0 / n, n, 360.0 / n, true));
                    return Flew(s, flights);
                case "spawn": Spawn(s, v); break;
                case "condition":
                    var effect = s.Condition("effect");
                    if (s.Flag("on")) worn.Add(effect); else worn.Remove(effect);
                    host.ForceConditionEffect(effect, s.Flag("on"));
                    break;
                case "say":
                    var lines = s.Raw("text");
                    Fx.Say(host, (string)lines[Behavior.Random.Next(lines.Count())]);
                    break;
                case "flash": Fx.Flash(host, s.Plain("period"), s.Int("repeats"), s.Colour("color") | 0xff000000); break;
                case "tint":
                    script.Tint(s.Int("percent"), s.Colour("color") & 0xffffff, s.Int("ms") / 1000f);
                    tintEnds = script.Time.tickTimes + s.Int("ms");
                    break;
                case "sound": Fx.Sound(host, s.Int("id")); break;
                case "look": SetLook(s.Int("index")); break;
                case "tiles": Rules?.ChangeTiles(s.Text("name"), s.Text("to")); break;
                case "set":
                case "add": Rules?.ChangeVar((string)s.Raw("pair")[0], (int)s.Raw("pair")[1], s.Name == "add"); break;
                default: throw new InvalidOperationException("no maker for the step " + s.Name);
            }
            return false;
        }

        private bool Seen(Player p) { return p.IsVisibleToEnemy(); }

        private IEnumerable<Position> Spots(BossDef.Spot at, PluginSum.Values v)
        {
            var from = new List<Position>();
            switch (at.From)
            {
                case "self": from.Add(Fx.Spot(host.X, host.Y)); break;
                case "home": from.Add(Fx.Spot(homeX, homeY)); break;
                case "saved":
                    foreach (var p in SavedSpots(at, v)) yield return p;
                    yield break;
                default:
                    var players = InRoom().Where(Seen).ToList();
                    if (at.From == "nearestPlayer") players = players.OrderBy(p => host.Dist(p)).Take(1).ToList();
                    else if (at.From == "everyPlayer") Mix(players);
                    else if (at.From == "randomPlayer" && players.Count > 0) players = new List<Player> { players[Behavior.Random.Next(players.Count)] };
                    from.AddRange(players.Select(p => Fx.Spot(p.X, p.Y)));
                    break;
            }
            foreach (var f in from)
            {
                double angle = at.Off.Num("angle", v), far = at.Off.Num("distance", v);
                yield return Fx.Spot(f.X + far * Shots.Cos(angle), f.Y + far * Shots.Sin(angle));
            }
        }

        private static void Mix(List<Player> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = Behavior.Random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        private bool HasGround(Position p)
        {
            return p.X >= 0 && p.Y >= 0 && p.X < world.Map.Width && p.Y < world.Map.Height && world.Map[(int)p.X, (int)p.Y].TileId != 0xff;
        }

        private bool Volley(BossDef.Step s, Position at, double centre, int count, double gap, bool turning)
        {
            return PluginShots.At(host, script.Time, s.Int("shot"), at.X, at.Y, centre, count, gap, turning);
        }

        private double Aim(Position from, double range)
        {
            var p = InRoom().Where(Seen).OrderBy(q => MathsUtils.Dist(q.X, q.Y, from.X, from.Y)).FirstOrDefault();
            return p == null || MathsUtils.Dist(p.X, p.Y, from.X, from.Y) > range ? double.NaN : Shots.Angle(from, p);
        }

        private bool Shoot(BossDef.Step s, PluginSum.Values v)
        {
            var flights = new List<bool>();
            foreach (var at in Spots(s.At("from"), v).ToList())
                foreach (double angle in s.Has("aim") ? Aims(s, at, v) : new[] { s.Has("angle") ? s.Num("angle", v) : Aim(at, s.Num("range", v)) })
                    flights.Add(!double.IsNaN(angle) && Volley(s, at, angle + s.Num("offset", v), s.Whole("count", v), s.Num("gap", v), false));
            return Flew(s, flights);
        }

        private IEnumerable<int> Sweep(BossDef.Step s, PluginSum.Values v)
        {
            int ms = s.Whole("ms", v), every = Math.Min(ms, s.Whole("every", v)), beats = ms / every, count = s.Whole("count", v);
            double start = s.Num("start", v), end = s.Num("end", v), gap = s.Num("gap", v), aim = 0;
            if (s.Flag("aimed"))
            {
                aim = Aim(Fx.Spot(host.X, host.Y), 40);
                if (double.IsNaN(aim)) { yield return ms; yield break; }
            }
            if (s.Has("aim"))
            {
                aim = Aims(s, Fx.Spot(host.X, host.Y), v).DefaultIfEmpty(double.NaN).First();
                if (double.IsNaN(aim)) { yield return ms; yield break; }
            }
            bool all = true;
            for (int i = 0; i <= beats; i++)
            {
                bool flew = false;
                foreach (var at in Spots(s.At("from"), v)) flew |= Volley(s, at, aim + start + (end - start) * i / beats, count, gap, true);
                all &= flew;
                if (i == beats && all) Mark(s);
                if (i < beats) yield return every;
            }
            yield return ms - beats * every;
        }

        private IEnumerable<int> Warn(BossDef.Step s, PluginSum.Values v, int round)
        {
            int ms = s.Whole("ms", v);
            if (host.HasConditionEffect(ConditionEffects.Stunned)) { yield return ms; yield break; }
            double radius = s.Num("radius", v);
            var circle = new PluginEffect(PluginEffectRules.Find(PluginEffectRules.Circle)) { Ms = ms };
            circle["radius"] = (float)radius;
            var spots = new List<Position>();
            var mine = new List<int>();
            foreach (var at in Spots(s.At("at"), v).Where(HasGround))
            {
                int id = world.PluginEffects.Show(circle, EffectPlace.At(at.X, at.Y), owner: host, room: 0);
                if (id == 0) continue;
                spots.Add(at);
                mine.Add(id);
            }
            if (s.Has("throw"))
            {
                var lob = new PluginEffect(PluginEffectRules.Find(PluginEffectRules.Throw)) { Ms = ms };
                lob["color"] = s.Colour("throw") & 0xFFFFFF;
                foreach (var at in spots)
                    if (ms > lob.Kind.MaxMs || world.PluginEffects.Show(lob, EffectPlace.At(host.X, host.Y), EffectPlace.At(at.X, at.Y), host, room: 0) == 0)
                        Fx.Throw(host, at, ms / 1000f, s.Colour("throw") | 0xff000000);
            }
            warnings.AddRange(mine);
            WorldTimer timer = null;
            bool landed = false;
            Action land = () =>
            {
                if (landed) return;
                landed = true;
                timer.Cancel();
                blasts.Remove(timer);
                warnings.RemoveAll(mine.Contains);
                if (s.Then != null) Land(s, spots, radius, Now(round));
                if (spots.Count == 0) return;
                Mark(s);
                if (s.Has("name")) Rules?.Warned(host, s.Text("name"), spots);
            };
            timer = new WorldTimer(ms, (w, t) => land());
            blasts.Add(timer);
            world.Timers.Add(timer);
            yield return ms;
            land();
        }

        private void Land(BossDef.Step s, List<Position> spots, double radius, PluginSum.Values v)
        {
            var blow = s.Then;
            bool ails = blow.Has("effect");
            foreach (var at in spots)
                Fx.Blast(host, at, (float)radius, blow.Whole("damage", v), ails ? blow.Condition("effect") : ConditionEffectIndex.Nothing, ails ? blow.Int("effectMs") : 0,
                    (int)blow.Colour("color"), blow.Flag("armorPiercing"));
        }

        private IEnumerable<int> Move(BossDef.Step s, PluginSum.Values v)
        {
            var to = Spots(s.At("to"), v).Take(1).ToList();
            double speed = s.Num("speed", v);
            if (to.Count == 0 || !HasGround(to[0])) { yield return 0; yield break; }
            moving++;
            for (bool there = false; !there;)
            {
                if (!host.HasConditionEffect(ConditionEffects.Paralyzed)) there = Steps.To(host, to[0].X, to[0].Y, speed, script.Time.thisTickTimes);
                yield return 0;
            }
            moving--;
            Mark(s);
        }

        private void Spawn(BossDef.Step s, PluginSum.Values v)
        {
            string child = s.Text("child");
            int living = Living(child), count = s.Whole("count", v);
            foreach (var at in Spots(s.At("at"), v))
                for (int i = 0; i < count; i++)
                {
                    if (living++ >= s.Int("most")) return;
                    world.PluginPeaks.Used(PluginPeaks.Enemies, world.Enemies.Count + 1, MaxEnemies);
                    if (world.Enemies.Count >= MaxEnemies) { world.PluginPeaks.Dropped(PluginPeaks.Enemies, MaxEnemies, "boss " + def.Name + " spawns \"" + child + "\""); TooMany("brings more than the " + MaxEnemies + " enemies a world may have"); return; }
                    double angle = Behavior.Random.NextDouble() * 360, far = s.Num("spread", v) * Math.Sqrt(Behavior.Random.NextDouble());
                    var spot = Fx.Spot(at.X + far * Shots.Cos(angle), at.Y + far * Shots.Sin(angle));
                    if (!HasGround(spot) || !world.MoveMap.Walkable((int)spot.X, (int)spot.Y)) spot = Fx.Spot(host.X, host.Y);
                    var e = Bring.In(world, child, spot.X, spot.Y) as Enemy;
                    if (e == null) return;
                    behaviors.Spawn.Adopt(host, e);
                    brought.Add(new Brought { Enemy = e, Hits = e.DamageCounter, Credit = s.Flag("credit"), WithPhase = s.Flag("withPhase"), Begun = begun });
                }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
