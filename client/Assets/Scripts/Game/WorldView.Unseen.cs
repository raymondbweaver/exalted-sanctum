using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class WorldView
    {

        public System.Func<int, bool> QuestShown;

        private void CheckUnseen(WorldObject o)
        {
            bool unseen = HidesOffSight(o) && !SquareDrawn(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
            if (unseen == o.Unseen) return;
            o.Unseen = unseen;
            if (!o.Culled) SetShown(o, !o.Dead && !unseen);
        }

        private bool HidesOffSight(WorldObject o)
        {
            var i = o.Info;
            if (i == null || !(i.IsEnemy || i.Class == "Container") || i.Encounter) return false;
            if (Minimap.KeptOnEdge(i.MiniIcon)) return false;
            return QuestShown == null || !QuestShown(o.Id);
        }

        private bool SquareDrawn(int x, int y)
        {
            if (!sightRan) return true;
            var c = SightChunkAt(x, y, false);
            return c != null && c.Shown[SightIndex(x, y)] >= ShownPlain;
        }

    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
