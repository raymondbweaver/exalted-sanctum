using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {

        public const string PlayerOnTopOption = "transparencyRenderOnTop";
        internal const float PlayerOnTopReach = 2f;

        private static readonly HashSet<string> PlayerOnTopSafeMaps = new HashSet<string>
        {
            "Nexus", "Vault", "Guild Hall", "Guild Hall 2", "Guild Hall 3", "Guild Hall 4", "Guild Hall 5", "Cloth Bazaar",
            "Nexus_Explanation", "Daily Quest Room", "Pet Yard", "Pet Yard 2", "Pet Yard 3", "Pet Yard 4", "Pet Yard 5", "Chess", "The Inner Workings",
        };

        public bool PlayerOnTopOff;

        public static bool PlayerOnTopSafeMap(string map) { return map != null && PlayerOnTopSafeMaps.Contains(map); }

        internal int PlayerOnTopOrder(Vector2 at, int order)
        {
            if (PlayerOnTopOff || !Options.Bool(PlayerOnTopOption, true)) return order;
            int top = order, cx = Mathf.FloorToInt(at.x), cy = Mathf.FloorToInt(at.y);
            for (int ty = cy - 2; ty <= cy + 2; ty++)
                for (int tx = cx - 2; tx <= cx + 2; tx++)
                {
                    long k = Key(tx, ty);
                    WorldObject joined;
                    Vector2 wall;
                    if (joinedWalls.TryGetValue(k, out joined)) wall = joined.Position;
                    else if (wallTiles.Contains(k)) wall = new Vector2(tx + 0.5f, ty + 0.5f);
                    else continue;
                    if ((wall - at).sqrMagnitude >= PlayerOnTopReach * PlayerOnTopReach) continue;
                    top = Mathf.Max(top, DepthOrder(ToWorld(wall)) + 1);
                }
            return top + 1;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
