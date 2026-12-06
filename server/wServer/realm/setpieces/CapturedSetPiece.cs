using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.setpieces
{
    internal class CapturedSetPiece : ISetPiece
    {
        private readonly string boss;

        public CapturedSetPiece(string boss)
        {
            this.boss = boss;
        }

        public int Size
        {
            get { int size = RealmSetpieces.EncounterSize(boss); return size > 0 ? size : 5; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            double x, y;
            if (!RealmSetpieces.LayEncounter(world, boss, pos.X, pos.Y, out x, out y))
            {
                x = pos.X + 2.5;
                y = pos.Y + 2.5;
            }
            Entity e = Entity.Resolve(world.Manager, boss);
            e.Move((float) x, (float) y);
            world.EnterWorld(e);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
