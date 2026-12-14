using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.realm.worlds
{
    public class DavyJonesLocker : World
    {
        public const byte KeyFlag = 34;
        public const float PickupRange = 1.0f, OpenRange = 2.5f, LockRange = 5f, DavyRange = 25f;
        private static readonly string[] Words = { "purple", "green", "red", "yellow" };
        private static readonly uint[] Rings = { 0x675DD8, 0x5CCC57, 0xE54834, 0xEAC635 };
        private static readonly string[] DoorNames = { "GhostShip PurpleDoor", "GhostShip GreenDoor", "GhostShip RedDoor", "GhostShip YellowDoor" };
        private static readonly string[] LockNames = { "Purple Lock", "Green Lock", "Red Lock", "Yellow Lock" };

        private readonly int mapSeed;

        public DavyJonesLocker() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal DavyJonesLocker(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Davy Jones' Locker";
            SetMusic("Sunken");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal sealed class Door
        {
            public DavyJonesMapGenerator.Room Room;
            public int Colour;
            public Entity Lf, Rt, Lock;
            public bool Open;
            public long OpenedAt = -1;
        }

        internal DavyJonesMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }
        internal readonly List<Door> Doors = new List<Door>();
        internal readonly Entity[] Keys = new Entity[4];
        internal readonly bool[] Held = new bool[4];
        internal Entity Davy { get; private set; }
        internal bool DavyDead { get; private set; }
        private readonly HashSet<int> told = new HashSet<int>();
        internal int CopiesMade, LilWakes, SpiritWakes;

        internal long LilNearMs;
        internal long LilNear5Ms;

        internal static void CountNear(Entity e, int ms, bool within5)
        {
            var locker = e.Owner as DavyJonesLocker;
            if (locker == null || e.ObjectDesc?.ObjectId != "Lil' Ghost Pirate") return;
            locker.LilNearMs += ms;
            if (within5) locker.LilNear5Ms += ms;
        }

        internal static void CountWake(Entity e)
        {
            var locker = e.Owner as DavyJonesLocker;
            if (locker == null) return;
            if (e.ObjectDesc?.ObjectId == "Lil' Ghost Pirate") locker.LilWakes++;
            else locker.SpiritWakes++;
        }
        private int pendingKey = -1;
        private long pendingAt;

        protected override void Init()
        {
            DavyJonesMapGenerator.Summary summary;
            var map = DavyJonesMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (var o in summary.Objects)
            {
                var e = Add(o.Name, o.X, o.Y);
                if (o.Name == "Violent Spirit") e.Size = 120;
            }
            foreach (var r in summary.Rooms)
            {
                int c = DavyJonesMapGenerator.Colours.IndexOf(r.Colour);
                var t = r.DoorTiles();
                var d = new Door { Room = r, Colour = c };
                d.Lf = Add(DoorNames[c] + " Lf", t[0][0] + 0.5f, t[0][1] + 0.5f);
                d.Rt = Add(DoorNames[c] + " Rt", t[1][0] + 0.5f, t[1][1] + 0.5f);
                Doors.Add(d);
                if (r.HasKey) Keys[r.Key] = Add(DavyJonesMapGenerator.KeyNames[r.Key], r.KeyX, r.KeyY);
            }
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new DavyJonesLocker());
        }

        public override void Tick(RealmTime time)
        {
            if (Players != null && Layout != null)
            {
                TellNewcomers();
                StepKeys(time);
                StepDoors(time);
                StepDavy();
            }
            base.Tick(time);
        }

        private void TellNewcomers()
        {
            foreach (var p in Players.Values)
            {
                if (p.Client == null || !told.Add(p.Id)) continue;
                p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Global, Flag = KeyFlag, Text = "showKeyUI", A = 2 });
                for (int k = 0; k < 4; k++)
                    if (Held[k]) p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Global, Flag = KeyFlag, Text = Words[k], A = 3 });
            }
        }

        private void StepKeys(RealmTime time)
        {
            if (pendingKey >= 0 && time.tickTimes - pendingAt >= LogicTicker.ExaltTickMs)
            {
                if (Keys[pendingKey] != null && Keys[pendingKey].Owner == this) LeaveWorld(Keys[pendingKey]);
                pendingKey = -1;
            }
            for (int k = 0; k < 4; k++)
            {
                var key = Keys[k];
                if (Held[k] || key == null || key.Owner != this) continue;
                foreach (var p in Players.Values)
                {
                    if (p.HasConditionEffect(ConditionEffects.Dead) || p.Dist(key) > PickupRange) continue;
                    Take(k, key);
                    pendingAt = time.tickTimes;
                    break;
                }
            }
        }

        internal void Take(int k, Entity key)
        {
            Held[k] = true;
            pendingKey = k;
            BroadcastPacket(new TypedNotificationPacket { Type = NoticeType.Global, Flag = KeyFlag, Text = Words[k], A = 3 }, null);
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.NovaNoAoe,
                TargetId = key.Id,
                PosA = new Position { X = 1 },
                Color = new ARGB(Rings[k])
            }, null);
        }

        private void StepDoors(RealmTime time)
        {
            foreach (var d in Doors)
            {
                if (d.Open)
                {
                    if (d.OpenedAt >= 0 && time.tickTimes - d.OpenedAt >= LogicTicker.ExaltTickMs)
                    {
                        if (d.Lf.Owner == this) LeaveWorld(d.Lf);
                        if (d.Rt.Owner == this) LeaveWorld(d.Rt);
                        d.OpenedAt = -1;
                    }
                    continue;
                }
                bool key = Held[d.Colour];
                foreach (var p in Players.Values)
                {
                    if (p.HasConditionEffect(ConditionEffects.Dead)) continue;
                    if (key)
                    {
                        if (p.Dist(d.Lf) > OpenRange && p.Dist(d.Rt) > OpenRange) continue;
                        OpenDoor(d, time);
                        break;
                    }
                    if (d.Lock != null) break;
                    float lx = d.Room.LockX + 0.5f, ly = d.Room.LockY + 0.5f;
                    if ((p.X - lx) * (p.X - lx) + (p.Y - ly) * (p.Y - ly) > LockRange * LockRange) continue;
                    d.Lock = Add(LockNames[d.Colour], lx, ly);
                    SeenEverywhere.Add(d.Lock);
                    break;
                }
            }
        }

        internal void OpenDoor(Door d, RealmTime time)
        {
            d.Open = true;
            d.OpenedAt = time.tickTimes;
            if (d.Lock != null && d.Lock.Owner == this)
            {
                SeenEverywhere.Remove(d.Lock);
                LeaveWorld(d.Lock);
            }
        }

        private void StepDavy()
        {
            if (Davy != null || DavyDead || !Held[3]) return;
            foreach (var p in Players.Values)
            {
                float dx = p.X - Layout.BossSpotX, dy = p.Y - Layout.BossSpotY;
                if (dx * dx + dy * dy > DavyRange * DavyRange) continue;
                Davy = Add(DavyJonesMapGenerator.Boss, Layout.BossSpotX, Layout.BossSpotY);
                break;
            }
        }

        internal void DavyDied(Entity host)
        {
            if (DavyDead) return;
            DavyDead = true;
            float x = host.X, y = host.Y;
            Timers.Add(new WorldTimer(LogicTicker.ExaltTickMs, (w, t) => Add("Realm Portal", x, y)));
        }

        internal void GiveKey(int k)
        {
            if (Held[k]) return;
            var key = Keys[k];
            if (key != null && key.Owner == this) { Take(k, key); pendingAt = 0; }
            else
            {
                Held[k] = true;
                BroadcastPacket(new TypedNotificationPacket { Type = NoticeType.Global, Flag = KeyFlag, Text = Words[k], A = 3 }, null);
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
