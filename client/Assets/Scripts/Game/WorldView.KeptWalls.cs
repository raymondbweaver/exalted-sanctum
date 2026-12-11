using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {
        public const float KeepWallsPast = 15f;
        private readonly Dictionary<long, int> keptWalls = new Dictionary<long, int>();

        public void Drop(int id)
        {
            WorldObject o;
            if (objects.TryGetValue(id, out o) && o.Info != null && o.Info.IsWall && o.Info.Static
                && (o.Position - cullCenter).sqrMagnitude > KeepWallsPast * KeepWallsPast)
            {
                keptWalls[Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))] = id;
                return;
            }
            Remove(id);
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
// Last modified by raymond at 7:11 PM EST December 10th, 2026
