using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading;
using log4net;
using wServer.logic.loot;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic
{
    public partial class BehaviorDb
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (BehaviorDb));

        private static int initializing;
        internal static BehaviorDb InitDb;

        public BehaviorDb(RealmManager manager)
        {
            log.Info("Initializing Behavior Database...");

            Manager = manager;

            Definitions = new Dictionary<ushort, Tuple<State, Loot>>();

            if (Interlocked.Exchange(ref initializing, 1) == 1)
            {
                log.Error("Attempted to initialize multiple BehaviorDb at the same time.");
                throw new InvalidOperationException("Attempted to initialize multiple BehaviorDb at the same time.");
            }
            InitDb = this;

            FieldInfo[] fields = GetType()
                .GetFields(BindingFlags.NonPublic | BindingFlags.Instance)
                .Where(field => field.FieldType == typeof (_))
                .ToArray();
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                log.InfoFormat("Loading behavior for '{0}'({1}/{2})...", field.Name, i + 1, fields.Length);
                ((_) field.GetValue(this))();
                field.SetValue(this, null);
            }
            ApplyReworks();
            ApplyAddedLoot();
            ApplyPetEggDrops();
            ApplyBossMarks();
            ApplyQuestChests();
            behaviors.ShotCheck.Run(this);

            InitDb = null;
            initializing = 0;

            log.Info("Behavior Database initialized...");
        }

        public RealmManager Manager { get; private set; }

        internal static XmlData InitGameData
        {
            get { return InitDb.Manager.GameData; }
        }

        public Dictionary<ushort, Tuple<State, Loot>> Definitions { get; private set; }

        public void ResolveBehavior(Entity entity)
        {
            Tuple<State, Loot> def;
            if (Definitions.TryGetValue(entity.ObjectType, out def))
                entity.SwitchTo(def.Item1);
        }

        private static ctor Behav()
        {
            return new ctor();
        }

        private delegate ctor _();

        private struct ctor
        {
            public ctor Init(string objType, State rootState, params ILootDef[] defs)
            {
                var d = new Dictionary<string, State>();
                rootState.Resolve(d);
                rootState.ResolveChildren(d);
                XmlData dat = InitDb.Manager.GameData;
                if (defs.Length > 0)
                {
                    var loot = new Loot(defs);
                    rootState.Death += (sender, e) => loot.Handle((Enemy) e.Host, e.Time);
                    InitDb.Definitions.Add(dat.IdToObjectType[objType], new Tuple<State, Loot>(rootState, loot));
                }
                else
                    InitDb.Definitions.Add(dat.IdToObjectType[objType], new Tuple<State, Loot>(rootState, null));
                return this;
            }

            public ctor InitMany(string objTypeMin, string objTypeMax, Func<string, State> rootState,
                params ILootDef[] defs)
            {
                XmlData dat = InitDb.Manager.GameData;
                ushort idMin = dat.IdToObjectType[objTypeMin];
                ushort idMax = dat.IdToObjectType[objTypeMax];
                int count = idMax - idMin;
                for (int i = 0; i <= count; i++)
                    if (!InitDb.Definitions.ContainsKey((ushort) (idMin + i)))
                        Init(dat.ObjectTypeToId[(ushort) (idMin + i)],
                            rootState(dat.ObjectTypeToId[(ushort) (idMin + i)]), defs);
                return this;
            }

            public ctor AddLoot(string objType, params ILootDef[] defs)
            {
                InitDb.addedLoot.Add(Tuple.Create(objType, defs));
                return this;
            }

            public ctor SameLootAs(string objType, string source)
            {
                InitDb.sameLoot.Add(Tuple.Create(objType, source));
                return this;
            }

            public ctor Rework(string objType, State rootState)
            {
                InitDb.reworks.Add(Tuple.Create(objType, rootState));
                return this;
            }
        }

        private void ApplyPetEggDrops()
        {
            var dat = Manager.GameData;
            int added = 0;
            foreach (var drop in dat.PetEggDrops)
            {
                ushort type;
                Tuple<State, Loot> def;
                if (!dat.IdToObjectType.TryGetValue(drop.Key, out type) || !Definitions.TryGetValue(type, out def))
                {
                    log.WarnFormat("Pet egg drops: no behaviour for '{0}', so it drops no eggs", drop.Key);
                    continue;
                }
                var loot = def.Item2;
                if (loot == null)
                {
                    loot = new Loot();
                    var l = loot;
                    def.Item1.Death += (sender, e) => l.Handle((Enemy) e.Host, e.Time);
                    Definitions[type] = new Tuple<State, Loot>(def.Item1, loot);
                }
                foreach (var r in drop.Value) loot.Add(new PetEggLoot(r.Key, r.Value, dat.PetEggThreshold));
                added++;
            }
            log.InfoFormat("Pet egg drops added to {0} enemies", added);
        }

        private readonly List<Tuple<string, ILootDef[]>> addedLoot = new List<Tuple<string, ILootDef[]>>();

        private void ApplyAddedLoot()
        {
            var dat = Manager.GameData;
            foreach (var add in addedLoot)
            {
                ushort type;
                Tuple<State, Loot> def;
                if (!dat.IdToObjectType.TryGetValue(add.Item1, out type)) { log.WarnFormat("Added loot: no object '{0}'", add.Item1); continue; }
                if (!Definitions.TryGetValue(type, out def))
                {
                    def = new Tuple<State, Loot>(new State(), null);
                    Definitions[type] = def;
                }
                var loot = def.Item2;
                if (loot == null)
                {
                    loot = new Loot();
                    var l = loot;
                    def.Item1.Death += (sender, e) => l.Handle((Enemy) e.Host, e.Time);
                    Definitions[type] = new Tuple<State, Loot>(def.Item1, loot);
                }
                loot.AddRange(add.Item2);
            }
            foreach (var same in sameLoot)
            {
                ushort from, to;
                Tuple<State, Loot> src, def;
                if (!dat.IdToObjectType.TryGetValue(same.Item2, out from) || !Definitions.TryGetValue(from, out src) || src.Item2 == null
                    || !dat.IdToObjectType.TryGetValue(same.Item1, out to) || !Definitions.TryGetValue(to, out def))
                {
                    log.WarnFormat("Same loot: '{0}' or its loot, or a behaviour for '{1}', is missing; '{1}' gets none of it", same.Item2, same.Item1);
                    continue;
                }
                var loot = def.Item2;
                if (loot == null)
                {
                    loot = new Loot();
                    var l = loot;
                    def.Item1.Death += (sender, e) => l.Handle((Enemy) e.Host, e.Time);
                    Definitions[to] = new Tuple<State, Loot>(def.Item1, loot);
                }
                loot.AddRange(src.Item2);
            }
        }

        private readonly List<Tuple<string, string>> sameLoot = new List<Tuple<string, string>>();

        private void ApplyBossMarks()
        {
            var dat = Manager.GameData;
            int added = 0;
            foreach (var mark in dat.BossMarks)
            {
                ushort type;
                Tuple<State, Loot> def;
                if (!dat.IdToObjectType.TryGetValue(mark.Key, out type) || !Definitions.TryGetValue(type, out def) || !dat.IdToObjectType.ContainsKey(mark.Value))
                {
                    log.WarnFormat("Boss marks: no behaviour for '{0}' or no item '{1}', so it drops no mark", mark.Key, mark.Value);
                    continue;
                }
                var loot = def.Item2;
                if (loot == null)
                {
                    loot = new Loot();
                    var l = loot;
                    def.Item1.Death += (sender, e) => l.Handle((Enemy) e.Host, e.Time);
                    Definitions[type] = new Tuple<State, Loot>(def.Item1, loot);
                }
                loot.Add(new MarkLoot(mark.Value, dat.BossMarkThreshold));
                added++;
            }
            log.InfoFormat("Boss marks added to {0} bosses", added);
        }

        private void ApplyQuestChests()
        {
            var dat = Manager.GameData;
            if (dat.QuestChests == null) return;
            int added = 0;
            foreach (var chest in dat.QuestChests.Elements("Chest"))
            {
                ushort type;
                if (!dat.IdToObjectType.TryGetValue((string)chest.Attribute("id"), out type) || Definitions.ContainsKey(type))
                {
                    log.WarnFormat("Quest chests: no object '{0}', or it has a behaviour already", (string)chest.Attribute("id"));
                    continue;
                }
                var root = new State();
                var d = new Dictionary<string, State>();
                root.Resolve(d);
                root.ResolveChildren(d);
                var loot = new Loot(new QuestChestLoot(dat, chest));
                root.Death += (sender, e) => loot.Handle((Enemy) e.Host, e.Time);
                Definitions[type] = new Tuple<State, Loot>(root, loot);
                added++;
            }
            log.InfoFormat("Quest chests: {0} chests have their loot", added);
        }

        private readonly List<Tuple<string, State>> reworks = new List<Tuple<string, State>>();

        private void ApplyReworks()
        {
            foreach (var rework in reworks)
            {
                ushort type = Manager.GameData.IdToObjectType[rework.Item1];
                State rootState = rework.Item2;
                var d = new Dictionary<string, State>();
                rootState.Resolve(d);
                rootState.ResolveChildren(d);
                Tuple<State, Loot> old;
                Loot loot = Definitions.TryGetValue(type, out old) ? old.Item2 : null;
                if (loot != null) rootState.Death += (sender, e) => loot.Handle((Enemy) e.Host, e.Time);
                Definitions[type] = new Tuple<State, Loot>(rootState, loot);
            }
            log.InfoFormat("{0} behaviours reworked", reworks.Count);
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
