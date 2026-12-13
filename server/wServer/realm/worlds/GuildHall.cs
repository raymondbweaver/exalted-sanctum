using wServer.networking;

namespace wServer.realm.worlds
{
    public class GuildHall : World
    {
        public override bool TakesModifiers { get { return false; } }

        private static readonly string[] Maps =
        {
            "wServer.realm.worlds.ghall1.jm",
            "wServer.realm.worlds.ghall2.jm",
            "wServer.realm.worlds.ghall3.jm",
            "wServer.realm.worlds.ghall4.jm",
        };

        public string Guild { get; private set; }
        public int GuildLevel { get; private set; }

        public GuildHall(string guild, int upgrades)
        {
            Id = GUILD_ID;
            Guild = guild;
            GuildLevel = 1 + (upgrades < 0 ? 0 : upgrades >= Maps.Length ? Maps.Length - 1 : upgrades);
            Name = GuildLevel == 1 ? "Guild Hall" : "Guild Hall " + GuildLevel;
            Background = 0;
            Difficulty = 0;
            SetMusic("Guild Hall");
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
            SightRadius = ExtendedSightRadius;
        }

        protected override void Init()
        {
            LoadMap(Maps[GuildLevel - 1], MapType.Json);
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
