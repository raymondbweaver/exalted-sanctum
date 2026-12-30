using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class MountainTemple : DungeonWorld
    {
        private readonly int mapSeed;

        public MountainTemple() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal MountainTemple(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Mountain Temple";
            SetMusic("Daimyo");
            Background = 0;
            Difficulty = 6;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal MountainTempleMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }

        private sealed class Lantern
        {
            public Entity Opener, Lit, Revealer;
            public double X, Y;
        }

        private readonly List<Lantern> lanterns = new List<Lantern>();
        private readonly List<Entity> hallFlames = new List<Entity>();

        internal Entity Daichi { get; private set; }
        internal Entity Chest { get; private set; }
        internal bool Sealed { get; private set; }
        internal bool DaichiDead { get; private set; }
        internal bool TreasureOpen { get; private set; }
        internal bool StudyOpen { get; private set; }
        internal int Lit { get { return lanterns.Count(l => l.Lit != null); } }
        internal int Lanterns { get { return lanterns.Count; } }
        internal int Revealers { get { return lanterns.Count(l => l.Revealer != null); } }

        protected override void Init()
        {
            MountainTempleMapGenerator.Summary summary;
            var map = MountainTempleMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var t in summary.Things)
            {
                Entity e = Add(t.Name, t.X, t.Y);
                if (t.Name == MountainTempleMapGenerator.Boss) Daichi = e;
                if (t.Name == MountainTempleMapGenerator.Chest) Chest = e;
                if (t.Name == MountainTempleMapGenerator.Lantern) lanterns.Add(new Lantern { Opener = e, X = t.X, Y = t.Y });
                if (t.Name == Flame && InHall((int)t.X, (int)t.Y)) hallFlames.Add(e);
            }
            foreach (var t in summary.Crew) Add(t.Name, t.X, t.Y);
            mechanism = Add(Mechanism, Layout.FinishX + 43.5, Layout.FinishY + 12.5);
            Chest?.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
        }

        private const string Flame = "Lantern Flicker", Mechanism = "Troom helper";
        internal const string StudyLine = "The door to Daichi's private study is opened.";
        internal const int StudyAfterMs = 5000, OpenAfterMs = 400;

        private Entity mechanism;
        private int sealMs = -1, openMs = -1, studyMs = -1;
        private double daichiX, daichiY;

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            int ms = time.thisTickTimes;
            TickSeal(ms);
            if (Daichi != null && !DaichiDead)
            {
                if (Daichi.Owner == this) { daichiX = Daichi.X; daichiY = Daichi.Y; }
                else
                {
                    DaichiDead = true;
                    openMs = OpenAfterMs;
                    Add("Realm Portal", daichiX, daichiY);
                }
            }
            if (openMs > 0 && (openMs -= ms) <= 0) OpenAfterDaichi();
            TickLanterns();
            if (studyMs > 0 && (studyMs -= ms) <= 0) OpenStudy();
        }

        private static readonly int[] SealAtMs = { 1500, 2200, 3600 };
        private readonly Dictionary<int[], WmapTile> sealedTiles = new Dictionary<int[], WmapTile>();
        private int sealStep;

        internal void Seal()
        {
            if (Sealed || DaichiDead) return;
            Sealed = true;
            sealMs = 0;
        }

        private void TickSeal(int ms)
        {
            if (sealMs < 0) return;
            sealMs += ms;
            while (sealStep < SealAtMs.Length && sealMs >= SealAtMs[sealStep]) FillHall(sealStep++);
            if (sealStep >= SealAtMs.Length) sealMs = -1;
        }

        private bool InHall(int x, int y)
        {
            int c = x - Layout.FinishX, r = y - Layout.FinishY;
            if (c < MountainTempleMapGenerator.SealLeft || c > MountainTempleMapGenerator.SealRight || r < MountainTempleMapGenerator.SealTop || r > MountainTempleMapGenerator.SealBottom) return false;
            bool side = c == MountainTempleMapGenerator.SealLeft || c == MountainTempleMapGenerator.SealRight;
            return !side || r > MountainTempleMapGenerator.SealTop && r < MountainTempleMapGenerator.SealBottom;
        }

        private void FillHall(int step)
        {
            if (step == 0)
            {
                foreach (var f in hallFlames) if (f.Owner == this) LeaveWorld(f);
                hallFlames.Clear();
            }
            int left = Layout.FinishX + MountainTempleMapGenerator.SealLeft + step, right = Layout.FinishX + MountainTempleMapGenerator.SealRight - step;
            for (int y = Layout.FinishY + MountainTempleMapGenerator.SealTop; y <= Layout.FinishY + MountainTempleMapGenerator.SealBottom; y++)
                for (int x = left; x <= right; x++)
                {
                    if (step < SealAtMs.Length - 1 && x != left && x != right || !InHall(x, y)) continue;
                    sealedTiles[new[] { x, y }] = Map[x, y];
                    SetWall(x, y);
                    foreach (var p in Players.Values.Where(p => (int)p.X == x && (int)p.Y == y).ToArray())
                        p.Client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
                }
        }

        private void SetWall(int x, int y)
        {
            ushort wall = Manager.GameData.IdToObjectType[MountainTempleMapGenerator.Shut];
            var t = Map[x, y].Clone();
            t.ObjType = wall;
            t.ObjId = GetNextEntityId();
            t.ObjectDesc = Manager.GameData.ObjectDescs[wall];
            Map[x, y] = t;
        }

        private void OpenAfterDaichi()
        {
            sealMs = -1;
            Sealed = false;
            foreach (var kv in sealedTiles)
            {
                var t = kv.Value.Clone();
                if (t.ObjType != 0) t.ObjId = GetNextEntityId();
                Map[kv.Key[0], kv.Key[1]] = t;
            }
            if (sealedTiles.Count > 0)
                foreach (var t in Layout.Things)
                    if (t.Name == Flame && InHall((int)t.X, (int)t.Y)) hallFlames.Add(Add(Flame, t.X, t.Y));
            sealedTiles.Clear();
            OpenDoor(MountainTempleMapGenerator.TreasureDoorX);
            TreasureOpen = true;
            foreach (var l in lanterns)
                if (l.Lit == null)
                {
                    l.Revealer = Add("Lantern Revealer", l.X, l.Y);
                    SeenEverywhere.Add(l.Revealer);
                }
        }

        private void OpenDoor(int column)
        {
            for (int r = MountainTempleMapGenerator.DoorTop; r <= MountainTempleMapGenerator.DoorBottom; r++)
                RemoveAt(Layout.FinishX + column, Layout.FinishY + r, MountainTempleMapGenerator.Shut);
        }

        private void TickLanterns()
        {
            foreach (var l in lanterns)
            {
                if (l.Lit != null) continue;
                var opener = l.Opener as Enemy;
                if (opener != null && opener.Owner == this && opener.HP >= opener.MaxHP) continue;
                if (l.Opener.Owner == this) LeaveWorld(l.Opener);
                if (l.Revealer != null)
                {
                    SeenEverywhere.Remove(l.Revealer);
                    if (l.Revealer.Owner == this) LeaveWorld(l.Revealer);
                    l.Revealer = null;
                }
                l.Lit = Add("Lantern On", l.X, l.Y);
                BroadcastPacket(new PlaySoundPacket { OwnerId = l.Lit.Id, SoundId = 0 }, null);
                if (Lit == lanterns.Count) studyMs = StudyAfterMs;
            }
        }

        private void OpenStudy()
        {
            StudyOpen = true;
            OpenDoor(MountainTempleMapGenerator.StudyDoorX);
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (mechanism.ObjectDesc.DisplayId ?? mechanism.ObjectDesc.ObjectId),
                ObjectId = mechanism.Id, Stars = -1, BubbleTime = 0, Recipient = "", Text = StudyLine, CleanText = ""
            }, null);
            Chest?.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
