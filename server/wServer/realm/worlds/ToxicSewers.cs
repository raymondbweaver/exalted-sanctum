using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class ToxicSewers : World
    {
        private readonly int mapSeed;

        public ToxicSewers() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal ToxicSewers(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Toxic Sewers";
            SetMusic("Virulent");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal ToxicSewersMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }
        internal bool GulpordDead { get; private set; }
        internal bool MasterRatDone { get; private set; }

        protected override void Init()
        {
            ToxicSewersMapGenerator.Summary summary;
            var map = ToxicSewersMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (var o in summary.Objects)
                Add(o.Name, o.X, o.Y);
            Add(ToxicSewersMapGenerator.Boss, summary.BossX + 0.5f, summary.BossY + 0.5f);
            foreach (var d in new[] { new[] { 12, 0 }, new[] { 0, -12 }, new[] { -12, 0 }, new[] { 0, 12 } })
                Add("DS Natural Slime God", summary.BossX + 0.5f + d[0], summary.BossY + 0.5f + d[1]);
            if (summary.HasGoldenRat)
                Add(ToxicSewersMapGenerator.GoldenRat, summary.GoldenRatX, summary.GoldenRatY);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new ToxicSewers());
        }

        internal void GulpordDied(Entity host)
        {
            if (GulpordDead) return;
            GulpordDead = true;
            Add("Realm Portal", Layout.BossX + 0.5f, Layout.BossY + 0.5f);
        }

        internal void MasterRatBeaten()
        {
            MasterRatDone = true;
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
