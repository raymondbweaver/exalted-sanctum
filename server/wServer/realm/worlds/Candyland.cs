using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class Candyland : World
    {
        public const string WorldName = "Candyland Hunting Grounds";
        public const double DefaultBringChance = 11 / 28.0;
        public const int ActiveRange = 50;
        public const int RefillMs = 20000;
        public const int SightRange = 15;
        public const int CallToFightMs = 6200;
        public const int ArriveTicksMax = 20;
        public const int CupcakeTauntMs = 6800, CupcakeArriveMs = 2800;

        public static readonly Dictionary<string, string> Brings = new Dictionary<string, string>
        {
            { "Unicorn", "Gigacorn" }, { "Wishing Troll", "Desire Troll" }, { "Big Creampuff", "Spoiled Creampuff" },
            { "Rototo", "MegaRototo" }, { "Beefy Fairy", "Swoll Fairy" }
        };
        private static readonly Dictionary<string, string[]> Taunts = new Dictionary<string, string[]>
        {
            { "Gigacorn", new[] { "You'll taste the rainbow when this Gigacorn tramples you!", "Time for you to see what's at the end of the rainbow!" } },
            { "Desire Troll", new[] { "It's all you don't desire, and more!", "This troll will keep all your dreams just out of reach!" } },
            { "Spoiled Creampuff", new[] { "These puffs are sure to sour your mood!", "This creampuff is here to spoil your fun!" } },
            { "MegaRototo", new[] { "The MegaRototo's breath will roast you, well done!", "You really shouldn't have threatened the Rototos!" } },
            { "Swoll Fairy", new[] { "All pain, no gain is the credo of these potent pixies!", "The brawny fairies won't even break a sweat against you!" } },
            { "Cupcake", new[] { "Even the happy-go-lucky Cupcake despises you!", "Your crazy hijinks even awakened the great Cupcake!" } },
        };
        public const string EndTaunt = "You're no fun! Just get out and leave us alone!";

        private sealed class GroupKind
        {
            public string Name;
            public int Weight;
            public int[] Sizes;
        }

        private static readonly GroupKind[] Kinds =
        {
            new GroupKind { Name = "Unicorn", Weight = 17, Sizes = new[] { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2 } },
            new GroupKind { Name = "Spilled Icecream", Weight = 13, Sizes = new[] { 3 } },
            new GroupKind { Name = "Big Creampuff", Weight = 12, Sizes = new[] { 1 } },
            new GroupKind { Name = "Hard Candy", Weight = 11, Sizes = new[] { 4 } },
            new GroupKind { Name = "Rototo", Weight = 10, Sizes = new[] { 1 } },
            new GroupKind { Name = "Beefy Fairy", Weight = 9, Sizes = new[] { 1 } },
            new GroupKind { Name = "Gumball Machine", Weight = 6, Sizes = new[] { 1 } },
            new GroupKind { Name = "Wishing Troll", Weight = 3, Sizes = new[] { 2 } },
        };

        private sealed class Group
        {
            public string Kind;
            public readonly List<Entity> Members = new List<Entity>();
            public int Spot;
            public long Made;
            public bool Gumball { get { return Kind == "Gumball Machine"; } }
        }

        private sealed class RoomState
        {
            public CandylandMapGenerator.Room Room;
            public int Cap;
            public int SinceMs;
            public int Made, Replaced;
            public readonly List<Group> Groups = new List<Group>();
        }

        private sealed class Call
        {
            public string Boss;
            public int ArriveMs, FightMs;
        }

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(Candyland));
        private readonly int mapSeed;
        private readonly Random random;
        private readonly List<RoomState> rooms = new List<RoomState>();
        private readonly List<string> reserve = new List<string>();
        private readonly HashSet<string> bossesKilled = new HashSet<string>();
        private readonly Dictionary<Entity, long> fightAt = new Dictionary<Entity, long>();
        private Entity boss, gnome, ender, cupcake;
        private Call calling;
        private int callMs;
        private int cupcakeMs = -1;
        private long clock;

        public double BringChance = DefaultBringChance;
        internal CandylandMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }
        internal bool CupcakeCame { get; private set; }
        internal bool Completed { get; private set; }
        internal readonly List<string> Arrivals = new List<string>();
        internal readonly List<string> Calls = new List<string>();
        internal IEnumerable<string> Reserve { get { return reserve; } }
        internal string CurrentBoss { get { return boss != null && boss.Owner == this ? boss.ObjectDesc.ObjectId : null; } }

        public Candyland() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal Candyland(int mapSeed)
        {
            this.mapSeed = mapSeed;
            random = new Random(mapSeed);
            Id = CLAND_ID;
            Name = WorldName;
            SetMusic("Sacarosa");
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(20 * 1000);
        }

        protected override void Init()
        {
            CandylandMapGenerator.Summary summary;
            var map = CandylandMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (var r in summary.Rooms)
            {
                foreach (var b in r.Butterflies) Add("Butterfly", b[0], b[1]);
                if (r.Kind != CandylandMapGenerator.Kind.Plain) continue;
                var st = new RoomState { Room = r, Cap = r.Spots.Count + 1 };
                rooms.Add(st);
            }
            gnome = Add("Candyland Boss Spawner", summary.BossX + 0.5f, summary.BossY + 0.5f);
            ender = Add("Candyland Ender", summary.SpawnX + 0.5f, summary.SpawnY + 0.5f);
            foreach (var st in rooms)
                for (int i = 0; i < st.Room.Spots.Count; i++) Spawn(st, i, null);
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Candyland());
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            int dt = time.thisTickTimes;
            clock += dt;
            var seen = Players.Values.Where(p => !p.HasConditionEffect(ConditionEffects.Invisible)).ToList();
            foreach (var r in rooms) StepRoom(r, seen, dt);
            StepBoss(dt);
        }

        private static double Dist(Entity p, double x, double y)
        {
            return Math.Sqrt((p.X - x) * (p.X - x) + (p.Y - y) * (p.Y - y));
        }

        private void StepRoom(RoomState r, List<Player> players, int dt)
        {
            r.Groups.RemoveAll(g => g.Members.All(m => m.Owner != this));
            bool near = players.Any(p => Dist(p, r.Room.X + 0.5, r.Room.Y + 0.5) <= ActiveRange);
            bool inside = players.Any(p => r.Room.Inside((int)p.X, (int)p.Y));
            if (!near || inside) { r.SinceMs = 0; return; }
            r.SinceMs += dt;
            if (r.SinceMs < RefillMs) return;
            r.SinceMs = 0;
            var spots = Enumerable.Range(0, r.Room.Spots.Count).Where(i => !InSight(r.Room.Spots[i], players)).ToList();
            if (spots.Count == 0) return;
            if (r.Groups.Count >= r.Cap)
            {
                var old = r.Groups.Where(g => !g.Gumball && !g.Members.Any(m => m.Owner == this && players.Any(p => Dist(p, m.X, m.Y) <= SightRange)))
                    .OrderBy(g => g.Made).FirstOrDefault();
                if (old == null) return;
                foreach (var m in old.Members)
                    if (m.Owner == this) LeaveWorld(m);
                r.Groups.Remove(old);
                r.Replaced++;
            }
            Spawn(r, spots[random.Next(spots.Count)], players);
        }

        private bool InSight(int[] spot, List<Player> players)
        {
            return players.Any(p => Dist(p, spot[0] + 0.5, spot[1] + 0.5) <= SightRange + 1);
        }

        private void Spawn(RoomState r, int spot, List<Player> players)
        {
            if (r.Room.Spots.Count == 0) return;
            int roll = random.Next(Kinds.Sum(k => k.Weight));
            var kind = Kinds.First(k => (roll -= k.Weight) < 0);
            var g = new Group { Kind = kind.Name, Spot = spot, Made = clock };
            int size = kind.Sizes[random.Next(kind.Sizes.Length)];
            int[] at = r.Room.Spots[spot];
            for (int i = 0; i < size; i++)
            {
                int x = at[0], y = at[1];
                for (int tries = 0; i > 0 && tries < 12; tries++)
                {
                    int nx = at[0] + random.Next(-1, 2), ny = at[1] + random.Next(-1, 2);
                    if (nx >= 0 && ny >= 0 && nx < Map.Width && ny < Map.Height && Layout.Open[nx, ny]) { x = nx; y = ny; break; }
                }
                g.Members.Add(Add(kind.Name, x + 0.5f, y + 0.5f));
            }
            r.Groups.Add(g);
            r.Made++;
        }

        internal void Killed(Entity host)
        {
            string id = host.ObjectDesc.ObjectId, brings;
            if (Brings.TryGetValue(id, out brings))
            {
                if (random.NextDouble() >= BringChance) return;
                if (reserve.Contains(brings)) return;
                reserve.Add(brings);
            }
            else if (Brings.ContainsValue(id))
            {
                bossesKilled.Add(id);
                fightAt.Remove(host);
                if (host == boss)
                {
                    boss = null;
                    if (reserve.Count > 0) CallNext(0);
                }
                if (!CupcakeCame && cupcakeMs < 0 && Brings.Values.All(b => bossesKilled.Contains(b))) cupcakeMs = 0;
            }
            else if (id == "Cupcake" && host == cupcake && !Completed)
            {
                Completed = true;
                Say(ender, EndTaunt);
                var realm = Add("Realm Portal", Layout.CowardiceX + 0.5f, Layout.CowardiceY + 0.5f);
                log.InfoFormat("Candyland {0} completed: a Realm Portal ({1}) at {2},{3}", Id, realm.Id, Layout.CowardiceX, Layout.CowardiceY);
            }
        }

        private void CallNext(int arriveMs)
        {
            string next = reserve[0];
            reserve.RemoveAt(0);
            calling = new Call { Boss = next, ArriveMs = arriveMs, FightMs = CallToFightMs };
            callMs = 0;
            Calls.Add(next + "@" + clock);
            Say(gnome, Taunts[next][random.Next(Taunts[next].Length)]);
            if (arriveMs == 0) Arrive();
        }

        private void Arrive()
        {
            boss = Add(calling.Boss, Layout.BossX + 0.5f, Layout.BossY + 0.5f);
            fightAt[boss] = clock - callMs + calling.FightMs;
            Arrivals.Add(calling.Boss);
            calling = null;
        }

        internal long FightAt(Entity host)
        {
            long at;
            return fightAt.TryGetValue(host, out at) ? at : -1;
        }

        internal long Clock { get { return clock; } }

        private void StepBoss(int dt)
        {
            if (boss != null && boss.Owner != this) boss = null;
            if (calling != null)
            {
                callMs += dt;
                if (callMs >= calling.ArriveMs) Arrive();
            }
            else if (boss == null && reserve.Count > 0)
                CallNext(random.Next(ArriveTicksMax + 1) * LogicTicker.ExaltTickMs);

            if (cupcakeMs >= 0 && !CupcakeCame)
            {
                int was = cupcakeMs;
                cupcakeMs += dt;
                if (was < CupcakeTauntMs && cupcakeMs >= CupcakeTauntMs) Say(ender, Taunts["Cupcake"][0]);
                if (cupcakeMs >= CupcakeTauntMs + CupcakeArriveMs)
                {
                    CupcakeCame = true;
                    float px = Layout.CowardiceX + 0.5f, py = Layout.CowardiceY + 0.5f;
                    var cowardice = StaticObjects.Values.FirstOrDefault(o => o is Portal && Math.Abs(o.X - px) < 0.6f && Math.Abs(o.Y - py) < 0.6f);
                    if (cowardice != null) LeaveWorld(cowardice);
                    cupcake = Add("Cupcake", px, py);
                    Arrivals.Add("Cupcake");
                }
            }
        }

        private void Say(Entity from, string text)
        {
            if (from == null || from.Owner != this) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (from.ObjectDesc.DisplayId ?? from.ObjectDesc.ObjectId),
                ObjectId = from.Id,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = text,
                CleanText = ""
            }, null);
        }

        internal string Describe()
        {
            var l = Layout;
            string list = string.Join(" ", l.Rooms.Select((r, i) =>
            {
                var st = rooms.FirstOrDefault(s => s.Room == r);
                return string.Format("{0}:{1}:{3},{4},{5}:{2}:spots={6}{7}{8}{9}{10}", i, r.Kind, r.Prefab, r.X, r.Y, r.Reach, r.Spots.Count,
                    r.Pond ? ":pond" : "", r.HasWafer ? ":wafer" : "", Players.Values.Any(p => r.Inside((int)p.X, (int)p.Y)) ? ":in" : "",
                    st == null ? "" : string.Format(":groups={0}/{1}:made={2}:replaced={3}:{4}", st.Groups.Count, st.Cap, st.Made, st.Replaced,
                        string.Join(",", st.Groups.Select(g => g.Kind.Replace(' ', '_') + "x" + g.Members.Count(m => m.Owner == this)))));
            }));
            return string.Format("CANDY seed={0} attempt={1} fallback={2} spawn={3},{4} boss={5},{6} cowardice={7},{8} ponds={9} wafers={10} " +
                "obstacles={11} chance={12} clock={13} current={14} calling={15} reserve={16} brought={17} calls={18} killed={19} cupcake={20} " +
                "completed={21} rooms={22}",
                mapSeed, l.Attempt, l.Fallback, l.SpawnX, l.SpawnY, l.BossX, l.BossY, l.CowardiceX, l.CowardiceY, l.Ponds, l.Wafers, l.Obstacles,
                BringChance, clock, (CurrentBoss ?? "-").Replace(' ', '_'), calling == null ? "-" : calling.Boss.Replace(' ', '_'),
                string.Join(",", reserve).Replace(' ', '_'), string.Join(",", Arrivals).Replace(' ', '_'),
                string.Join(",", Calls).Replace(' ', '_'), string.Join(",", bossesKilled).Replace(' ', '_'), CupcakeCame, Completed, list);
        }

        internal int RefillNow()
        {
            int made = 0;
            var seen = Players.Values.Where(p => !p.HasConditionEffect(ConditionEffects.Invisible)).ToList();
            foreach (var r in rooms)
            {
                if (seen.Any(p => r.Room.Inside((int)p.X, (int)p.Y))) continue;
                int before = r.Made;
                r.SinceMs = RefillMs;
                StepRoom(r, seen, 0);
                made += r.Made - before;
            }
            return made;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
