using wServer.networking;

namespace wServer.realm.worlds
{
    public class Tutorial : World
    {
        public override bool TakesModifiers { get { return false; } }

        public Tutorial(bool isLimbo)
        {
            Id = TUT_ID;
            Name = "Tutorial";
            Background = 0;
            Difficulty = 0;
            IsLimbo = isLimbo;
            SetMusic("Overworld");
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            if (!IsLimbo)
                base.FromWorldMap(
                    typeof (RealmManager).Assembly.GetManifestResourceStream("wServer.realm.worlds.Tutorial.wmap"));
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Tutorial(false));
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
