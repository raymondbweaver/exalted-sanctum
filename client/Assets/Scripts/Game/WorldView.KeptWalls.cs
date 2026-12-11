using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        public const int KeepWallsPast = 14;
        private readonly Dictionary<long, int> keptWalls = new Dictionary<long, int>();

        public void Drop(int id, Vector2 from)
        {
            WorldObject o;
            if (objects.TryGetValue(id, out o) && o.Info != null && o.Info.IsWall && o.Info.Static && PastKeepCircle(o.Position, from))
            {
                keptWalls[Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))] = id;
                return;
            }
            Remove(id);
        }

        private static bool PastKeepCircle(Vector2 at, Vector2 from)
        {
            int dx = Mathf.FloorToInt(at.x) - Mathf.FloorToInt(from.x), dy = Mathf.FloorToInt(at.y) - Mathf.FloorToInt(from.y);
            return dx * dx + dy * dy > KeepWallsPast * KeepWallsPast;
        }

        private void DropKeptWall(long k)
        {
            int id;
            if (keptWalls.TryGetValue(k, out id)) { keptWalls.Remove(k); Remove(id); }
        }

        private void ForgetKeptWall(WorldObject o)
        {
            long k = Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
            int id;
            if (keptWalls.TryGetValue(k, out id) && id == o.Id) keptWalls.Remove(k);
        }

    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
