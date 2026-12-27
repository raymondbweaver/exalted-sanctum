namespace wServer.realm.worlds
{
    public class CourtOfOryx : World
    {
        public const string MAP = "wServer.realm.worlds.courtoforyx.jm";

        internal static readonly (string Portal, float X, float Y)[] Doors =
        {
            ("High Tech Terror Portal", 5.5f, 2.5f), ("Lair of Shaitan Portal", 3.5f, 4.5f), ("Cnidarian Reef Portal", 7.5f, 4.5f),
            ("Puppet Encore Portal", 4.5f, 6.5f), ("Secluded Thicket Portal", 6.5f, 6.5f)
        };

        public CourtOfOryx()
        {
            Name = "Court of Oryx";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var d in Doors) Put(d.Portal, d.X, d.Y);
            Put("Craig, Intern of the Mad God", 5.5f, 10.5f);
        }

        private void Put(string id, float x, float y)
        {
            var e = Entity.Resolve(Manager, id);
            e.Move(x, y);
            EnterWorld(e);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
