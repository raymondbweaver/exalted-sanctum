using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public class Shatters : World
    {
        public const string SHATTERSMAP = "wServer.realm.worlds.Shatters.jm";

        internal const string Monument = "Shatters Village Switch";
        internal const string WarpIdle = "Shatters Bridge Warp Point";
        internal const string WarpActive = "Shatters Bridge Warp Point Active";
        private const string Revealer = "Shatters Switch Revealer";
        private const string Sentinel = "shtrs Bridge Sentinel";
        private const float SentinelX = 255.5f, SentinelY = 272.5f, LandingX = 255.5f, LandingY = 319.5f;
        private const float OnwardX = 41.5f, OnwardY = 191.5f, OnwardWarpX = 255.5f, OnwardWarpY = 285.5f;
        private const int NoticeRgb = 0xCFAB82;
        private const int WarpShieldMs = 3000;

        internal const float ThroneX = 171.5f, ThroneY = 27.5f;
        private const int RoomLeft = 156, RoomRight = 186, RoomTop = 12, RoomBottom = 42, DoorLeft = 162, DoorRight = 180;
        private const string RoomFloor = "Dark Cobblestone";
        private bool throneSealed, throneFlooded;

        private readonly List<Entity> idleWarps = new List<Entity>();
        private readonly HashSet<int> onwardWarps = new HashSet<int>();
        private const int BridgeLeft = 251, BridgeRight = 259, BridgeTop = 301, BridgeBottom = 313;
        private int monuments, destroyed;
        private bool defeated;

        public Shatters()
        {
            Id = SHATTERS_ID;
            Name = "The Shatters";
            SetMusic("Shatters");
            Background = 0;
            AllowTeleport = false;
            SetRemovalMS(20 * 1000);
            FloorFillSight = true;
            Petless = true;
        }

        protected override void Init()
        {
            LoadMap(SHATTERSMAP, MapType.Json);
            monuments = Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Monument);
            Add("shtrs The Forgotten King", ThroneX, 9.5f);
        }

        public int MonumentsLeft { get { return monuments - destroyed; } }

        internal void MonumentDestroyed(Entity monument)
        {
            if (destroyed >= monuments) return;
            destroyed++;
            var warp = Add(WarpIdle, monument.X, monument.Y);
            idleWarps.Add(warp);
            Notice("Monument destroyed!", warp.Id);
            if (destroyed == monuments - 1)
                foreach (var last in Enemies.Values.Where(e => e != monument && e.ObjectDesc != null && e.ObjectDesc.ObjectId == Monument).ToList())
                    Add(Revealer, last.X, last.Y);
            if (destroyed < monuments) return;
            foreach (var idle in idleWarps)
            {
                Add(WarpActive, idle.X, idle.Y);
                LeaveWorld(idle);
            }
            idleWarps.Clear();
            foreach (var r in StaticObjects.Values.Concat<Entity>(Enemies.Values).Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Revealer).ToList())
                LeaveWorld(r);
            var sentinel = Add(Sentinel, SentinelX, SentinelY);
            Notice("Bridge open!", sentinel.Id);
        }

        internal void SentinelDefeated()
        {
            onwardWarps.Add(Add(WarpActive, OnwardWarpX, OnwardWarpY).Id);
            defeated = true;
            for (int y = BridgeTop; y <= BridgeBottom; y++) LayBridge(y, "Shatters Pure Evil Safe");
        }

        internal void SealDrawbridge()
        {
            Timers.Add(new WorldTimer(30100, (w, t) =>
            {
                for (int y = BridgeTop; y <= BridgeBottom && !defeated; y++) LayBridge(y, "Shatters Pure Evil");
            }));
            for (int y = BridgeBottom; y >= BridgeTop; y--)
            {
                int row = y;
                Timers.Add(new WorldTimer(35400 + (BridgeBottom - y) * 6000 / (BridgeBottom - BridgeTop), (w, t) =>
                {
                    if (!defeated) LayBridge(row, "Shatters Pure Evil Unwalkable");
                }));
            }
        }

        internal static bool InThroneRoom(Entity e) { return e.X >= RoomLeft && e.X < RoomRight + 1 && e.Y >= RoomTop && e.Y < RoomBottom + 1; }

        internal void SealThroneRoom(bool closed)
        {
            if (closed == throneSealed) return;
            throneSealed = closed;
            LayRow(RoomBottom + 1, DoorLeft, DoorRight, closed ? "Shatters Pure Evil Unwalkable" : RoomFloor);
        }

        internal void FloodThroneRoom(bool on)
        {
            if (on == throneFlooded) return;
            throneFlooded = on;
            var ground = on ? "Shatters Pure Evil" : RoomFloor;
            for (int y = RoomTop; y <= RoomBottom; y++)
                if (y < RoomTop + 2 || y > RoomBottom - 2) LayRow(y, RoomLeft, RoomRight, ground);
                else
                {
                    LayRow(y, RoomLeft, RoomLeft + 1, ground);
                    LayRow(y, RoomRight - 1, RoomRight, ground);
                }
        }

        private void LayBridge(int y, string ground) { LayRow(y, BridgeLeft, BridgeRight, ground); }

        private void LayRow(int y, int left, int right, string ground)
        {
            if (Map == null) return;
            ushort type = Manager.GameData.IdToTileType[ground];
            for (int x = left; x <= right; x++)
            {
                var tile = Map[x, y].Clone();
                tile.TileId = type;
                Map[x, y] = tile;
            }
        }

        internal bool Teleport(Entity warp, out float x, out float y, out bool shield)
        {
            x = y = 0;
            shield = false;
            var id = warp.ObjectDesc == null ? Manager.GameData.ObjectTypeToId[warp.ObjectType] : warp.ObjectDesc.ObjectId;
            if (id != WarpActive) return false;
            if (onwardWarps.Contains(warp.Id))
            {
                x = OnwardX; y = OnwardY;
                return true;
            }
            x = LandingX; y = LandingY;
            shield = true;
            return true;
        }

        internal static void Shield(Player player)
        {
            player.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invincible, DurationMS = WarpShieldMs });
            player.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = WarpShieldMs });
        }

        private void Notice(string text, int objectId)
        {
            foreach (var p in Players.Values)
                if (p.Client != null)
                    p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Behavior, Flag = 0x1a, Text = text, Extra = "", A = objectId, B = NoticeRgb });
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new Shatters());
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
