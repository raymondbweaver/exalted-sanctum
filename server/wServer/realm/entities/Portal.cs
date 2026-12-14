using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    public class Portal : StaticObject
    {
        public Portal(RealmManager manager, ushort objType, int? life)
            : base(manager, objType, life, false, true, false)
        {
            Usable = true;
            Descriptor = manager.GameData.Portals[objType];
            Name = manager.GameData.Portals[objType].DisplayId;
            Size = Descriptor.Size;
        }

        public PortalDesc Descriptor { get; set; }
        public bool Usable { get; set; }
        public World WorldInstance { get; set; }
        public db.DungeonModifiers Modifiers
        {
            get { return modifiers; }
            set { modifiers = value ?? db.DungeonModifiers.None; UpdateCount++; }
        }
        db.DungeonModifiers modifiers = db.DungeonModifiers.None;
        public string FolderMap { get; set; }

        int lifetimeMs, closesAt, openedAt;
        object openedBox;
        int difficulty;
        object difficultyBox;
        bool closeTimed;

        public int LeftMs { get { return lifetimeMs > 0 ? Math.Max(0, closesAt - LogicTicker.ServerMs) : 0; } }

        public bool Closed { get { return (lifetimeMs > 0 && LeftMs <= 0) || (WorldInstance != null && (WorldInstance.Quarantined || (WorldInstance.Manager == null && !WorldInstance.Building))); } }

        public void Open(int ms)
        {
            lifetimeMs = ms;
            closesAt = LogicTicker.ServerMs + ms;
            openedAt = (int) DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            UpdateCount++;
            if (Owner != null) TimeClose(Owner);
        }

        public override void Init(World owner)
        {
            base.Init(owner);
            if (lifetimeMs > 0) TimeClose(owner);
        }

        private void TimeClose(World world)
        {
            if (closeTimed) return;
            closeTimed = true;
            int left = LeftMs;
            world.Timers.Add(new WorldTimer(Math.Max(1, left), (w, t) => { if (Owner == w) w.LeaveWorld(this); }));
            for (int before = 5000; before >= 1000; before -= 1000)
                Warn(world, left - before, 1f);
            for (int before = 1000; before > 0; before -= 200)
                Warn(world, left - before, 0.2f);
        }

        private void Warn(World world, int inMs, float period)
        {
            if (inMs < 0) return;
            world.Timers.Add(new WorldTimer(Math.Max(1, inMs), (w, t) =>
            {
                if (Owner != w) return;
                var flash = new ShowEffectPacket
                {
                    EffectType = EffectType.Flashing, TargetId = Id, PosA = new Position { X = period, Y = 1 }, Color = new ARGB(0xff000000)
                };
                foreach (var p in w.Players.Values)
                    if (p.Client != null && p.DistSqr(this) <= World.ExtendedSightRadius * World.ExtendedSightRadius)
                        p.Client.SendPacket(flash);
            }));
        }

        public static bool IsExit(ushort type)
        {
            return type == 0x0703 || type == 0x0704 || type == 0x070d || type == 0x070e || type == 0x0d40 || type == 0x071d;
        }

        public void MarkOpened(DateTime utc)
        {
            openedAt = (int) new DateTimeOffset(utc).ToUnixTimeSeconds();
            UpdateCount++;
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.PortalUsable] = StatBox.Int(Usable ? 1 : 0);
            if (difficulty <= 0) difficulty = Math.Max(WorldLimits.DifficultyOfName(Descriptor.DungeonName), WorldLimits.DifficultyOfName(WorldInstance?.Name));
            if (difficulty > 0) stats[StatsType.PortalDifficulty] = difficultyBox ?? (difficultyBox = difficulty);
            if (modifiers.Text.Length > 0) stats[StatsType.DungeonModifiers] = modifiers.Text;
            if (openedAt > 0) stats[StatsType.PortalOpenedAt] = openedBox != null && (int) openedBox == openedAt ? openedBox : (openedBox = openedAt);
            base.ExportStats(stats);
        }

        public override void Tick(RealmTime time)
        {
            if (Owner != null && Closed)
            {
                Owner.LeaveWorld(this);
                return;
            }
            base.Tick(time);
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return false;
        }

        public bool Opened { get { return lifetimeMs > 0 || FolderMap != null; } }

        internal Portal CopyForSwap()
        {
            var copy = new Portal(Manager, ObjectType, null) { Usable = Usable, WorldInstance = WorldInstance, FolderMap = FolderMap, Name = Name, Size = Size };
            copy.modifiers = modifiers;
            copy.lifetimeMs = lifetimeMs;
            copy.closesAt = closesAt;
            copy.openedAt = openedAt;
            return copy;
        }

        public Portal Unlock(string dungeonName)
        {
            PortalDesc desc = Manager.GameData.Portals[0x0700];
            var portal = new Portal(Manager, desc.ObjectType, desc.TimeoutTime * 1000);
            portal.Move(X, Y);
            portal.Usable = true;
            Owner.EnterWorld(portal);
            Owner.LeaveWorld(this);
            return portal;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
