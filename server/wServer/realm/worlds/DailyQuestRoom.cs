using wServer.networking;

namespace wServer.realm.worlds
{
    public class DailyQuestRoom : World
    {
        public override bool IsPrivate { get { return true; } }
        public const string MAP = "wServer.realm.worlds.dailyquest.jm";

        public DailyQuestRoom(bool isLimbo)
        {
            Id = DAILY_QUEST_ID;
            Name = "Daily Quest Room";
            Background = 0;
            Difficulty = 0;
            AllowTeleport = false;
            IsLimbo = isLimbo;
            SetMusic("Whaity_Brise");
            SetRemovalMS(60 * 1000);
            SightRadius = 25;
        }

        protected override void Init()
        {
            if (IsLimbo) return;
            LoadMap(MAP, MapType.Json);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new DailyQuestRoom(false));
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
