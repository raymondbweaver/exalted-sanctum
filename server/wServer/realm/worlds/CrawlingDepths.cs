using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class CrawlingDepths : World
    {
        public const string MAP = "wServer.realm.worlds.crawlingdepths.jm";

        internal const string Boss = "Son of Arachna";
        internal const float BossX = 27.5f, BossY = 51.5f;
        internal const float CowardiceX = 62.5f, CowardiceY = 28.5f;

        internal static readonly string[] Sacs =
        {
            "Green Son of Arachna Giant Egg Sac", "Red Son of Arachna Giant Egg Sac", "Silver Son of Arachna Giant Egg Sac",
            "Blue Son of Arachna Giant Egg Sac"
        };
        internal static readonly float[][] SacSpots =
        {
            new[] { 36.5f, 59.5f }, new[] { 36.5f, 43.5f }, new[] { 18.5f, 43.5f }, new[] { 18.5f, 59.5f }
        };

        internal static readonly float[][] SpokeSpots =
        {
            new[] { 19.5f, 37.6f }, new[] { 43.5f, 51.5f }, new[] { 19.5f, 65.4f }, new[] { 35.5f, 37.6f }, new[] { 35.5f, 65.4f },
            new[] { 11.5f, 51.5f }, new[] { 23.5f, 44.6f }, new[] { 35.5f, 51.5f }, new[] { 23.5f, 58.4f }
        };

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

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var e in CrawlingDepthsSpots.Eggs)
            {
                var egg = Add("Crawling Depths Egg Sac", e[0], e[1]);
                egg.Size = (int)e[3];
                if (e[2] > 0) egg.SetPresentationStyle(EggStyles[(int)e[2]], default(RealmTime));
            }
            for (int i = 0; i < CrawlingDepthsSpots.SpiderKinds.Length; i++)
                Add(CrawlingDepthsSpots.SpiderKinds[i], CrawlingDepthsSpots.SpiderSpots[i][0], CrawlingDepthsSpots.SpiderSpots[i][1]);
            foreach (var s in CrawlingDepthsSpots.Stones) Add("Crawling Spider Stone", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Webs) Add("Spider Web", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Skitters) Add("Crawling Skitter Spider", s[0], s[1]);
            foreach (var s in CrawlingDepthsSpots.Gate) Add("Spider Web Wall", s[0], s[1]);
            for (int i = 0; i < Sacs.Length; i++)
                Add(Sacs[i], SacSpots[i][0], SacSpots[i][1]).ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = -1 });
            Add(Boss, BossX, BossY);
            Add("Portal of Cowardice", CowardiceX, CowardiceY);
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
            for (int i = 0; i < SpokeSpots.Length; i++) Add("Epic Arachna Web Spoke " + (i + 1), SpokeSpots[i][0], SpokeSpots[i][1]);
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
            foreach (var s in Enemies.Values.Where(IsSpoke).ToList()) LeaveWorld(s);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
