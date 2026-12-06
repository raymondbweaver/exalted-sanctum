namespace wServer.realm.setpieces
{
    internal interface ISetPiece
    {
        int Size { get; }
        void RenderSetPiece(World world, IntPoint pos);
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
