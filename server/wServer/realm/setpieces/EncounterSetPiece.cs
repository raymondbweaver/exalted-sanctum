namespace wServer.realm.setpieces
{
    internal class EncounterSetPiece : ISetPiece
    {
        private readonly string boss;

        public EncounterSetPiece(string boss)
        {
            this.boss = boss;
        }

        public int Size
        {
            get { return 5; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            Entity e = Entity.Resolve(world.Manager, boss);
            e.Move(pos.X + 2.5f, pos.Y + 2.5f);
            world.EnterWorld(e);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
