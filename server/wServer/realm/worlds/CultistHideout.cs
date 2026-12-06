using System;
using System.IO;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class CultistHideout : World
    {
        private readonly int mapSeed;

        public CultistHideout() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal CultistHideout(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Cultist Hideout";
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal CultistHideoutMapGenerator.Summary Layout { get; private set; }

        private static readonly object[][] BossRoom =
        {
            new object[] { "LH Malus", 0.0, 4.0 }, new object[] { "LH Argus", 3.0, -3.0 }, new object[] { "LH Gaius", -4.0, 1.0 },
            new object[] { "LH Basaran", 4.0, 1.0 }, new object[] { "LH Dirge", -3.0, -3.0 }, new object[] { Cult.Portrait, 0.0, 0.0 },
            new object[] { Cult.Controller, 0.0, 0.0 }, new object[] { Cult.Circle, -14.0, 0.0 }, new object[] { Cult.Circle, 0.0, -14.0 },
            new object[] { Cult.Circle, 0.0, 14.0 }, new object[] { Cult.Circle, 14.0, 0.0 }
        };

        protected override void Init()
        {
            CultistHideoutMapGenerator.Summary summary;
            var map = CultistHideoutMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (object[] piece in BossRoom)
            {
                var e = Entity.Resolve(Manager, (string)piece[0]);
                e.Move((float)(summary.BossX + 0.5 + (double)piece[1]), (float)(summary.BossY + 0.5 + (double)piece[2]));
                if ((string)piece[0] == Cult.Circle) e.SetPresentationStyle(Cult.Alt1, new RealmTime());
                if ((string)piece[0] == Cult.Controller || (string)piece[0] == Cult.Portrait) Cult.Invincible(e, true);
                EnterWorld(e);
            }
        }

        internal int EnemiesAlive()
        {
            int n = 0;
            foreach (var e in Enemies.Values)
                if (e.ObjectDesc != null && e.ObjectDesc.ObjectId != Cult.Controller && e.ObjectDesc.ObjectId != Cult.Portrait) n++;
            return n;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new CultistHideout());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
