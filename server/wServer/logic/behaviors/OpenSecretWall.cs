using wServer.realm;

namespace wServer.logic.behaviors
{
    internal class OpenSecretWall : Behavior
    {

        private readonly int dx, dy;
        private readonly string wall;

        public OpenSecretWall(int dx, int dy, string wall)
        {
            this.dx = dx;
            this.dy = dy;
            this.wall = wall;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner;
            if (w == null) return;
            int x = (int)host.X + dx, y = (int)host.Y + dy;
            if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height) return;
            ushort type;
            if (!w.Manager.GameData.IdToObjectType.TryGetValue(wall, out type) || w.Map[x, y].ObjType != type) return;
            var open = w.Map[x, y].Clone();
            open.ObjType = 0;
            w.Map[x, y] = open;
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
