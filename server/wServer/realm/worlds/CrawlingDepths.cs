using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    public class CrawlingDepths : World
    {
        public const string MAP = "wServer.realm.worlds.crawlingdepths.jm";
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(CrawlingDepths));

        internal const string Boss = "Son of Arachna";
        internal const float WalkBossX = CrawlingDepthsMapGenerator.WalkBossX, WalkBossY = CrawlingDepthsMapGenerator.WalkBossY;
        internal const float WalkArriveX = 62.5f, WalkArriveY = 28.5f;

        internal static readonly string[] Sacs = CrawlingDepthsMapGenerator.Sacs;

        internal bool Walk;
        internal int? Seed, Treasures;
        internal CrawlingDepthsMapGenerator.Summary Generated { get; private set; }

        internal int ShiftX { get; private set; }
        internal int ShiftY { get; private set; }
        internal float BossX { get { return WalkBossX + ShiftX; } }
        internal float BossY { get { return WalkBossY + ShiftY; } }
        internal float ArriveX { get; private set; } = WalkArriveX;
        internal float ArriveY { get; private set; } = WalkArriveY;

        private static readonly string[] EggStyles = { null, "SetAlt1", "SetAlt2", "SetAlt3", "SetAlt4" };

        public CrawlingDepths()
        {
            Name = "The Crawling Depths";
            Background = 0;
            AllowTeleport = true;
            SetMusic("Chelicerae");
            SetRemovalMS(60 * 1000);
        }

        internal int SpokeMode;

        internal bool BossDead { get; private set; }

        internal string Webbed = Sacs[logic.Behavior.Random.Next(Sacs.Length)];

        internal bool SacsSwapped = logic.Behavior.Random.Next(2) == 0;

        internal int SacSpot(int i)
        {
            return SacsSwapped && (i == 1 || i == 3) ? 4 - i : i;
        }

        internal const float ArenaReach = 20f, ArenaBand = 40f;

        protected override float ActiveReach
        {
            get
            {
                if (SpokeMode <= 0 || BossDead) return base.ActiveReach;
                foreach (var p in Players.Values)
                    if ((p.X - BossX) * (p.X - BossX) + (p.Y - BossY) * (p.Y - BossY) <= ArenaReach * ArenaReach) return ArenaBand;
                return base.ActiveReach;
            }
        }

        protected override void Init()
        {
            if (Walk)
            {
                LoadMap(MAP, MapType.Json);
                foreach (var e in CrawlingDepthsSpots.Eggs) AddEgg(e[0], e[1], (int)e[2], (int)e[3]);
                for (int i = 0; i < CrawlingDepthsSpots.SpiderKinds.Length; i++)
                    Add(CrawlingDepthsSpots.SpiderKinds[i], CrawlingDepthsSpots.SpiderSpots[i][0], CrawlingDepthsSpots.SpiderSpots[i][1]);
                foreach (var s in CrawlingDepthsSpots.Stones) Add("Crawling Spider Stone", s[0], s[1]);
                foreach (var s in CrawlingDepthsSpots.Webs) Add("Spider Web", s[0], s[1]);
                foreach (var s in CrawlingDepthsSpots.Skitters) Add("Crawling Skitter Spider", s[0], s[1]);
            }
            else
            {
                var map = CrawlingDepthsMapGenerator.Generate(Seed ?? Guid.NewGuid().GetHashCode(), out var summary, out var things, Treasures);
                Generated = summary;
                ShiftX = summary.ShiftX;
                ShiftY = summary.ShiftY;
                ArriveX = summary.SpawnX + 0.5f;
                ArriveY = summary.SpawnY + 0.5f;
                FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
                foreach (var t in things)
                    if (t.Colour >= 0) AddEgg((float)t.X, (float)t.Y, t.Colour, t.Size);
                    else
                    {
                        var e = Add(t.Name, (float)t.X, (float)t.Y);
                        if (t.Size > 0) e.Size = t.Size;
                    }
            }
            foreach (var s in CrawlingDepthsSpots.Gate) Add("Spider Web Wall", s[0] + ShiftX, s[1] + ShiftY);
            for (int i = 0; i < Sacs.Length; i++)
                Add(Sacs[i], CrawlingDepthsMapGenerator.WalkSacSpots[SacSpot(i)][0] + ShiftX, CrawlingDepthsMapGenerator.WalkSacSpots[SacSpot(i)][1] + ShiftY)
                    .ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = -1 });
            Add(Boss, BossX, BossY);
            Add("Portal of Cowardice", ArriveX, ArriveY);
        }

        private void AddEgg(float x, float y, int colour, int size)
        {
            var egg = Add("Crawling Depths Egg Sac", x, y);
            egg.Size = size;
            if (colour > 0) egg.SetPresentationStyle(EggStyles[colour], default(RealmTime));
        }

        private Entity Add(string name, float x, float y)
        {
            var e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new CrawlingDepths());
        }

        internal void SpawnSpokes()
        {
            if (Enemies.Values.Any(IsSpoke)) return;
            var spots = CrawlingDepthsMapGenerator.WalkSpokeSpots;
            for (int i = 0; i < spots.Length; i++) SeenEverywhere.Add(Add("Epic Arachna Web Spoke " + (i + 1), spots[i][0] + ShiftX, spots[i][1] + ShiftY));
        }

        internal static bool IsSpoke(Entity e)
        {
            return e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("Epic Arachna Web Spoke ", StringComparison.Ordinal);
        }

        internal void BossDied()
        {
            if (BossDead) return;
            BossDead = true;
            Add("Realm Portal", BossX, BossY);
            foreach (var s in Enemies.Values.Where(IsSpoke).ToList())
            {
                SeenEverywhere.Remove(s);
                LeaveWorld(s);
            }
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
