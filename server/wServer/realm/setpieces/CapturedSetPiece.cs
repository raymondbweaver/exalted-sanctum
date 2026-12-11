using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.setpieces
{
    internal class CapturedSetPiece : ISetPiece
    {
        private readonly string boss, kind;

        public CapturedSetPiece(string piece, string kind = null)
        {
            boss = piece;
            this.kind = kind ?? piece;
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
            Entity e = Entity.Resolve(world.Manager, kind);
            e.Move((float) x, (float) y);
            world.EnterWorld(e);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
