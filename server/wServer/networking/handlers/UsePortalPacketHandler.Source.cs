using System.Runtime.CompilerServices;
using wServer.realm;
using wServer.realm.worlds;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static readonly ConditionalWeakTable<World, GameWorld> sourceRealm = new ConditionalWeakTable<World, GameWorld>();

        private static void RememberSource(World dungeon, World openedIn)
        {
            var realm = openedIn as GameWorld;
            if (dungeon == null || realm == null || dungeon.Manager != null) return;
            sourceRealm.Remove(dungeon);
            sourceRealm.Add(dungeon, realm);
        }

        internal static World ExitOf(World dungeon, RealmManager manager)
        {
            GameWorld realm;
            if (dungeon != null && sourceRealm.TryGetValue(dungeon, out realm))
            {
                while (realm.Closed && realm.Successor != null) realm = realm.Successor;
                if (!realm.Closed && !realm.Full && realm.Manager != null) return realm;
            }
            return manager.GetWorld(World.NEXUS_ID);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
