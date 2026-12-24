using System;
using System.Collections.Generic;
using System.IO;
using ExaltedSanctum.Protocol;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public abstract class DungeonWorld : World
    {
        protected void FromGenerated(JmMap map)
        {
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        internal Entity Add(string name, double x, double y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
        }

        internal void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

        internal bool PlayerNear(Entity host, double reach)
        {
            if (host == null || host.Owner != this) return false;
            foreach (var p in Players.Values)
                if (Math.Sqrt(Math.Pow(p.X - host.X, 2) + Math.Pow(p.Y - host.Y, 2)) <= reach) return true;
            return false;
        }

        protected bool TileHas(int x, int y, string name)
        {
            ushort type;
            return Manager.GameData.IdToObjectType.TryGetValue(name, out type) && Map[x, y].ObjType == type;
        }

        protected void RemoveAt(int x, int y, string name)
        {
            if (!TileHas(x, y, name)) return;
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            open.ObjectDesc = null;
            Map[x, y] = open;
        }

        internal SortedDictionary<string, int> Alive()
        {
            var alive = new SortedDictionary<string, int>();
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null || e.ObjectDesc.Class == "Wall") continue;
                string id = e.ObjectDesc.ObjectId;
                int n;
                alive.TryGetValue(id, out n);
                alive[id] = n + 1;
            }
            return alive;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
