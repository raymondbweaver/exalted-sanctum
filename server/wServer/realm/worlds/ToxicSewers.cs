using System;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class ToxicSewers : DungeonWorld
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

        protected override void Init()
        {
            ToxicSewersMapGenerator.Summary summary;
            var map = ToxicSewersMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var o in summary.Objects)
                Add(o.Name, o.X, o.Y);
            Add(ToxicSewersMapGenerator.Boss, summary.BossX + 0.5f, summary.BossY + 0.5f);
            foreach (var d in new[] { new[] { 12, 0 }, new[] { 0, -12 }, new[] { -12, 0 }, new[] { 0, 12 } })
                Add("DS Natural Slime God", summary.BossX + 0.5f + d[0], summary.BossY + 0.5f + d[1]);
            if (summary.HasGoldenRat)
                Add(ToxicSewersMapGenerator.GoldenRat, summary.GoldenRatX, summary.GoldenRatY);
        }

        internal void GulpordDied(Entity host)
        {
            if (GulpordDead) return;
            GulpordDead = true;
            Add("Realm Portal", Layout.BossX + 0.5f, Layout.BossY + 0.5f);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
