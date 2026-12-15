using System.IO;

namespace wServer.realm.worlds
{
    public class Test : World
    {
        protected override bool TakesPromotedMap { get { return false; } }
        public override bool IsPrivate { get { return true; } }

        private readonly byte[] wmap;

        public Test(byte[] wmap = null)
        {
            this.wmap = wmap;
            Id = TEST_ID;
            Name = "Editor";
            Background = 0;
            Difficulty = 5;
            IsLimbo = wmap == null;
            SetMusic("Island");
            SetRemovalMS(10 * 60 * 1000);
        }

        protected override void Init()
        {
            if (wmap != null) FromWorldMap(new MemoryStream(wmap));
        }
    }
}
// Last modified by raymond at 7:59 PM EST December 14th, 2026
