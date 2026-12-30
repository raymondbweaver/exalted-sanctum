using System;
using System.Collections.Generic;
using System.Linq;
using db;
using log4net;
using Newtonsoft.Json.Linq;
using wServer.logic.behaviors;
using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.realm.entities;

namespace wServer.logic.plugins
{
    internal static class PluginEnemies
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (PluginEnemies));

        private sealed class Part
        {
            private readonly JObject o;
            public Part(JObject o) { this.o = o; }
            public string Type { get { return (string)o["type"]; } }
            public bool Has(string name) { return o[name] != null; }
            public double Num(string name) { return (double)o[name]; }
            public double? May(string name) { return (double?)o[name]; }
            public int Whole(string name) { return (int)o[name]; }
            public bool Flag(string name) { return (bool)o[name]; }
            public bool On(string name) { return (bool?)o[name] ?? false; }
            public double Or(string name) { return (double?)o[name] ?? 0; }
            public bool? MayFlag(string name) { return (bool?)o[name]; }
            public string Text(string name) { return (string)o[name]; }
            public uint Colour(string name) { return (uint)o[name]; }
            public string[] Texts(string name) { return o[name].Select(t => (string)t).ToArray(); }
            public ExaltedSanctum.Protocol.PluginEffect Effect(string name) { return PluginEffectReader.FromChecked((JObject)o[name]); }
            public Part[] Parts(string name) { return PluginEnemies.Parts(o, name); }
            public Cooldown Clock { get { return new Cooldown(Whole("coolDown"), Whole("coolDownVariance")); } }
            public ConditionEffectIndex Condition(string name) { return (ConditionEffectIndex)Enum.Parse(typeof (ConditionEffectIndex), Text(name)); }
        }

        private static Part[] Parts(JObject o, string name)
        {
            return o[name] == null ? new Part[0] : o[name].Select(t => new Part((JObject)t)).ToArray();
        }

        private static readonly Dictionary<string, Func<Part, Behavior>> behaviors = new Dictionary<string, Func<Part, Behavior>>
        {
            { "Shoot", p => new Shoot(p.Num("radius"), p.Whole("count"), p.May("shootAngle"), p.Whole("projectile"), p.May("fixedAngle"), p.Num("angleOffset"),
                p.May("defaultAngle"), p.Num("predictive"), p.Whole("coolDownOffset"), p.Clock, p.Whole("leadMs")) },
            { "ShootTurning", p => new ShootTurning(p.Num("radius"), p.Whole("count"), p.May("shootAngle"), p.Whole("projectile"), p.Num("startAngle"),
                p.Num("turn"), p.Flag("scatter"), p.Whole("coolDownOffset"), p.Clock, p.Flag("unseen"), p.Num("aimCone"), p.Whole("abreast"),
                p.Flag("randomEach"), jitter: p.Num("jitter")) },
            { "ShootSwing", p => new ShootSwing(p.Num("radius"), p.Whole("count"), p.May("shootAngle"), p.Whole("projectile"), p.Num("offset"),
                p.Num("swing"), p.Flag("opposite"), p.Whole("coolDownOffset"), p.Clock) },
            { "ShootVolleys", p => new ShootVolleys(p.Num("radius"),
                p.Parts("volleys").Select(v => new ShootVolleys.Volley(v.Whole("projectile"), v.Whole("count"), v.Num("gap"), v.Num("angleOffset"))).ToArray(),
                p.Clock, p.Whole("coolDownOffset"), p.Whole("leadMs"), p.Flag("beat")) },
            { "Grenade", p => new Grenade(p.Num("radius"), p.Whole("damage"), p.Num("range"), p.May("fixedAngle"), p.Clock, p.Whole("flightMs"),
                p.Whole("count"), p.Num("spread"), p.Text("effect") == null ? ConditionEffectIndex.Dead : p.Condition("effect"), p.Whole("effectMs"),
                p.Whole("coolDownOffset"), p.MayFlag("armorPiercing"), p.Text("thrown")) },
            { "Spawn", p => new Spawn(p.Text("child"), p.Whole("maxChildren"), p.Num("initialSpawn"), p.Clock, p.Whole("refill")) },
            { "TossObject", p => new TossObject(p.Text("child"), p.Num("range"), p.May("angle"), p.Clock, p.Whole("coolDownOffset"), p.Flag("randomToss"), p.Text("picture")) },
            { "ConditionalEffect", p => new ConditionalEffect(p.Condition("effect"), p.Flag("perm"), p.Flag("ignoreImmunity")) },
            { "Flash", p => new Flash(p.Colour("color"), p.Num("period"), p.Whole("repeats")) },
            { "Taunt", p => new Taunt(p.Num("probability"), p.Flag("broadcast"), p.Clock, p.Texts("text")) },
            { "SetAltTexture", p => new SetAltTexture(p.Whole("index")) },
            { "Effect", p => new ShowPluginEffect(p.Effect("effect"), p.Text("name"), p.Text("at"), p.Text("end"), p.Flag("attached"), p.Flag("aim"), p.Num("range"),
                p.Flag("keep"), p.Clock, p.Whole("coolDownOffset")) },
            { "CancelEffect", p => new CancelPluginEffect(p.Text("name")) },
            { "Suicide", p => new Suicide() },
            { "MinionHealthScale", p => new MinionHealthScale() },
            { "HeroicHealthScale", p => new HeroicHealthScale(p.Num("sharePerPlayer")) },
            { "Capture", p => new CaptureAims(p.Text("name"), p.Text("at"), p.Num("range"), p.Whole("most"), p.Num("apart"), p.Flag("bearings"), p.On("frame"), p.Whole("coolDown"), p.Whole("coolDownOffset")) },
            { "WarnSaved", p => new WarnSaved(p.Text("saved"), p.Num("distance"), p.Num("radius"), p.Whole("ms"), p.Whole("damage"),
                p.Text("effect") == null ? ConditionEffectIndex.Nothing : p.Condition("effect"), p.Whole("effectMs"), p.Flag("armorPiercing"), p.Colour("color"),
                p.Whole("coolDown"), p.Whole("coolDownOffset"), p.Or("forward"), p.Or("side"), p.Text("name")) },
            { "ShootSaved", p => new ShootSaved(p.Text("saved"), p.Flag("fromSaved"), p.Num("distance"), p.Whole("count"), p.May("shootAngle"), p.Whole("projectile"),
                p.Num("angleOffset"), p.Whole("coolDown"), p.Whole("coolDownOffset"), p.Or("forward"), p.Or("side")) },
            { "HurtOnKill", p => new HurtOnKill(p.Text("target"), p.Num("share"), p.Num("floor"), p.Num("most"), p.Num("range"), p.May("absorbed")) },
            { "HealAlly", p => new HealAlly(p.Texts("targets"), p.Num("range"), p.Num("below"), p.Num("share"), p.Num("most"), p.Whole("castMs"), p.Num("breakAt"),
                p.Colour("color"), p.Clock, p.Whole("coolDownOffset")) }
        };

        private static readonly Dictionary<string, Func<Part, CycleBehavior>> movements = new Dictionary<string, Func<Part, CycleBehavior>>
        {
            { "Wander", p => new Wander(p.Num("speed")) },
            { "Follow", p => new Follow(p.Num("speed"), p.Num("acquireRange"), p.Num("range"), p.Whole("duration"), p.Clock) },
            { "Orbit", p => new Orbit(p.Num("speed"), p.Num("radius"), p.Num("acquireRange"), p.Text("target"), p.May("speedVariance"), p.May("radiusVariance"), p.Flag("reverse")) },
            { "StayBack", p => new StayBack(p.Num("speed"), p.Num("distance")) },
            { "StayCloseToSpawn", p => new StayCloseToSpawn(p.Num("speed"), p.Whole("range"), p.Flag("fromSpawn")) },
            { "Protect", p => new Protect(p.Num("speed"), p.Text("protectee"), p.Num("acquireRange"), p.Num("protectionRange"), p.Num("reprotectRange")) },
            { "Charge", p => new Charge(p.Num("speed"), (float)p.Num("range"), p.Clock) },
            { "DashSaved", p => new DashSaved(p.Text("saved"), p.Num("tilesPerSecond"), p.Num("past"), p.Has("trail") ? p.Effect("trail") : null, p.Whole("coolDownOffset"),
                p.Or("forward"), p.Or("side")) },
            { "Formation", p => new Formation(p.Num("speed"), p.Text("leader"), p.Num("distance"), p.Num("angle"), p.Whole("slots"), p.Num("acquireRange")) }
        };

        private static readonly Dictionary<string, Func<Part, Transition>> nexts = new Dictionary<string, Func<Part, Transition>>
        {
            { "TimedTransition", p => new TimedTransition(p.Whole("time"), p.Text("to"), p.Flag("randomized")) },
            { "HpLessTransition", p => new HpLessTransition(p.Num("threshold"), p.Text("to")) },
            { "PlayerWithinTransition", p => new PlayerWithinTransition(p.Num("dist"), p.Text("to"), p.Flag("inGrace")) },
            { "NoPlayerWithinTransition", p => new NoPlayerWithinTransition(p.Num("dist"), p.Text("to"), p.Flag("inGrace")) },
            { "EntityNotExistsTransition", p => new EntityNotExistsTransition(p.Text("target"), p.Num("dist"), p.Text("to")) },
            { "EntitiesNotExistsTransition", p => new EntitiesNotExistsTransition(p.Num("dist"), p.Text("to"), p.Texts("targets")) },
            { "EntityKilledTransition", p => new EntityKilledTransition(p.Text("target"), p.Num("dist"), p.Text("to")) }
        };

        private static readonly Dictionary<string, Func<Part, ILootDef>> loots = new Dictionary<string, Func<Part, ILootDef>>
        {
            { "ItemLoot", p => new ItemLoot(p.Text("item"), p.Num("chance")) },
            { "TierLoot", p => new TierLoot((byte)p.Whole("tier"), (ItemType)Enum.Parse(typeof (ItemType), p.Text("kind")), p.Num("chance")) },
            { "OneOfLoot", p => new OneOfLoot(p.Num("chance"), p.Texts("items")) },
            { "Threshold", p => p.On("byEntry") ? (ILootDef)new EntryThreshold(p.Num("share"), p.Or("least"), p.Parts("loot").Select(MakeLoot).ToArray())
                : new Threshold(p.Num("share"), p.Parts("loot").Select(MakeLoot).ToArray()) }
        };

        private static ILootDef MakeLoot(Part p) { return loots[p.Type](p); }

        internal static void Add(BehaviorDb db)
        {
            var dat = db.Manager.GameData;
            if (dat.Plugins == null) return;
            foreach (var enemy in dat.Plugins.Enemies)
            {
                try
                {
                    Put(db, enemy, MakeState("", enemy.Root));
                }
                catch (Exception e) { log.Error("Plugin enemy " + enemy.Name + " could not be made", e); }
            }
            if (dat.Plugins.Enemies.Count > 0) log.InfoFormat("Plugin enemies: {0} have their states from JSON", dat.Plugins.Enemies.Count);
            PluginBosses.Add(db);
        }

        internal static void Put(BehaviorDb db, PluginEnemy enemy, State root)
        {
            ushort type = db.Manager.GameData.IdToObjectType[enemy.Name];
            Tuple<State, Loot> old;
            var loot = db.Definitions.TryGetValue(type, out old) ? old.Item2 : null;
            var rows = Parts(enemy.Root, "loot").Select(MakeLoot).ToArray();
            if (rows.Length > 0) loot = new Loot(rows);
            db.Definitions[type] = Define(root, loot);
        }

        internal static Tuple<State, Loot> Define(State root, Loot loot)
        {
            var states = new Dictionary<string, State>();
            root.Resolve(states);
            root.ResolveChildren(states);
            if (loot != null) root.Death += (sender, e) => loot.Handle((Enemy)e.Host, e.Time);
            return Tuple.Create(root, loot);
        }

        internal static Behavior Walk(JObject o)
        {
            var moves = Parts(o, "move").Select(p => movements[p.Type](p)).ToArray();
            return moves.Length > 1 ? (Behavior)new Prioritize(moves) : moves.FirstOrDefault();
        }

        private static State MakeState(string name, JObject o)
        {
            var parts = new List<IStateChildren>();
            parts.AddRange(Parts(o, "do").Select(p => behaviors[p.Type](p)));
            var walk = Walk(o);
            if (walk != null) parts.Add(walk);
            if (KeepEntries.Wanted(o)) parts.Add(new KeepEntries());
            parts.AddRange(Parts(o, "next").Select(p => nexts[p.Type](p)));
            if (o["states"] != null) parts.AddRange(o["states"].Select(s => MakeState((string)s["name"], (JObject)s)));
            return new State(name, parts.ToArray());
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
