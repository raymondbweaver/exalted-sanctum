namespace wServer.realm.worlds
{
    public class NexusLimbo : World
    {
        public override bool TakesModifiers { get { return false; } }

        public NexusLimbo()
        {
            Id = NEXUS_LIMBO;
            Name = "Nexus Tutorial";
            Background = 0;
            Difficulty = 0;
            SetMusic("Nexus", "Nexus2", "Nexus3");
        }

        protected override void Init()
        {
            base.FromWorldMap(
                typeof (RealmManager).Assembly.GetManifestResourceStream("wServer.realm.worlds.NexusLimbo.wmap"));
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
