using wServer.networking;

namespace wServer.realm.worlds
{
    public class Kitchen : World
    {
        public Kitchen()
        {
            Name = "Kitchen";
            Background = 0;
            Difficulty = 1;
            SetMusic("Undead Lair");
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap("wServer.realm.worlds.Kitchen.wmap", MapType.Wmap);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Kitchen());
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
