using System;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class LegacyHeroicAbyss : World
    {
        public const string MAP = "wServer.realm.worlds.legacyheroicabyss.jm";

        internal const float BossX = 41.5f, BossY = 22.5f;

        internal const double DemonRing = 9;

        public LegacyHeroicAbyss()
        {
            Name = "Legacy Heroic Abyss of Demons";
            Background = 0;
            AllowTeleport = false;
            Petless = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Place("Heroic Archdemon Malphas", BossX, BossY);
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                Place("Heroic White Demon of the Abyss", (float)(BossX + DemonRing * Math.Cos(a)), (float)(BossY + DemonRing * Math.Sin(a)));
            }
        }

        private void Place(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
