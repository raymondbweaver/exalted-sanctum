using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using log4net;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    internal static class RealmCityRat
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(RealmCityRat));

        internal const float HermanX = 1243.5f, HermanY = 1087.5f;
        private const int AfterBeaconMs = 5 * 60 * 1000;
        private const double StartRadius = 4;
        private const int WaveMax = 200;
        private const int Waves = 5;
        private const int CooldownMs = 10 * 60 * 1000;
        private const int RatCapFirst = 60, RatCapStep = 10;
        private const int RatEveryMs = 200;
        private const int GiantEveryMs = 30000, GiantCap = 5;
        private const float MammothDx = -25.2f, MammothDy = 24.3f;
        private const int MammothLineMs = 5200;
        private const int EndLineMs = 0;
        private const int RallyMs = 2000;

        private static readonly float[] Anchors =
        {
            -8,-40, -0.5f,-40, 8,-40, 16,-40, 24,-40, 32,-40, 40,-40, 0,-32, 8,-32, 16,-32, 24,-32, 32,-32, 40,-32, -8,-31, -16,-24,
            -8,-24, 16,-24, 24,-24, 32,-24, 40,-24, 0,-23, 8,-23, -32,-16, -24,-16, -16,-16, -8,-16, 0,-16, 8,-16, 16,-16, 24,-16, 33,-16,
            40,-16, -24,-8, -16,-8, -8,-8, 0,-8, 8,-8, 16,-8, 24,-8, -32,-7, 32,-7, 40,-7, -32,-0.5f, 32,-0.5f, -40,0, -24,0, -16,0, -8,0,
            0,0, 8,0, 16,0, 24,0, 39.5f,0, -32,7.5f, -24,7.5f, -40,8, -16,8, -8,8, 0,8, 8,8, 16,8, 24,8, 32,8, 40,8, -39,16, -32,16,
            -24,16, -16,16, -8,16, 0,16, 8,16, 16,16, 24,16, 32,16, 40,16, -8,23.5f, -40,24, -32,24, -24,24, -16,24, 0,24, 8,24, 40,24,
            16,25, 24,25, 31.5f,25, -8,31.5f, 24,31.5f, 32,31.5f, -40,32, -32,32, -24,32, -16.5f,32, 0,32, 8,32, 40,32, -40,40, -32,40,
            -24,40, -16,40, -8,40, 0,40, 24,40, 32,40, 40,40
        };

        private static readonly Tuple<string, float, float>[] Decor =
        {
            Tuple.Create("City Rat Shop Decor 1", 1.8f, -1.8f), Tuple.Create("City Rat Shop Decor 2", -0.4f, -2.5f),
            Tuple.Create("City Rat Shop Decor 3", 1.3f, 1.1f), Tuple.Create("City Rat Shop Decor 4", 0.2f, -0.9f),
            Tuple.Create("City Rat Shop Decor 4", 1.2f, 0.3f), Tuple.Create("City Rat Shop Decor 4", 0.3f, 1.2f),
            Tuple.Create("City Rat Shop Decor 5", -1.3f, 1.5f)
        };

        private static readonly Tuple<string, int>[] RatKinds =
        {
            Tuple.Create("Small City Rat", 40), Tuple.Create("Medium City Rat", 40), Tuple.Create("Large City Rat", 15),
            Tuple.Create("Special Small City Rat", 1), Tuple.Create("Special Medium City Rat", 1), Tuple.Create("Special Large City Rat", 1),
            Tuple.Create("Golden City Rat", 1)
        };

        private static readonly string[] Opening =
        {
            "Herman is my name, and rat hunting is my game!", "Those accursed rats have to be stopped!",
            "Rat extermination is an endless pursuit! But for now, let's take a breather."
        };
        private static readonly int[] OpeningMs = { 5500, 8500, 20600 };
        private const string WaveLine = "This is a ratastrophe! Lend me your hand so we can clear out these rodents.";
        private const string MammothLine = "It's not over yet, I sense a colossal presence heading this way!";
        private const string EndLine = "The threat has been eliminated... for now.";

        internal enum Phase { Idle, Waves, Mammoth, Cooldown }

        internal sealed class Game
        {
            public Phase Phase;
            public int Wave, PhaseMs, SpawnLeft, GiantLeft, CooldownLeft, Purchases;
            public Entity Herman, Controller, Minimap;
            public Enemy Bar, Mammoth;
            public readonly List<Entity> Shops = new List<Entity>(), Fixed = new List<Entity>();
            public readonly List<Enemy> Rats = new List<Enemy>();
            public readonly List<Tuple<int, Action>> Due = new List<Tuple<int, Action>>();
        }

        private static readonly ConditionalWeakTable<World, Game> games = new ConditionalWeakTable<World, Game>();
        [ThreadStatic] private static Random rand;
        private static Random Rand { get { return rand ?? (rand = new Random()); } }

        internal static Game Of(World world)
        {
            Game g;
            return world != null && games.TryGetValue(world, out g) ? g : null;
        }

        public static void AfterBeacon(World world)
        {
            if (Of(world) != null) return;
            world.Timers.Add(new WorldTimer(AfterBeaconMs, (w, t) => Place(w)));
        }

        public static string Place(World world)
        {
            if (world == null) return "no world";
            if (Of(world) != null) return "Herman is already here";
            if (!world.Manager.GameData.IdToObjectType.ContainsKey("City Rat Hunter NPC")) return "no City Rat data (exalt_realm_b26_cityrat.xml)";
            var g = new Game { Phase = Phase.Idle };
            games.Add(world, g);
            g.Herman = Put(world, "City Rat Hunter NPC", HermanX, HermanY);
            g.Controller = Put(world, "City Rat Controller", HermanX, HermanY);
            g.Fixed.Add(g.Herman);
            g.Fixed.Add(g.Controller);
            foreach (var d in Decor) g.Fixed.Add(Put(world, d.Item1, HermanX + d.Item2, HermanY + d.Item3));
            for (int i = 0; i < Anchors.Length; i += 2) g.Fixed.Add(Put(world, "City Rat Anchor", HermanX + Anchors[i], HermanY + Anchors[i + 1]));
            SetMinimap(world, g, 0);
            log.InfoFormat("City Rat: Herman is at {0},{1}", HermanX, HermanY);
            return null;
        }

        internal static void Tick(Entity controller, RealmTime time)
        {
            var world = controller.Owner;
            var g = Of(world);
            if (g == null || g.Controller != controller) return;
            int dt = time.thisTickTimes;
            RunDue(g, dt);
            g.Rats.RemoveAll(r => r.Owner == null);
            g.PhaseMs += dt;
            switch (g.Phase)
            {
                case Phase.Idle:
                    if (world.Players.Values.Any(p => p.Dist(g.Herman) <= StartRadius)) Start(world, g, time);
                    break;
                case Phase.Waves:
                    Spawn(world, g, dt, RatCapFirst + RatCapStep * (g.Wave - 1));
                    if (g.Bar != null && g.Bar.HP >= g.Bar.MaxHP)
                    {
                        if (g.Wave < Waves) SetWave(world, g, g.Wave + 1, time);
                        else StartMammoth(world, g, time);
                    }
                    break;
                case Phase.Mammoth:
                    Spawn(world, g, dt, RatCapFirst + RatCapStep * (Waves - 1));
                    if (g.Mammoth != null && g.Mammoth.Owner == null) End(world, g, time, true);
                    break;
                case Phase.Cooldown:
                    g.CooldownLeft -= dt;
                    if (g.CooldownLeft <= 0) { g.Phase = Phase.Idle; g.PhaseMs = 0; }
                    break;
            }
        }

        internal static void Killed(Entity rat, int points)
        {
            var g = Of(rat.Owner);
            if (g == null || g.Phase != Phase.Waves || g.Bar == null || g.Bar.Owner == null) return;
            g.Bar.HP = Math.Min(g.Bar.MaxHP, g.Bar.HP + points);
            g.Bar.UpdateCount++;
        }

        internal static void Bought(Entity counter, Entity shop)
        {
            var g = Of(counter.Owner);
            if (g == null) return;
            g.Purchases++;
            g.Shops.RemoveAll(s => s.Owner == null);
            g.Shops.Add(shop);
        }

        private static void Start(World world, Game g, RealmTime time)
        {
            for (int i = 0; i < 15; i++)
                g.Shops.Add(Put(world, "City Rat Shop", HermanX + (float)(Rand.NextDouble() * 0.8 - 0.4), HermanY + (float)(Rand.NextDouble() * 0.8 - 0.4)));
            g.Bar = Put(world, "City Rat Progress Bar", HermanX, HermanY) as Enemy;
            g.SpawnLeft = 0;
            g.GiantLeft = GiantEveryMs;
            SetWave(world, g, 1, time);
            for (int i = 0; i < Opening.Length; i++)
            {
                string line = Opening[i];
                bool rally = i == 1;
                g.Due.Add(Tuple.Create(OpeningMs[i], (Action)(() => Say(world, g, line, rally))));
            }
            log.Info("City Rat: the game starts");
        }

        private static void SetWave(World world, Game g, int wave, RealmTime time)
        {
            g.Phase = Phase.Waves;
            g.PhaseMs = 0;
            g.Wave = wave;
            if (g.Bar == null || g.Bar.Owner == null) g.Bar = Put(world, "City Rat Progress Bar", HermanX, HermanY) as Enemy;
            if (g.Bar != null)
            {
                g.Bar.Name = "Rats! (Wave " + wave + ")";
                g.Bar.MaxHP = WaveMax;
                g.Bar.HP = 1;
                g.Bar.UpdateCount++;
            }
            SetMinimap(world, g, wave);
            if (wave > 1) Say(world, g, WaveLine, true);
        }

        private static void StartMammoth(World world, Game g, RealmTime time)
        {
            g.Phase = Phase.Mammoth;
            g.PhaseMs = 0;
            if (g.Bar != null && g.Bar.Owner != null) world.LeaveWorld(g.Bar);
            g.Bar = null;
            SetMinimap(world, g, 6);
            g.Mammoth = Put(world, "Mammoth City Rat", HermanX + MammothDx, HermanY + MammothDy) as Enemy;
            g.Due.Add(Tuple.Create(MammothLineMs, (Action)(() => Say(world, g, MammothLine, true, false))));
            log.Info("City Rat: the Mammoth comes");
        }

        private static void End(World world, Game g, RealmTime time, bool won)
        {
            foreach (var r in g.Rats.ToList()) if (r.Owner != null) world.LeaveWorld(r);
            g.Rats.Clear();
            foreach (var s in g.Shops) if (s.Owner != null) world.LeaveWorld(s);
            g.Shops.Clear();
            if (g.Bar != null && g.Bar.Owner != null) world.LeaveWorld(g.Bar);
            g.Bar = null;
            if (g.Mammoth != null && g.Mammoth.Owner != null) world.LeaveWorld(g.Mammoth);
            g.Mammoth = null;
            g.Due.Clear();
            SetMinimap(world, g, 0);
            g.PhaseMs = 0;
            g.Wave = 0;
            if (won)
            {
                g.Due.Add(Tuple.Create(EndLineMs, (Action)(() => Say(world, g, EndLine, false))));
                g.Due.Add(Tuple.Create(EndLineMs + 200, (Action)(() => Style(g, ""))));
                g.Phase = Phase.Cooldown;
                g.CooldownLeft = CooldownMs;
            }
            else
            {
                Style(g, "");
                g.Phase = Phase.Idle;
            }
            log.InfoFormat("City Rat: the game ends ({0})", won ? "the Mammoth is dead" : "stopped");
        }

        private static void Spawn(World world, Game g, int dt, int cap)
        {
            g.SpawnLeft -= dt;
            if (g.SpawnLeft <= 0)
            {
                g.SpawnLeft += RatEveryMs;
                int small = g.Rats.Count(r => r.ObjectDesc.ObjectId != "Giant City Rat");
                if (small < cap) SpawnRat(world, g, PickKind());
            }
            g.GiantLeft -= dt;
            if (g.GiantLeft <= 0)
            {
                g.GiantLeft += GiantEveryMs;
                if (g.Rats.Count(r => r.ObjectDesc.ObjectId == "Giant City Rat") < GiantCap) SpawnRat(world, g, "Giant City Rat");
            }
        }

        private static string PickKind()
        {
            int total = RatKinds.Sum(k => k.Item2), roll = Rand.Next(total);
            foreach (var k in RatKinds)
            {
                if (roll < k.Item2) return k.Item1;
                roll -= k.Item2;
            }
            return RatKinds[0].Item1;
        }

        private static void SpawnRat(World world, Game g, string kind)
        {
            int a = Rand.Next(Anchors.Length / 2) * 2;
            var e = Entity.Resolve(world.Manager, kind) as Enemy;
            if (e == null) return;
            e.Move(HermanX + Anchors[a], HermanY + Anchors[a + 1]);
            e.Terrain = WmapTerrain.None;
            if (kind == "Giant City Rat")
            {
                e.Size = 120;
                e.SetPresentationStyle("Alt" + (1 + Rand.Next(3)), Now(world));
            }
            world.EnterWorld(e);
            g.Rats.Add(e);
        }

        private static void SetMinimap(World world, Game g, int n)
        {
            if (g.Minimap != null && g.Minimap.Owner != null) world.LeaveWorld(g.Minimap);
            g.Minimap = Put(world, "City Rat Minimap " + n, HermanX, HermanY);
        }

        private static void Say(World world, Game g, string text, bool rally, bool rallyEnds = true)
        {
            if (g.Herman == null || g.Herman.Owner == null) return;
            world.BroadcastPacket(new TextPacket
            {
                Name = "#" + (g.Herman.ObjectDesc.DisplayId ?? g.Herman.ObjectDesc.ObjectId), ObjectId = g.Herman.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
            if (!rally) return;
            Style(g, "Rally");
            if (rallyEnds) g.Due.Add(Tuple.Create(RallyMs, (Action)(() => Style(g, ""))));
        }

        private static void Style(Game g, string style)
        {
            if (g.Herman == null || g.Herman.Owner == null) return;
            g.Herman.SetPresentationStyle(style, Now(g.Herman.Owner));
        }

        private static RealmTime Now(World world)
        {
            var m = world.Manager;
            return m != null && m.Logic != null ? m.Logic.globalTime : new RealmTime();
        }

        private static void RunDue(Game g, int dt)
        {
            if (g.Due.Count == 0) return;
            var now = g.Due.ToList();
            g.Due.Clear();
            foreach (var d in now)
            {
                int left = d.Item1 - dt;
                if (left <= 0) d.Item2();
                else g.Due.Add(Tuple.Create(left, d.Item2));
            }
        }

        private static Entity Put(World world, string name, float x, float y)
        {
            var e = Entity.Resolve(world.Manager, name);
            if (e == null)
            {
                log.WarnFormat("City Rat: no object called {0} in the data", name);
                return null;
            }
            e.Move(x, y);
            var enemy = e as Enemy;
            if (enemy != null) enemy.Terrain = WmapTerrain.None;
            world.EnterWorld(e);
            return e;
        }

        internal static string Command(World world, Player player, string args, RealmTime time)
        {
            var words = (args ?? "").Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string verb = words.Length > 0 ? words[0] : "status";
            var g = Of(world);
            switch (verb)
            {
                case "place":
                    return Place(world) ?? "Herman is at " + HermanX + "," + HermanY + " (/tpPos 1243 1090).";
                case "start":
                {
                    string why = g == null ? Place(world) : null;
                    if (why != null) return why;
                    g = Of(world);
                    if (g.Phase == Phase.Waves || g.Phase == Phase.Mammoth) return "The game is already running.";
                    Start(world, g, time);
                    return "The game starts: wave 1.";
                }
                case "wave":
                {
                    int n;
                    if (words.Length < 2 || !int.TryParse(words[1], out n) || n < 1 || n > Waves) return "Usage: /cityrat wave 1-" + Waves;
                    if (g == null) { string why = Place(world); if (why != null) return why; g = Of(world); }
                    if (g.Phase != Phase.Waves) { if (g.Phase == Phase.Mammoth) return "The Mammoth is out: /cityrat stop first."; Start(world, g, time); }
                    SetWave(world, g, n, time);
                    return "Wave " + n + ".";
                }
                case "fill":
                    if (g == null || g.Bar == null) return "No wave is running.";
                    g.Bar.HP = g.Bar.MaxHP;
                    g.Bar.UpdateCount++;
                    return "The wave's bar is full: the next wave (or the Mammoth) comes.";
                case "mammoth":
                    if (g == null) { string why = Place(world); if (why != null) return why; g = Of(world); }
                    if (g.Phase == Phase.Mammoth) return "The Mammoth is already out.";
                    if (g.Phase != Phase.Waves) Start(world, g, time);
                    StartMammoth(world, g, time);
                    return "The Mammoth comes at " + (HermanX + MammothDx) + "," + (HermanY + MammothDy) + "; it wakes 46 s on.";
                case "stop":
                    if (g == null) return "No game here.";
                    End(world, g, time, false);
                    return "Stopped; the game waits for a player at Herman again.";
                case "status":
                    if (g == null) return "No Herman in this Realm yet (the Abandoned City's beacon frees him 5 minutes on; /cityrat place).";
                    return string.Format("City Rat: {0}{1}, bar {2}, rats {3} (Giants {4}), cats bought {5}{6}", g.Phase,
                        g.Phase == Phase.Waves ? " wave " + g.Wave : "", g.Bar != null ? g.Bar.HP + "/" + g.Bar.MaxHP : "none",
                        g.Rats.Count(r => r.Owner != null), g.Rats.Count(r => r.Owner != null && r.ObjectDesc.ObjectId == "Giant City Rat"),
                        g.Purchases, g.Phase == Phase.Cooldown ? ", rest " + g.CooldownLeft / 1000 + " s" : "");
                default:
                    return "Usage: /cityrat [status|place|start|wave n|fill|mammoth|stop]";
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
