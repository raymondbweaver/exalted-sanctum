using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class TheTavern : World
    {
        public const string MAP = "wServer.realm.worlds.thetavern.jm";

        internal const float CentreX = 34.5f, CentreY = 17.5f;
        internal const float BarX = 34.5f, BarY = 5.5f;
        internal const int HallDoorRow = 31;

        internal sealed class Brawl
        {
            public readonly string Name;
            public readonly string[] Idle, Brawlers;
            public readonly float[] Spots;

            public Brawl(string name, string[] idle, string[] brawlers, params float[] spots)
            {
                Name = name;
                Idle = idle;
                Brawlers = brawlers;
                Spots = spots;
            }
        }

        internal static readonly Brawl[] Brawls =
        {
            new Brawl("snake", new[] { "Tavern Snake Idle" }, new[] { "Tavern Snake Brawler" }, 45.5f, 12.5f),
            new Brawl("pirate", new[] { "Tavern Pirate Idle" }, new[] { "Tavern Pirate Brawler" }, 23.5f, 22.5f),
            new Brawl("skeleton", new[] { "Tavern Skeleton Idle" }, new[] { "Tavern Skeleton Brawler" }, 23.5f, 17.5f),
            new Brawl("demon", new[] { "Tavern Demon Brute Idle", "Tavern Demon Mage Idle" },
                new[] { "Tavern Demon Brawler Brute", "Tavern Demon Brawler Mage" }, 45.5f, 16.5f, 45.5f, 18.5f),
            new Brawl("sprite", new[] { "Tavern Sprite Idle" }, new[] { "Tavern Sprite Brawler" }, 23.5f, 12.5f),
            new Brawl("robot", new[] { "Tavern Robot Idle" }, new[] { "Tavern Robot Brawler" }, 45.5f, 22.5f),
        };

        internal static readonly string[][] Slots = { new[] { "snake", "pirate" }, new[] { "skeleton", "demon" }, new[] { "sprite" } };

        internal static Brawl BrawlNamed(string name)
        {
            return Brawls.FirstOrDefault(b => b.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static readonly Tuple<string, float, float>[] TableTops =
        {
            Tuple.Create("Tavern Candle", 30.5f, 6.5f), Tuple.Create("Tavern Food", 32.5f, 6.5f), Tuple.Create("Tavern Mug", 33.5f, 6.5f),
            Tuple.Create("Tavern Plates", 36.5f, 6.5f), Tuple.Create("Tavern Cup", 38.5f, 6.5f), Tuple.Create("Tavern Plates", 23.5f, 10.5f),
            Tuple.Create("Tavern Plates", 45.5f, 10.5f), Tuple.Create("Tavern Food", 46.5f, 10.5f), Tuple.Create("Tavern Candle", 23.5f, 11.5f),
            Tuple.Create("Tavern Mug", 45.5f, 11.5f), Tuple.Create("Tavern Plates", 21.5f, 16.5f), Tuple.Create("Tavern Mug", 47.5f, 16.5f),
            Tuple.Create("Tavern Mug", 22.5f, 17.5f), Tuple.Create("Tavern Food", 46.5f, 17.5f), Tuple.Create("Tavern Cup", 21.5f, 18.5f),
            Tuple.Create("Tavern Cup", 47.5f, 18.5f), Tuple.Create("Tavern Mug", 23.5f, 23.5f), Tuple.Create("Tavern Food", 22.5f, 24.5f),
            Tuple.Create("Tavern Plates", 23.5f, 24.5f), Tuple.Create("Tavern Food", 45.5f, 24.5f), Tuple.Create("Tavern Candle", 46.5f, 24.5f)
        };

        private static readonly Tuple<string, float, float>[] Door =
        {
            Tuple.Create("Tavern Door Wall 3", 33.5f, 31.5f), Tuple.Create("Tavern Door Wall 2", 34.5f, 31.5f), Tuple.Create("Tavern Door Wall 1", 35.5f, 31.5f),
            Tuple.Create("Tavern Door Wall 1", 33.5f, 32.5f), Tuple.Create("Tavern Door Wall 2", 34.5f, 32.5f), Tuple.Create("Tavern Door Wall 3", 35.5f, 32.5f)
        };

        internal static readonly string[] Welcome =
        {
            "Oh! New customers, I haven't seen you around before.",
            "Say... You wouldn't happen to be heroes would you?",
            "I hold no personal grudges, but I can't serve you. Can't say the same about my other patrons though...",
            "Oh here comes one now, looks like we might have a regular brawl on our hands!"
        };
        internal const int WelcomeGapMs = 4000, FirstBrawlMs = 600;
        internal const int NextBrawlMs = 2200;

        internal static readonly Tuple<int, string>[] KickOut =
        {
            Tuple.Create(1200, "Alright alright, break it up. I wanted to be nice, but I can't have you killing all my customers."),
            Tuple.Create(4200, "It looks like I will have to kick you out myself. No hard feelings, okay?"),
            Tuple.Create(7000, "Hyupp!")
        };
        internal const int HyuppThrowMs = 7200, NpcGoneMs = 7400, BossMs = 8800;
        private bool thrown;

        public TheTavern(params string[] brawls)
        {
            Name = "The Tavern";
            Background = 0;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
            Order = brawls != null && brawls.Length > 0 ? brawls.Select(BrawlNamed).Where(b => b != null).ToList() : null;
        }

        internal List<Brawl> Order { get; private set; }
        internal int BrawlIndex { get; private set; } = -1;
        internal string Stage { get; private set; } = "waiting";
        internal bool BossDead { get; private set; }

        private Entity barkeep, controller;
        private readonly List<Enemy> fighting = new List<Enemy>();
        private int clock, stageAt;
        internal int Clock { get { return clock; } }
        private int lines;

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            if (Order == null)
            {
                var rand = wServer.logic.Behavior.Random;
                Order = Slots.Select(s => BrawlNamed(s[rand.Next(s.Length)])).ToList();
            }
            barkeep = Add("Tavern Barkeep", BarX, BarY);
            controller = Add("Tavern Controller", CentreX, CentreY);
            foreach (var b in Brawls)
                for (int i = 0; i < b.Idle.Length; i++)
                    Add(b.Idle[i], b.Spots[2 * i], b.Spots[2 * i + 1]);
            foreach (var t in TableTops) Add(t.Item1, t.Item2, t.Item3);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new TheTavern());
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Players.Count == 0 && Stage == "waiting") return;
            clock += time.thisTickTimes;
            int at = clock - stageAt;
            switch (Stage)
            {
                case "waiting":
                    if (Players.Values.Any(p => p.Y < HallDoorRow)) Next("welcome");
                    break;
                case "welcome":
                    if (lines < Welcome.Length && at >= lines * WelcomeGapMs)
                        Say(barkeep, Welcome[lines++]);
                    else if (lines == Welcome.Length && at >= (Welcome.Length - 1) * WelcomeGapMs + FirstBrawlMs)
                    {
                        foreach (var d in Door) Add(d.Item1, d.Item2, d.Item3);
                        StartBrawl(0);
                    }
                    break;
                case "brawl":
                    fighting.RemoveAll(e => e.Owner == null || e.HP <= 0);
                    if (fighting.Count == 0)
                    {
                        RemoveHelpers(200);
                        Next("between");
                    }
                    break;
                case "between":
                    if (at < NextBrawlMs && BrawlIndex + 1 < Order.Count) break;
                    if (BrawlIndex + 1 < Order.Count) StartBrawl(BrawlIndex + 1);
                    else { lines = 0; Next("kickout"); }
                    break;
                case "kickout":
                    if (lines < KickOut.Length && at >= KickOut[lines].Item1)
                        Say(barkeep, KickOut[lines++].Item2);
                    else if (lines == KickOut.Length && at >= HyuppThrowMs && !thrown)
                    {
                        thrown = true;
                        if (barkeep != null && barkeep.Owner != null) logic.behaviors.TavernHyupp.Throw(barkeep);
                    }
                    else if (thrown && at >= NpcGoneMs && barkeep != null && barkeep.Owner != null) LeaveWorld(barkeep);
                    else if (thrown && at >= BossMs)
                    {
                        Add("Tavern Barkeep Boss", CentreX, CentreY);
                        Next("boss");
                    }
                    break;
            }
        }

        private void Next(string stage)
        {
            Stage = stage;
            stageAt = clock;
            if (stage == "welcome") lines = 0;
        }

        internal void StartBrawl(int index)
        {
            BrawlIndex = index;
            var brawl = Order[index];
            fighting.Clear();
            for (int i = 0; i < brawl.Brawlers.Length; i++)
            {
                var idle = Enemies.Values.FirstOrDefault(e => e.ObjectDesc.ObjectId == brawl.Idle[i]);
                if (idle != null) LeaveWorld(idle);
                fighting.Add((Enemy)Add(brawl.Brawlers[i], brawl.Spots[2 * i], brawl.Spots[2 * i + 1]));
            }
            Next("brawl");
        }

        private static readonly string[] Helpers =
        {
            "Tavern Snake Orbiter", "Tavern Pirate Cook", "Tavern Pirate Sharpshooter", "Tavern Bone Spike 1s", "Tavern Bone Spike 2s",
            "Tavern Bone Spike 3s", "Tavern Lightning Spike"
        };

        private void RemoveHelpers(int ms)
        {
            Timers.Add(new WorldTimer(ms, (w, t) =>
            {
                foreach (var e in Enemies.Values.ToList())
                    if (Array.IndexOf(Helpers, e.ObjectDesc.ObjectId) >= 0) LeaveWorld(e);
            }));
        }

        internal void SkipBrawls()
        {
            if (Stage == "waiting" || Stage == "welcome")
            {
                foreach (var d in Door) Add(d.Item1, d.Item2, d.Item3);
                BrawlIndex = Order.Count - 1;
                lines = 0;
                Next("kickout");
                return;
            }
            if (Stage == "brawl" || Stage == "between")
            {
                BrawlIndex = Order.Count - 1;
                foreach (var e in fighting.ToList()) if (e.Owner != null) LeaveWorld(e);
                fighting.Clear();
                RemoveHelpers(0);
                Next("between");
            }
        }

        internal void BossDied(Entity boss, RealmTime time)
        {
            if (BossDead) return;
            BossDead = true;
            Stage = "done";
            Add("Realm Portal", CentreX, CentreY);
            Timers.Add(new WorldTimer(200, (w, t) =>
            {
                foreach (var e in Enemies.Values.ToList())
                    if (e.ObjectDesc.ObjectId.StartsWith("Tavern Beer Barrel")) LeaveWorld(e);
                var c = controller as Enemy;
                if (c == null || c.Owner == null) return;
                foreach (var p in Players.Values) p.BossDust(c, 1);
                c.Death(t);
            }));
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal static void Say(Entity host, string text)
        {
            if (host == null || host.Owner == null) return;
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId), ObjectId = host.Id, Stars = -1, BubbleTime = 10,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
