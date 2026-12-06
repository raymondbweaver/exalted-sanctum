#region

using wServer.realm;
using wServer.realm.terrain;

#endregion

namespace wServer.logic.behaviors
{
    public class ChangeGroundOnDeath : Behavior
    {
        private readonly int dist;
        private readonly string[] groundToChange;
        private readonly string[] targetType;
        private readonly bool fromSpawn;

        public ChangeGroundOnDeath(string[] GroundToChange, string[] ChangeTo, int dist, bool fromSpawn = false)
        {
            groundToChange = GroundToChange;
            targetType = ChangeTo;
            this.dist = dist;
            this.fromSpawn = fromSpawn;
        }

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var dat = e.Host.Manager.GameData;
                var w = e.Host.Owner;
                var enemy = e.Host as wServer.realm.entities.Enemy;
                float cx = fromSpawn && enemy != null ? enemy.SpawnPoint.X : e.Host.X, cy = fromSpawn && enemy != null ? enemy.SpawnPoint.Y : e.Host.Y;
                var pos = new IntPoint((int)cx - (dist / 2), (int)cy - (dist / 2));
                if (w == null) return;
                for (int x = 0; x < dist; x++)
                {
                    for (int y = 0; y < dist; y++)
                    {
                        WmapTile tile = w.Map[x + pos.X, y + pos.Y].Clone();
                        if (groundToChange != null)
                        {
                            foreach (string type in groundToChange)
                            {
                                int r = Random.Next(targetType.Length);
                                if (tile.TileId == dat.IdToTileType[type])
                                {
                                    tile.TileId = dat.IdToTileType[targetType[r]];
                                    w.Map[x + pos.X, y + pos.Y] = tile;
                                }
                            }
                        }
                        else
                        {
                            int r = Random.Next(targetType.Length);
                            tile.TileId = dat.IdToTileType[targetType[r]];
                            w.Map[x + pos.X, y + pos.Y] = tile;
                        }
                    }
                }
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
