using System;
using System.Collections.Generic;
using System.Linq;
using db;
using log4net;
using Newtonsoft.Json.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.plugins
{
    internal sealed class BossDef
    {
        internal sealed class Phase
        {
            public string Name;
            public double? HoldHpAt;
            public bool Shield;
            public Test[] Until;
            public string[] Next;
            public Behavior Walk;
            public Step[] Run;
        }

        internal sealed class Test
        {
            public readonly double? HpBelow;
            public readonly int? Ms;
            public readonly bool Done;
            public readonly string Gone, Var;
            public readonly PluginCompare Compare;
            public readonly string Killed, Marked;
            public readonly int Kills, Times, After;
            public readonly string[] Order;

            public Test(JToken o)
            {
                HpBelow = (double?)o["hpBelow"];
                Ms = (int?)o["ms"];
                Done = o["done"] != null;
                Gone = (string)o["gone"];
                Killed = (string)o["killed"];
                Kills = (int?)o["kills"] ?? 1;
                Marked = (string)o["marked"];
                Times = (int?)o["times"] ?? 1;
                After = (int?)o["after"] ?? 0;
                Order = o["order"]?.Select(m => (string)m).ToArray();
                var v = o["var"];
                if (v == null) return;
                Var = (string)v["name"];
                Compare = new PluginCompare { Is = (int?)v["is"], Not = (int?)v["not"], AtLeast = (int?)v["atLeast"], AtMost = (int?)v["atMost"] };
            }
        }

        internal sealed class Step
        {
            public string Name;
            private readonly JObject o;
            private readonly Dictionary<string, PluginSum> sums = new Dictionary<string, PluginSum>();
            private readonly Dictionary<string, Spot> spots = new Dictionary<string, Spot>();
            public readonly Step[] Steps;
            public readonly ExaltedSanctum.Protocol.PluginEffect Effect;
            public readonly Step Then;

            public Step(JObject o, PluginParam[] ps)
            {
                this.o = o;
                Name = (string)o["step"];
                foreach (var p in ps.Where(p => o[p.Name] != null))
                    switch (p.Type)
                    {
                        case PluginParamType.Sum: case PluginParamType.WholeSum: case PluginParamType.Angle: sums[p.Name] = SumOf(o[p.Name], p); break;
                        case PluginParamType.At: case PluginParamType.SavedAt: spots[p.Name] = new Spot((JObject)o[p.Name]); break;
                        case PluginParamType.Effect: Effect = PluginEffectReader.FromChecked((JObject)o[p.Name]); break;
                        case PluginParamType.Steps: Steps = All(o[p.Name]); break;
                        case PluginParamType.Blow: Then = new Step((JObject)o[p.Name], PluginBossKinds.Blow); break;
                    }
            }

            internal static Step[] All(JToken list) { return list.Select(s => new Step((JObject)s, PluginBossKinds.Steps[(string)s["step"]].Params)).ToArray(); }

            private static PluginSum SumOf(JToken t, PluginParam p)
            {
                string why;
                var sum = t.Type == JTokenType.String ? PluginSum.Parse((string)t, out why) : PluginSum.Of((double)t);
                sum.Within = p;
                return sum;
            }

            public bool Has(string name) { return o[name] != null; }
            public double Num(string name, PluginSum.Values v) { return sums[name].In(v); }
            public int Whole(string name, PluginSum.Values v) { return (int)sums[name].In(v); }
            public double Or(string name, PluginSum.Values v) { return Has(name) ? Num(name, v) : 0; }
            public bool On(string name) { return Has(name) && Flag(name); }
            public int Int(string name) { return (int)o[name]; }
            public double Plain(string name) { return (double)o[name]; }
            public bool Flag(string name) { return (bool)o[name]; }
            public string Text(string name) { return (string)o[name]; }
            public uint Colour(string name) { return (uint)o[name]; }
            public JToken Raw(string name) { return o[name]; }
            public Spot At(string name) { return spots[name]; }
            public ConditionEffectIndex Condition(string name) { return (ConditionEffectIndex)Enum.Parse(typeof (ConditionEffectIndex), Text(name)); }
        }

        internal sealed class Spot
        {
            public readonly string From, Saved;
            public readonly Step Off;
            public Spot(JObject o) { From = (string)o["from"]; Saved = (string)o["saved"]; Off = new Step(o, Saved == null ? PluginBossKinds.Spot : PluginBossKinds.SavedSpot); }
        }

        public string Name;
        public double WakeAt, Room;
        public int WipeMs;
        public string Area;
        public double? HpPerPlayer;
        public bool Pause;
        public Phase[] Phases;

        public BossDef(PluginEnemy boss)
        {
            var o = boss.Root;
            Name = boss.Name;
            WakeAt = (double)o["wakeAt"];
            Room = (double)o["room"];
            WipeMs = (int)o["wipeMs"];
            Area = (string)o["area"];
            HpPerPlayer = Area == null ? null : (double?)o["hpPerPlayer"];
            Pause = (string)o["empty"] == "pause";
            Phases = o["phases"].Select(p => MakePhase((JObject)p)).ToArray();
        }

        private static Phase MakePhase(JObject o)
        {
            var p = new Phase { Name = (string)o["name"], HoldHpAt = (double?)o["holdHpAt"], Shield = (bool?)o["shield"] ?? false, Run = Step.All(o["run"]), Walk = PluginEnemies.Walk(o) };
            var until = o["until"];
            if (until == null) return p;
            p.Until = (until["all"] ?? new JArray(until)).Select(t => new Test(t)).ToArray();
            p.Next = o["next"].Select(n => (string)n).ToArray();
            return p;
        }
    }

    internal sealed class PluginBoss : Behavior
    {
        private readonly BossDef def;
        public PluginBoss(BossDef def) { this.def = def; }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => (e.Host as Enemy)?.Fight?.Won();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy != null && enemy.Fight == null) enemy.Fight = new PluginFight(def, enemy);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { (host as Enemy)?.Fight?.Tick(time); }
    }

    internal static class PluginBosses
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginBosses));

        internal static void Add(BehaviorDb db)
        {
            var dat = db.Manager.GameData;
            foreach (var boss in dat.Plugins.Bosses)
            {
                try
                {
                    var parts = new List<IStateChildren> { new PluginBoss(new BossDef(boss)) };
                    if (boss.Root["hpPerPlayer"] != null && boss.Root["area"] == null) parts.Add(new HeroicHealthScale((double)boss.Root["hpPerPlayer"]));
                    if (KeepEntries.Wanted(boss.Root)) parts.Add(new KeepEntries());
                    PluginEnemies.Put(db, boss, new State("", parts.ToArray()));
                }
                catch (Exception e) { log.Error("Plugin boss " + boss.Name + " could not be made", e); }
            }
            if (dat.Plugins.Bosses.Count > 0) log.InfoFormat("Plugin bosses: {0} have their phases from JSON", dat.Plugins.Bosses.Count);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
