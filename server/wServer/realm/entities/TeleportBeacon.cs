using System.Collections.Generic;

namespace wServer.realm.entities
{
    public class TeleportBeacon : StaticObject
    {
        public const float UnlockRange = 9f;
        private const int CheckMs = 500;
        private int sinceCheck;

        public TeleportBeacon(RealmManager manager, ushort objType)
            : base(manager, objType, null, false, false, false)
        {
        }

        public string Key
        {
            get
            {
                int x = (int)X, y = (int)Y;
                if (key == null || x != keyX || y != keyY) { keyX = x; keyY = y; key = x + ":" + y; }
                return key;
            }
        }
        private string key;
        private int keyX, keyY;

        protected override bool HasViewerStats { get { return true; } }

        protected override void ExportViewerStats(Player viewer, IDictionary<StatsType, object> stats)
        {
            stats[StatsType.BeaconUnlocked] = viewer.HasBeacon(Key) ? 1 : 0;
        }

        public override void Tick(RealmTime time)
        {
            sinceCheck += time.thisTickTimes;
            if (sinceCheck >= CheckMs && Owner != null)
            {
                sinceCheck = 0;
                foreach (var p in Owner.PlayersCollision.HitTest(X, Y, UnlockRange))
                {
                    var player = p as Player;
                    if (player != null && !player.HasBeacon(Key) && MathsUtils.DistSqr(X, Y, player.X, player.Y) <= UnlockRange * UnlockRange)
                        player.UnlockBeacon(this);
                }
            }
            base.Tick(time);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
