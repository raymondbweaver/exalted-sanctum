namespace wServer.realm.entities
{
    public partial class Player
    {
        private int sentWorldPlayers = -1;

        private void TickWorldPlayers()
        {
            int n = Owner?.PlayerCount ?? 0;
            if (n == sentWorldPlayers) return;
            sentWorldPlayers = n;
            UpdateCount++;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
