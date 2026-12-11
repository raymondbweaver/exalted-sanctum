namespace wServer.realm.setpieces
{
    internal class ElderLostLands : ISetPiece
    {
        public int Size
        {
            get { return 5; }
        }

        public void RenderSetPiece(World world, IntPoint pos)
        {
            Entity cube = Entity.Resolve(world.Manager, "New Lord of the Lost Lands");
            cube.Move(pos.X + 2.5f, pos.Y + 2.5f);
            world.EnterWorld(cube);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
