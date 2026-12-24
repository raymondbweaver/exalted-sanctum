using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal sealed class MvFishingGame
    {
        public const float PondX = 122.5f, PondY = 64.5f;
        public const float DockX = 121.5f, DockY = 67.5f;
        public const float BarrelX = 118.5f, BarrelY = 70.5f;
        public const double PondRadius = 7;
        public const int FirstRipples = 12, BirthFrom = 2000, BirthTo = 52600;
        public const double BirthGapMs = 308;

        public static readonly int[] Weights = { 96, 51, 21, 8 };
        public static readonly int[] Points = { 20, 35, 0, 0 };
        private static readonly int[] Sizes = { 50, 65, 80, 95 }, Shrink = { 11, 19, 27, 35 };
        private static readonly int[] ShrinkAt = { 5000, 4600, 4200, 3800 }, GoneAt = { 6000, 5600, 5200, 4800 };
        private const double ClearReach = 1.5;

        internal sealed class Ripple
        {
            public Entity E;
            public int Kind, Age;
        }

        public string Stage = "";
        public int T, Grade, Catches, Splashes, Misses, Cleared, Skipped;
        public bool Helping;
        public Enemy Spawner;
        public Entity Loot;
        public readonly List<Ripple> Ripples = new List<Ripple>();
        private readonly HashSet<int> told = new HashSet<int>();
        private double nextBirth = BirthFrom;
        private long lastLook = -1;

        public int Score { get { return Spawner == null ? 0 : Spawner.HP; } }
        public double Share { get { return Spawner == null || Spawner.MaxHP <= 0 ? 0 : (double)Spawner.HP / Spawner.MaxHP; } }

        public static bool Water(World w, double x, double y)
        {
            if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return false;
            TileDesc tile;
            return w.Manager.GameData.Tiles.TryGetValue(w.Map[(int)x, (int)y].TileId, out tile) && tile.ObjectId.StartsWith("MV Flowing River");
        }

        public void Begin(MoonlightVillage w, RealmTime time)
        {
            Stage = "game";
            T = 0;
            Spawner = w.Add("MV Fish Spawner", PondX, PondY) as Enemy;
            if (Spawner != null)
            {
                Spawner.MaxHP = Spawner.ObjectDesc.MaxHP + 950 * (Math.Max(1, w.Players.Count) - 1);
                Spawner.HP = 0;
                Spawner.UpdateCount++;
            }
            for (int i = 0; i < FirstRipples; i++) Birth(w, time);
        }

        private void Birth(MoonlightVillage w, RealmTime time)
        {
            double r = PondRadius * Math.Sqrt(Interregnum.Rand.NextDouble()), a = Mv.Random(0, 2 * Math.PI);
            float x = (float)(PondX + r * Math.Cos(a)), y = (float)(PondY + r * Math.Sin(a));
            if (!Water(w, x, y)) { Skipped++; return; }
            int kind = 0, roll = Interregnum.Rand.Next(Weights.Sum());
            while (roll >= Weights[kind]) roll -= Weights[kind++];
            var e = w.Add("MV Water Ripple " + (kind + 1), x, y);
            if (e == null) return;
            e.SetPresentationStyle("Ripple", time);
            Ripples.Add(new Ripple { E = e, Kind = kind });
        }

        public void Tick(MoonlightVillage w, RealmTime time)
        {
            int ms = time.thisTickTimes;
            T += ms;
            for (; nextBirth <= T && nextBirth < BirthTo; nextBirth -= BirthGapMs * Math.Log(1 - Interregnum.Rand.NextDouble())) Birth(w, time);
            foreach (var r in Ripples)
            {
                r.Age += ms;
                if (r.Age < ShrinkAt[r.Kind]) continue;
                r.E.SetPresentationStyle("", time);
                int size = Math.Max(0, Sizes[r.Kind] - Shrink[r.Kind] * ((r.Age - ShrinkAt[r.Kind]) / 200));
                if (r.E.Size == size) continue;
                r.E.Size = size;
                r.E.UpdateCount++;
            }
            foreach (var big in Ripples.Where(r => r.Kind == 3 && r.Age >= 200).ToList())
                foreach (var r in Ripples.Where(r => r.Kind < 3 && r.Age >= 200 && r.Age < GoneAt[r.Kind] && r.E.Dist(big.E) < ClearReach))
                {
                    r.Age = int.MaxValue;
                    Cleared++;
                }
            foreach (var r in Ripples) if (r.Age >= GoneAt[r.Kind]) Mv.Remove(r.E);
            Ripples.RemoveAll(r => r.Age >= GoneAt[r.Kind]);
        }

        public void ShowBar(MoonlightVillage w, RealmTime time)
        {
            long look = time.tickCount / w.Manager.Logic.TicksFor(5000);
            if (look == lastLook) return;
            lastLook = look;
            bool up = Spawner != null && Spawner.Owner != null;
            foreach (var p in w.Players.Values)
            {
                if (up && told.Add(p.Id)) p.SendBossBars(Spawner.Id);
                else if (!up && told.Remove(p.Id)) p.SendBossBars();
            }
        }

        public void End(MoonlightVillage w)
        {
            foreach (var r in Ripples) Mv.Remove(r.E);
            Ripples.Clear();
            Mv.Remove(Spawner);
        }

        public void AddScore(int points)
        {
            if (Spawner == null || Spawner.Owner == null || points <= 0) return;
            Spawner.HP = Math.Min(Spawner.MaxHP, Spawner.HP + points);
            Spawner.UpdateCount++;
        }

        public static int GradeFor(double share)
        {
            return share < 0.15 ? 1 : share < 0.25 ? 2 : share < 0.35 ? 3 : share < 0.5 ? 4 : share < 0.7 ? 5 : share < 0.95 ? 6 : 7;
        }
    }

    internal class MvFishing : Behavior
    {
        private const string Name = "Village Girl Umi";
        private const double TalkRange = 6, CastReach = 6;
        private const int HelpAt = 30300, EndAt = 63300, LootAt = 65300, GoneAt = 73100;
        private const double WalkSpeed = 3.27;

        private static readonly KeyValuePair<int, string>[] Lines =
        {
            new KeyValuePair<int, string>(0, "I saw how you did out there! Usually people just die and go all grumpy into the spirit realm. But you didn't! Congratulations!"),
            new KeyValuePair<int, string>(3030, "It's a lovely night for fishing! Catch me some fish and I\u2019ll prepare a nice meal for you and your pet companions."),
            new KeyValuePair<int, string>(9080, "If you do well, I might even throw in something extra to commemorate your stay at the festival!"),
            new KeyValuePair<int, string>(15080, "There are some spare fishing rods in this barrel. Say 'ready' when you want to start.")
        };

        private static readonly string[] Verdicts =
        {
            "You barely caught anything\u2026 Maybe it was just your unlucky day.",
            "I made a few small snacks with the fish you caught. Enjoy!",
            "You did pretty well! I hope you enjoy the meal.",
            "Wow, what a bountiful catch! You have great potential.",
            "I\u2019m extremely impressed by your effort! I hope you enjoy my cooking!",
            "You caught enough fish for a feast! Spectacular job!",
            "I haven\u2019t seen such remarkable fishing skills in a long time. You truly are a master!"
        };

        private sealed class State
        {
            public int TalkMs, Said, Step, StepMs;
            public float SpotX = MvFishingGame.DockX;
            public Position LootAtPos;
        }

        internal static void Open(MoonlightVillage w, Entity umi)
        {
            if (w.Fishing.Stage != "") return;
            w.Fishing.Stage = "dock";
            Mv.Place(umi, new Position { X = MvFishingGame.DockX, Y = MvFishingGame.DockY });
            w.Add("MV Basic Fishing Rod Dropper", MvFishingGame.BarrelX, MvFishingGame.BarrelY);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = Mv.World(host);
            bool ready = host.StateStorage.Remove(MvHeardReady.Key);
            if (w == null || w.Fishing.Stage == "") return;
            var g = w.Fishing;
            g.ShowBar(w, time);
            if (g.Stage == "done") return;
            var s = state as State;
            if (s == null) state = s = new State();
            int ms = time.thisTickTimes;

            if (g.Stage == "dock")
            {
                if (Mv.NearestPlayer(host, TalkRange) == null) return;
                g.Stage = "talk";
                s.TalkMs = -ms;
            }
            if (g.Stage == "talk")
            {
                s.TalkMs += ms;
                while (s.Said < Lines.Length && s.TalkMs >= Lines[s.Said].Key)
                    Mv.Say(host, Name, Lines[s.Said].Value, s.Said++ == 0 ? 5 : 8);
                if (!ready) return;
                Mv.Say(host, Name, "Best of luck!");
                g.Begin(w, time);
                return;
            }

            int before = g.T;
            g.Tick(w, time);
            if (before < 1000 && g.T >= 1000) Mv.Remove(w.Find("MV Fishing Minigame"));
            if (g.Stage == "game")
            {
                if (!g.Helping && before < HelpAt && g.T >= HelpAt && g.Share < 0.2)
                {
                    g.Helping = true;
                    Mv.Say(host, Name, "The fish don't seem to be biting tonight, I should try my luck as well.");
                    host.SetPresentationStyle("Fishing", time);
                    s.StepMs = 600;
                }
                if (g.Helping && g.Share >= 0.25) { g.Helping = false; host.SetPresentationStyle("Villager", time); }
                if (g.Helping) Help(host, w, g, s, ms, time);
                if (g.T < EndAt) return;
                g.Stage = "over";
                g.Helping = false;
                g.Grade = MvFishingGame.GradeFor(g.Share);
                host.SetPresentationStyle("Villager", time);
                Mv.Say(host, Name, Verdicts[g.Grade - 1]);
                s.LootAtPos = new Position { X = host.X + 2.5f, Y = host.Y };
                Throw(host, s.LootAtPos, 0xFFC600, 2f);
            }
            if (before < LootAt && g.T >= LootAt)
            {
                var loot = w.Add("MV Fishing Loot " + g.Grade, s.LootAtPos.X, s.LootAtPos.Y) as Enemy;
                if (loot != null) loot.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 5000 });
                g.Loot = loot;
            }
            if (g.T < GoneAt) return;
            g.End(w);
            g.Stage = "done";
        }

        private static void Help(Entity host, MoonlightVillage w, MvFishingGame g, State s, int ms, RealmTime time)
        {
            s.StepMs -= ms;
            if (s.StepMs > 0) return;
            switch (s.Step)
            {
                case 0:
                    if (Math.Abs(s.SpotX - host.X) < 0.01)
                    {
                        float to = s.SpotX + (Interregnum.Rand.Next(2) == 0 ? -2 : 2);
                        s.SpotX = to < 118 ? s.SpotX + 2 : to > 128 ? s.SpotX - 2 : to;
                    }
                    if (!Mv.Walk(host, s.SpotX, host.Y, WalkSpeed, ms)) return;
                    s.Step = 1;
                    s.StepMs = 400;
                    return;
                case 1:
                    Cast(host, w, g, time);
                    s.Step = 2;
                    s.StepMs = (int)Mv.Random(1200, 1800);
                    return;
                default:
                    Cast(host, w, g, time);
                    s.Step = 0;
                    s.StepMs = 1600;
                    return;
            }
        }

        private static void Cast(Entity host, MoonlightVillage w, MvFishingGame g, RealmTime time)
        {
            var near = g.Ripples.Where(r => r.E.Dist(host) <= CastReach).OrderBy(r => r.E.Dist(host)).FirstOrDefault();
            bool aimed = near != null && Interregnum.Rand.Next(14) < 8;
            var at = aimed ? new Position { X = near.E.X, Y = near.E.Y } : Mv.Around(host.X, host.Y, Mv.Random(5.2, 5.9), Mv.Random(-115, -65));
            int fly = aimed ? 1600 : 1800;
            Mv.Volley(host, time, 22, 1, 0, Mv.Random(0, 360));
            Throw(host, at, 0xDEF0F2, fly / 1000f);
            w.Timers.Add(new WorldTimer(fly, (world, t) =>
            {
                if (g.Stage == "game" || g.Stage == "over") w.Add("MV Intermediate Bait", at.X, at.Y);
            }));
        }

        private static void Throw(Entity host, Position to, uint rgb, float seconds)
        {
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Throw, Color = new ARGB(0xff000000 | rgb), TargetId = host.Id,
                PosA = to, PosB = new Position { X = host.X, Y = host.Y }, Duration = seconds
            }, null);
        }
    }

    internal class MvHeardReady : Behavior
    {
        internal static readonly object Key = new object();

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { host.StateStorage[Key] = true; }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class MvBait : Behavior
    {
        private const double Reach = 0.975;
        private const int WaitMs = 1000, ShowAfter = 400;

        private static readonly double[] Basic = { 0.5, 1 / 3.0, 0, 0 }, Better = { 1, 0.5, 0, 0 };

        private sealed class State
        {
            public int Age, BiteAge = -1, ShownAge = -1, Life, Points, Kind = -1, Size;
            public bool Scored;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            if (Mv.World(host) == null) return;
            var creep = host as Creep;
            if (creep != null) creep.HP = 60000;
            state = new State();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var w = Mv.World(host);
            var s = state as State;
            if (w == null || s == null) return;
            var g = w.Fishing;
            if (s.ShownAge < 0)
            {
                if (s.BiteAge < 0)
                {
                    var bite = g.Ripples.Where(r => r.E.Dist(host) <= Reach).OrderBy(r => r.Kind).FirstOrDefault();
                    if (bite != null) { s.BiteAge = s.Age; s.Kind = bite.Kind; }
                    else if (!MvFishingGame.Water(w, host.X, host.Y) || s.Age >= WaitMs) { g.Misses++; Show(host, s, "NoFish", 2220, time); }
                }
                else if (s.Age - s.BiteAge >= ShowAfter)
                {
                    bool basic = host.ObjectDesc.ObjectId == "MV Basic Bait";
                    if (Interregnum.Rand.NextDouble() < (basic ? Basic : Better)[s.Kind])
                    {
                        g.Catches++;
                        s.Points = MvFishingGame.Points[s.Kind];
                        s.Size = s.Kind == 0 ? 70 : 80;
                        host.Size = 60;
                        Show(host, s, s.Kind == 0 ? "LowFish" + Interregnum.Rand.Next(1, 15) : "MidFish" + Interregnum.Rand.Next(1, 14), 4000, time);
                    }
                    else { g.Splashes++; Show(host, s, "MissedFish", 1410, time); }
                }
            }
            else
            {
                int shown = s.Age - s.ShownAge;
                if (s.Points > 0)
                {
                    int size = Math.Min(s.Size, 60 + 5 * (shown / 200));
                    if (host.Size != size) { host.Size = size; host.UpdateCount++; }
                    if (!s.Scored && shown >= 3000) { s.Scored = true; g.AddScore(s.Points); }
                }
                if (shown >= s.Life) { Mv.Remove(host); return; }
            }
            s.Age += time.thisTickTimes;
        }

        private static void Show(Entity host, State s, string style, int life, RealmTime time)
        {
            s.ShownAge = s.Age;
            s.Life = life;
            if (s.Points == 0 && host.Size < 75) { host.Size = 75; host.UpdateCount++; }
            host.SetPresentationStyle(style, time);
        }
    }

    internal class MvFishingLoot : HeroicHealthScale
    {
        public MvFishingLoot() : base(DungeonBossShare) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
