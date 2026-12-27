﻿using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxCastle : World
    {
        public const string CastleMap = "wServer.realm.worlds.OryxCastle.jm";
        public const string InfestedMap = "wServer.realm.worlds.castle_infested.jm";
        public const string GuardianLeft = "Oryx Stone Guardian Left", GuardianRight = "Oryx Stone Guardian Right";

        public static string InfestedSetting = "true";
        public static bool InfestedOn => Season.InfestedAt(System.DateTime.UtcNow, InfestedSetting);

        public const float ColonyReach = 4.5f;
        public static readonly string[] Colonies = { "Infested pD Blob Colony", "Infested pD Pterasite Colony", "Infested pD Swarm Colony" };

        public const int PterasiteLeaveMs = 25700;
        public const float PterasiteReach = 15;

        private readonly bool infested;
        private ushort leftType, rightType, taskMasterType, colonyWallType, pterasiteType;
        private bool guardiansSeen, chamberOpened;
        private readonly Dictionary<int, Position> colonies = new Dictionary<int, Position>();
        private readonly HashSet<int> pterasiteColonies = new HashSet<int>();
        private readonly List<KeyValuePair<long, Position>> pterasitesLeave = new List<KeyValuePair<long, Position>>();

        public OryxCastle() : this(InfestedOn) { }

        public bool Infested { get { return infested; } }

        public OryxCastle(bool infested)
        {
            this.infested = infested;
            Name = "Oryx's Castle";
            Background = 0;
            AllowTeleport = false;
            SetMusic("Passage");
            FloorFillSight = true;
        }

        protected override void Init()
        {
            LoadMap(infested ? InfestedMap : CastleMap, MapType.Json);
            var types = Manager.GameData.IdToObjectType;
            string pre = infested ? "Infested " : "";
            leftType = types[pre + GuardianLeft];
            rightType = types[pre + GuardianRight];
            taskMasterType = types["Oryx Guardian TaskMaster"];
            suitType = types[pre + "Suit of Armor"];
            if (!infested) return;
            colonyWallType = types["Infested pD Blockade"];
            var colonyTypes = new HashSet<ushort>(Colonies.Select(n => types[n]));
            foreach (var e in Enemies.Values.Where(e => colonyTypes.Contains(e.ObjectType)))
                colonies[e.Id] = new Position { X = e.X, Y = e.Y };
            pterasiteType = types["pD Pterasite"];
            ushort pterasiteColonyType = types["Infested pD Pterasite Colony"];
            foreach (var e in Enemies.Values.Where(e => e.ObjectType == pterasiteColonyType))
                pterasiteColonies.Add(e.Id);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Enemies == null || Players == null || Players.Count == 0) return;
            foreach (var dead in colonies.Where(c => !Enemies.ContainsKey(c.Key)).ToList())
            {
                colonies.Remove(dead.Key);
                OpenColonyWall(dead.Value);
                if (pterasiteColonies.Remove(dead.Key))
                    pterasitesLeave.Add(new KeyValuePair<long, Position>(time.tickTimes + PterasiteLeaveMs, dead.Value));
            }
            foreach (var due in pterasitesLeave.Where(p => time.tickTimes >= p.Key).ToList())
            {
                pterasitesLeave.Remove(due);
                var spot = due.Value;
                foreach (var e in Enemies.Values.Where(e => e.ObjectType == pterasiteType && Math.Sqrt((e.X - spot.X) * (e.X - spot.X) + (e.Y - spot.Y) * (e.Y - spot.Y)) <= PterasiteReach).ToList())
                    LeaveWorld(e);
            }
            TickGuardians();
            TickJanus();
        }

        private void TickGuardians()
        {
            if (chamberOpened) return;
            bool any = Enemies.Values.Any(e => e.ObjectType == leftType || e.ObjectType == rightType);
            if (any) { guardiansSeen = true; return; }
            if (!guardiansSeen) return;
            chamberOpened = true;
            Entity at = Enemies.Values.FirstOrDefault(e => e.ObjectType == taskMasterType);
            var portal = Entity.Resolve(Manager, "Oryx's Chamber Portal");
            portal.Move(at != null ? at.X : 127.5f, at != null ? at.Y : 39.5f);
            EnterWorld(portal);
        }

        private void OpenColonyWall(Position at)
        {
            int r = (int)Math.Ceiling(ColonyReach);
            for (int y = (int)at.Y - r; y <= (int)at.Y + r; y++)
                for (int x = (int)at.X - r; x <= (int)at.X + r; x++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || Map[x, y].ObjType != colonyWallType) continue;
                    if (Math.Sqrt((x + .5 - at.X) * (x + .5 - at.X) + (y + .5 - at.Y) * (y + .5 - at.Y)) > ColonyReach) continue;
                    var open = Map[x, y].Clone();
                    open.ObjType = 0;
                    open.ObjectDesc = null;
                    Map[x, y] = open;
                }
        }
    }

    public class OryxChamber : World
    {
        public const int LockedPortalMs = 2 * 60 * 1000;
        public const string InfestedMap = "wServer.realm.worlds.chamber_infested.jm";
        public const float InfestedOryxX = 126.5f, InfestedOryxY = 129.5f;
        public const float InfestedCellarX = 125.5f, InfestedCellarY = 128.5f;

        private readonly bool infested;
        public bool Infested { get { return infested; } }
        private Enemy oryx;
        private float oryxX, oryxY;
        private bool cellarDropped;
        private readonly List<Position> alcoves = new List<Position>();

        public OryxChamber() : this(OryxCastle.InfestedOn) { }

        public OryxChamber(bool infested)
        {
            this.infested = infested;
            Name = "Oryx's Chamber";
            Background = 0;
            AllowTeleport = false;
            SetMusic("Heresy");
            FloorFillSight = true;
        }

        protected override void Init()
        {
            var types = Manager.GameData.IdToObjectType;
            if (infested)
            {
                LoadMap(InfestedMap, MapType.Json);
                oryx = Enemies.Values.FirstOrDefault(e => e.ObjectType == types["Infested Oryx the Mad God 1"]);
                if (oryx != null) oryx.Move(InfestedOryxX, InfestedOryxY);
                if (oryx != null) { oryxX = oryx.X; oryxY = oryx.Y; }
            }
            else LoadMap(WineCellar.ORYXCHAMBER, MapType.Json);
            foreach (var old in Enemies.Values.Where(e => e.ObjectType == types["Oryx the Mad God 2"]).ToList())
            {
                oryx = (Enemy)Entity.Resolve(Manager, "Oryx the Mad God 1");
                oryx.Move(oryxX = old.X, oryxY = old.Y);
                LeaveWorld(old);
                EnterWorld(oryx);
            }
            ushort nexusPortal;
            if (types.TryGetValue("Portal to Nexus", out nexusPortal))
                foreach (var p in StaticObjects.Values.Where(o => o.ObjectType == nexusPortal))
                    alcoves.Add(new Position { X = p.X, Y = p.Y });
        }

        public override void SpawnEntity(Entity entity)
        {
            base.SpawnEntity(entity);
            if (!(entity is Player) || alcoves.Count == 0) return;
            int pick = wServer.logic.Behavior.Random.Next(alcoves.Count + 1);
            if (pick < alcoves.Count) entity.Move(alcoves[pick].X, alcoves[pick].Y + 1);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (oryx == null || cellarDropped || Enemies == null || Players == null || Players.Count == 0) return;
            if (Enemies.ContainsKey(oryx.Id)) { oryxX = oryx.X; oryxY = oryx.Y; return; }
            cellarDropped = true;
            var portal = (Portal)Entity.Resolve(Manager, "Locked Wine Cellar Portal");
            portal.Usable = false;
            if (infested) portal.Move(InfestedCellarX, InfestedCellarY);
            else portal.Move(oryxX, oryxY);
            portal.Open(LockedPortalMs);
            EnterWorld(portal);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
