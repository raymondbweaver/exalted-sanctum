#region

using wServer.realm;

#endregion

namespace wServer.logic.transitions
{
    public class EntitiesNotExistsTransition : Transition
    {
        private readonly double dist;
        private readonly string[] childrens;

        public EntitiesNotExistsTransition(double dist, string targetState, params string[] childrens)
            : base(targetState)
        {
            this.dist = dist;
            this.childrens = childrens;
        }

        private ushort[] types;

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            if (types == null) types = new ushort[childrens.Length];
            for (int i = 0; i < childrens.Length; i++)
            {
                if (types[i] == 0) types[i] = host.Manager.GameData.IdToObjectType[childrens[i]];
                if (host.GetNearestEntity(dist, types[i]) != null) return false;
            }
            return true;
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
