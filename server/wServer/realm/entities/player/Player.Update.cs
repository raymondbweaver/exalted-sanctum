using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.terrain;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int RADIUS = 15;

        int Radius { get { var w = Owner; return w != null ? Math.Max(w.SightRadius, ViewRadius) : RADIUS; } }

        int mapWidth, mapHeight;

        HashSet<Entity> clientEntities = new HashSet<Entity>();
        internal bool HasOnClient(Entity e) { return clientEntities.Contains(e); }
        struct SentStatic { public int ObjId; public ushort ObjType; public string Name; }
        readonly Dictionary<IntPoint, SentStatic> clientStatic = new Dictionary<IntPoint, SentStatic>(new IntPointComparer());
        List<IntPoint> SightTiles = new List<IntPoint>();

        bool sightIsCircle = true;
        int sightCX, sightCY;
        readonly HashSet<IntPoint> sightFillSet = new HashSet<IntPoint>(new IntPointComparer());
        readonly List<IntPoint> fillTiles = new List<IntPoint>();
        readonly HashSet<IntPoint> fillFloor = new HashSet<IntPoint>(new IntPointComparer());
        readonly Queue<IntPoint> fillQueue = new Queue<IntPoint>();
        int fillX = int.MinValue, fillY, fillDelay;

        int SightInner
        {
            get
            {
                var w = Owner;
                if (w == null) return RADIUS;
                return w.SightRadius < World.ExtendedSightRadius && !w.LineSight ? w.SightRadius : Radius;
            }
        }
        int circleRadius = RADIUS;
        bool ringOn;
        readonly List<IntPoint> ringTiles = new List<IntPoint>();
        readonly HashSet<IntPoint> ringSet = new HashSet<IntPoint>(new IntPointComparer());
        readonly HashSet<IntPoint> ringFloor = new HashSet<IntPoint>(new IntPointComparer());
        byte[] ringClosed;

        bool SightContains(int x, int y)
        {
            if (sightIsCircle)
            {
                int dx = x - sightCX, dy = y - sightCY;
                return dx * dx + dy * dy <= circleRadius * circleRadius || ringOn && ringSet.Contains(new IntPoint(x, y));
            }
            return sightFillSet.Contains(new IntPoint(x, y));
        }

        bool TileSent(int x, int y)
        {
            var w = Owner;
            if (w == null || tiles == null || x < 0 || y < 0 || x >= tiles.Width || y >= tiles.Height) return false;
            return tiles[x, y] != 0 && w.Map[x, y].TileId != 0xff;
        }

        bool LeftSight(Entity e)
        {
            if (!sightIsCircle) return !SightContains((int)e.X, (int)e.Y) && !Touches(fillFloor, (int)e.X, (int)e.Y);
            int keep = circleRadius + 1;
            if (MathsUtils.DistSqr(e.X, e.Y, X, Y) <= keep * keep) return false;
            return !ringOn || !ringSet.Contains(new IntPoint((int)e.X, (int)e.Y)) && !Touches(ringFloor, (int)e.X, (int)e.Y);
        }

        bool OverGround(Entity e)
        {
            if (sightIsCircle) return true;
            var map = Owner.Map;
            int x = (int)e.X, y = (int)e.Y;
            return x >= 0 && y >= 0 && x < map.Width && y < map.Height && map[x, y].TileId != 0xff;
        }

        static bool Touches(HashSet<IntPoint> floor, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (floor.Contains(new IntPoint(x + dx, y + dy))) return true;
            return false;
        }

        private void AddNewEntities(HashSet<Entity> into)
        {
            var w = Owner;
            if (w.PlayersVersion != seenPlayersVersion || playerDropped || w.Hidden != null)
            {
                seenPlayersVersion = w.PlayersVersion;
                playerDropped = false;
                foreach (var i in w.Players)
                {
                    if (HiddenFrom(i.Value)) continue;
                    if (clientEntities.Add(i.Value))
                        into.Add(i.Value);
                }
            }
            foreach (Entity i in Owner.PlayersCollision.HitTest(X, Y, Radius))
            {
                TickProfile.EntitiesVisited++;
                if (!World.OnPlayerSide(i) && !(i is Pet && SightContains((int)i.X, (int)i.Y))) continue;
                Bring(i, into);
            }
            foreach (Entity i in Owner.EnemiesCollision.HitTest(X, Y, Radius))
            {
                TickProfile.EntitiesVisited++;
                var owners = (i as Container)?.BagOwners;
                if (owners?.Length > 0 && Array.IndexOf(owners, AccountId) == -1)
                    continue;

                if ((SightContains((int)i.X, (int)i.Y) && OverGround(i)) || (Owner.SeenPastFloorFill(i) && !PastSightCircle((int)i.X, (int)i.Y)))
                    Bring(i, into);
            }
            foreach (Entity i in Owner.PetsCollision.HitTest(X, Y, Radius))
            {
                TickProfile.EntitiesVisited++;
                if (SightContains((int)i.X, (int)i.Y))
                    Bring(i, into);
            }
            if (questEntity != null && questEntity.Owner != null && !Withheld(questEntity) && clientEntities.Add(questEntity))
                into.Add(questEntity);
            foreach (var e in Owner.SeenEverywhere)
                if (e.Owner != null && !Withheld(e) && clientEntities.Add(e))
                    into.Add(e);
            foreach (var b in Owner.BeaconArray)
                if (SeesFromAfar(b) && !Withheld(b) && clientEntities.Add(b))
                    into.Add(b);
        }

        void Bring(Entity i, HashSet<Entity> into)
        {
            if (!clientEntities.Add(i)) return;
            if (DroppedAtOnce(i)) clientEntities.Remove(i);
            else into.Add(i);
        }

        bool HiddenFrom(Entity e) { var p = e as Player; return p != null && p.isNotVisible && p != this || Withheld(e); }

        private static int addedAndRemovedSaid;

        bool DroppedAtOnce(Entity e)
        {
            if (e.Owner == null || HiddenFrom(e)) return true;
            if (e is Player || e == questEntity || Owner.SeenEverywhere.Contains(e)) return false;
            var st = e as StaticObject;
            if (st != null && st.Static) return PastSightCircle((int)e.X, (int)e.Y);
            return LeftSight(e) && !SeesFromAfar(e) && !KeptForShot(e);
        }

        private void Drop(int id) { if (dropIds.Add(id)) dropList.Add(id); }
        private int seenPlayersVersion = -1;
        private bool playerDropped;
        private readonly HashSet<int> dropIds = new HashSet<int>();
        private readonly List<int> dropList = new List<int>();
        private void CollectRemovedEntities()
        {
            foreach (Entity i in clientEntities)
            {
                var player = i as Player;
                if (player != null)
                {
                    if (player.Owner == null || HiddenFrom(player)) Drop(player.Id);
                    continue;
                }
                if (Withheld(i)) { Drop(i.Id); continue; }
                var st = i as StaticObject;
                bool isStatic = st != null && st.Static;
                if (isStatic && i != questEntity && !Owner.SeenEverywhere.Contains(i) && PastSightCircle((int)i.X, (int)i.Y))
                    Drop(i.Id);
                else if (!isStatic && i != questEntity && LeftSight(i) && !SeesFromAfar(i) && !Owner.SeenEverywhere.Contains(i) && !KeptForShot(i))
                    Drop(i.Id);
                else if (i.Owner == null)
                    Drop(i.Id);
            }
        }

        void GetNewStatics(List<IntPoint> area, List<ObjectDef> ret)
        {
            var hidden = Owner.Hidden;
            foreach (var i in area)
            {
                int x = i.X;
                int y = i.Y;

                if (x < 0 || x >= mapWidth || y < 0 || y >= mapHeight)
                    continue;
                if (hidden != null && hidden.At(x, y)) continue;

                var tile = Owner.Map[x, y];
                if (tile.ObjId != 0 && tile.ObjType != 0 && clientStatic.TryAdd(i, new SentStatic { ObjId = tile.ObjId, ObjType = tile.ObjType, Name = tile.Name }))
                    ret.Add(tile.ToDef(x, y));
            }
        }

        bool PastSightCircle(int x, int y)
        {
            int dx = x - (int)X, dy = y - (int)Y;
            return dx * dx + dy * dy > Radius * Radius;
        }

        void GetRemovedStatics(List<IntPoint> left, List<int> changed)
        {
            removedSquares.Clear();
            foreach (var kv in clientStatic)
            {
                var i = kv.Key;
                var was = kv.Value;
                var tile = Owner.Map[i.X, i.Y];
                if (!Owner.KeepSentWalls && PastSightCircle(i.X, i.Y)) left.Add(i);
                else if (tile.ObjType != was.ObjType || tile.ObjId != was.ObjId || tile.Name != was.Name) changed.Add(was.ObjId);
                else continue;
                removedSquares.Add(i);
            }
            leftIds.Clear();
            foreach (var i in left) leftIds.Add(clientStatic[i].ObjId);
            foreach (var i in removedSquares) clientStatic.Remove(i);
        }
        readonly List<IntPoint> removedSquares = new List<IntPoint>();
        readonly List<int> leftIds = new List<int>(), changedStatics = new List<int>();

        int lastScanX = -1, lastScanY = -1, mapScanDelay, lastScanVersion = -1;
        terrain.Wmap scannedMap; int scannedVersion, scannedRadius, scannedX, scannedY; SentTiles scannedTiles;
#pragma warning disable CS0414
        bool enteredOnly;
#pragma warning restore CS0414
        readonly HashSet<Entity> updateSent = new HashSet<Entity>();
        readonly List<UpdatePacket.TileData> scanTiles = new List<UpdatePacket.TileData>();
        Predicate<Entity> droppedMatch;
        readonly List<ObjectDef> newStaticsList = new List<ObjectDef>();
        readonly List<IntPoint> removeStaticsList = new List<IntPoint>();

        bool ScanSquare(Wmap map, IntPoint i, List<UpdatePacket.TileData> list)
        {
            TickProfile.TilesScanned++;
            int x = i.X;
            int y = i.Y;

            WmapTile tile;
            if (x < 0 || x >= mapWidth ||
                y < 0 || y >= mapHeight ||
                !WmapTile.NeedsSend(tiles[x, y], (tile = map[x, y]).UpdateCount)) return false;
            bool neverSent = tiles[x, y] == 0;
            tiles[x, y] = tile.UpdateCount;
            if (tile.TileId == 0xff && neverSent) return false;
            list.Add(new UpdatePacket.TileData()
            {
                X = (short)x,
                Y = (short)y,
                Tile = (Tile)tile.TileId
            });
            return true;
        }
        internal void SendUpdate(bool newTick)
        {
            long u0 = System.Diagnostics.Stopwatch.GetTimestamp(), a0 = TickJitter.Allocated();
            try { SendUpdateCore(newTick); }
            finally { TickProfile.UpdateTotal += System.Diagnostics.Stopwatch.GetTimestamp() - u0; TickProfile.AllocUpdate += TickJitter.Allocated() - a0; }
        }

        private void SendUpdateCore(bool newTick)
        {
            if (Owner == null || client.Stage == networking.ProtocalStage.Disconnected) return;
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp(), t1, u0Core = t0;
            TickProfile.AllocStage(-1);
            int _x = (int)X;
            int _y = (int)Y;
            bool scanMap = _x != lastScanX || _y != lastScanY || ++mapScanDelay >= Manager.Logic.UpdatesFor(500)
                || (Owner.RescanOnMapChange && Owner.Map.ChangedSince(lastScanVersion, _x, _y, Radius));
            if (scanMap) { lastScanX = _x; lastScanY = _y; mapScanDelay = 0; lastScanVersion = Owner.Map.Version; }
            int inner = SightInner;
            if (Owner.FloorFillSight)
            {
                int fx = (int)X, fy = (int)Y;
                if (fx != fillX || fy != fillY || ++fillDelay >= Manager.Logic.UpdatesFor(500))
                {
                    if (Owner.LineSight) Sight.SeeLines(Owner.Map, fx, fy, Radius, fillTiles, sightFillSet, fillFloor, Owner.SightBlockers);
                    else
                    {
                        Sight.FillFloor(Owner.Map, fx, fy, inner, fillTiles, sightFillSet, fillFloor, fillQueue, Owner.SightBlockers);
                        if (Radius > inner) Sight.SeeRing(Owner.Map, fx, fy, inner, Radius, fillTiles, sightFillSet, fillFloor, Owner.SightBlockers, false, ref ringClosed);
                    }
                    fillX = fx;
                    fillY = fy;
                    fillDelay = 0;
                }
                SightTiles.Clear();
                if (scanMap) SightTiles.AddRange(fillTiles);
                sightIsCircle = false;
            }
            else
            {
                SightTiles.Clear();
                if (scanMap)
                {
                    var m = Owner.Map;
                    if (m == scannedMap && !m.ChangedSince(scannedVersion, scannedX, scannedY, scannedRadius) && inner == scannedRadius && tiles == scannedTiles)
                    {
                        Sight.FillSightCircleEntered(this, inner, scannedX, scannedY, SightTiles);
                        enteredOnly = true;
                    }
                    else
                        Sight.FillSightCircle(this, inner, SightTiles);
                    scannedMap = m; scannedVersion = m.Version; scannedRadius = inner; scannedTiles = tiles; scannedX = _x; scannedY = _y;
                    ringTiles.Clear(); ringSet.Clear(); ringFloor.Clear();
                    if (Radius > inner) Sight.SeeRing(m, _x, _y, inner, Radius, ringTiles, ringSet, ringFloor, Owner.SightBlockers, true, ref ringClosed);
                    SightTiles.AddRange(ringTiles);
                }
                ringOn = Radius > inner;
                if (!ringOn) { ringTiles.Clear(); ringSet.Clear(); ringFloor.Clear(); }
                circleRadius = inner;
                sightIsCircle = true;
                sightCX = (int)X;
                sightCY = (int)Y;
            }

            mapWidth = Owner.Map.Width;
            mapHeight = Owner.Map.Height;
            var map = Owner.Map;

            t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.UpdSight += t1 - t0; t0 = t1; TickProfile.AllocStage(0);
            var sendEntities = updateSent;
            sendEntities.Clear();
            AddNewEntities(sendEntities);
            t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.UpdNew += t1 - t0; t0 = t1; TickProfile.AllocStage(1);

            var list = scanTiles;
            list.Clear();
            int sent = 0;
            var hidden = Owner.Hidden;
            if (scanMap)
                for (int k = 0; k < SightTiles.Count; k++)
                {
                    if (hidden != null && hidden.At(SightTiles[k].X, SightTiles[k].Y)) continue;
                    if (ScanSquare(map, SightTiles[k], list)) sent++;
                }
            fames.TileSent(sent);
            t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.UpdTiles += t1 - t0; t0 = t1; TickProfile.AllocStage(2);

            dropIds.Clear();
            dropList.Clear();
            CollectRemovedEntities();
            if (dropList.Count > 0)
            {
                foreach (var e in sendEntities)
                    if (dropIds.Contains(e.Id))
                    {
                        networking.UpdateOrder.Count(ref networking.UpdateOrder.AddedAndRemoved);
                        if (System.Threading.Interlocked.Exchange(ref addedAndRemovedSaid, 1) == 0)
                            log.WarnFormat("[perf] updates: {0} {1} at {2:0.00},{3:0.00} added and removed in one Update for {4} at {5:0.00},{6:0.00} (owner {7})",
                                e.ObjectDesc?.ObjectId, e.Id, e.X, e.Y, Name, X, Y, e.Owner == null ? "none" : e.Owner.Name);
                    }
                foreach (var e in clientEntities) if (dropIds.Contains(e.Id)) { ForgetRecord(e); shotKept.Remove(e); if (e is Player) playerDropped = true; }
                clientEntities.RemoveWhere(droppedMatch ?? (droppedMatch = e => dropIds.Contains(e.Id)));
            }

            t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.UpdRemoved += t1 - t0; t0 = t1; TickProfile.AllocStage(3);
            var newStatics = newStaticsList;
            newStatics.Clear();
            var removeStatics = removeStaticsList;
            removeStatics.Clear();
            changedStatics.Clear();
            if (scanMap)
            {
                GetRemovedStatics(removeStatics, changedStatics);
                GetNewStatics(SightTiles, newStatics);
            }
            int removedStatics = removeStatics.Count;
            enteredOnly = false;

            t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.UpdStatics += t1 - t0; t0 = t1; TickProfile.AllocStage(4);
            long pa0 = TickJitter.Allocated();
            if (changedStatics.Count > 0)
                client.SendPacket(new UpdatePacket
                {
                    Tiles = new UpdatePacket.TileData[0],
                    NewObjects = new ObjectDef[0],
                    RemovedObjectIds = changedStatics.ToArray()
                });
            if (sendEntities.Count > 0 || list.Count > 0 || dropList.Count > 0 || newStatics.Count > 0 || removedStatics > 0)
            {
                var objects = new ObjectDef[sendEntities.Count + newStatics.Count];
                int o = 0;
                foreach (var e in sendEntities) objects[o++] = e.ToDefinition(this);
                newStatics.CopyTo(objects, o);
                var removed = new int[dropList.Count + removedStatics];
                dropList.CopyTo(removed);
                for (int r = 0; r < removedStatics; r++)
                    removed[dropList.Count + r] = leftIds[r];
                client.SendPacket(new UpdatePacket()
                {
                    Tiles = list.ToArray(),
                    NewObjects = objects,
                    RemovedObjectIds = removed
                });
                if (sendEntities.Count > 0) BirthEffects.SendAfterUpdate(this, sendEntities);
                if (sendEntities.Contains(this))
                    client.Entry.FirstUpdate(Owner.Name, list.Count, objects.Length, (System.Diagnostics.Stopwatch.GetTimestamp() - u0Core) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
            }
            broughtThisUpdate = sendEntities;
            TickProfile.UpdPacket += System.Diagnostics.Stopwatch.GetTimestamp() - t0;
            TickProfile.AllocUpdPacket += TickJitter.Allocated() - pa0;
            if (newTick && DeferNewTick) { newTickDue = true; SightTiles.Clear(); }
            else if (newTick) SendNewTick();
            else SightTiles.Clear();
        }

        public Dictionary<Entity, StatRecord> oldStats = new Dictionary<Entity, StatRecord>();

        readonly Stack<StatRecord> freeRecords = new Stack<StatRecord>();
        const int FreeRecordsMax = 256;

        internal StatRecord NewRecord()
        {
            return freeRecords.Count > 0 ? freeRecords.Pop() : StatRecord.Rent();
        }

        void ForgetRecord(Entity e)
        {
            StatRecord rec;
            if (!oldStats.TryGetValue(e, out rec)) return;
            oldStats.Remove(e);
            FreeRecord(rec);
        }

        internal void FreeRecord(StatRecord rec)
        {
            if (freeRecords.Count >= FreeRecordsMax) return;
            rec.Reset();
            freeRecords.Push(rec);
        }

        public override void Dispose()
        {
            clientEntities.Clear();
            clientStatic.Clear();
            if (LogicTicker.IsLogicThread)
            {
                foreach (var rec in oldStats.Values) StatRecord.Return(rec, false);
                foreach (var rec in freeRecords) StatRecord.Return(rec, true);
            }
            oldStats.Clear();
            shotKept.Clear();
            freeRecords.Clear();
            broughtThisUpdate = null;
            tiles = null;
            Guild?.Left(this);
            base.Dispose();
        }

        public bool firstExport = false;

        int tickId = 0;
        HashSet<Entity> broughtThisUpdate;
        readonly List<Entity> tickSent = new List<Entity>();
        readonly List<StatRecord> tickRecords = new List<StatRecord>();
        private void SendNewTick()
        {
            long n0 = System.Diagnostics.Stopwatch.GetTimestamp(), a0 = TickJitter.Allocated();
            try { SendNewTickCore(); }
            finally { TickProfile.NewTickTotal += System.Diagnostics.Stopwatch.GetTimestamp() - n0; TickProfile.AllocNewTick += TickJitter.Allocated() - a0; }
        }

        private void SendNewTickCore()
        {
            BuildNewTick(true);
            SendBuiltNewTick(true);
        }

        internal bool DeferNewTick;
        private bool newTickDue;
        private NewTickPacket builtTick;

        internal void BuildDueNewTick()
        {
            if (!newTickDue) return;
            newTickDue = false;
            BuildNewTick(false);
        }

        private void BuildNewTick(bool timed)
        {
            long t0 = timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0, t1, w0 = System.Diagnostics.Stopwatch.GetTimestamp();
            var sendEntities = tickSent;
            var records = tickRecords;
            sendEntities.Clear();
            records.Clear();
            foreach (var i in clientEntities)
            {
                StatRecord rec;
                if (oldStats.TryGetValue(i, out rec))
                {
                    if (i.UpdateCount <= rec.SentUpdate) continue;
                    if (FarStatusWaits(i, tickId + 1)) continue;
                    rec.SentUpdate = i.UpdateCount;
                }
                sendEntities.Add(i);
                records.Add(rec);
            }

            if (broughtThisUpdate != null)
                foreach (var e in sendEntities)
                    if (broughtThisUpdate.Contains(e)) networking.UpdateOrder.Count(ref networking.UpdateOrder.Twice);

            var p = new NewTickPacket();
            tickId++;
            p.TickId = tickId;
            p.TickTime = Manager.Logic.globalTime.thisTickTimes;
            p.ServerRealTimeMs = LogicTicker.ServerMs;
            p.ServerLastRttMs = (ushort)Math.Min(ushort.MaxValue, Math.Max(0, LastRttMs));
            long a0 = 0;
            if (timed) { t1 = System.Diagnostics.Stopwatch.GetTimestamp(); TickProfile.NtLoop += t1 - t0; t0 = t1; a0 = TickJitter.Allocated(); }
            TickProfile.Took(TickProfile.Part.TickWalk, w0, clientEntities.Count);
            w0 = System.Diagnostics.Stopwatch.GetTimestamp();
            int count = sendEntities.Count;
            var statuses = System.Buffers.ArrayPool<ObjectStats>.Shared.Rent(Math.Max(1, count));
            for (int k = 0; k < count; k++) statuses[k] = sendEntities[k].ExportStats(this, records[k]);
            p.SetPooled(statuses, count);
            TickProfile.Took(TickProfile.Part.TickExport, w0, count);
            if (timed) { TickProfile.NtExport += System.Diagnostics.Stopwatch.GetTimestamp() - t0; TickProfile.AllocNtExport += TickJitter.Allocated() - a0; }
            builtTick = p;
        }

        internal long NtFull, NtChanged, NtSame, NtCompared;

        internal void SendBuiltNewTick(bool timed)
        {
            var p = builtTick;
            builtTick = null;
            TickProfile.StatusesFull += NtFull; TickProfile.StatusesChanged += NtChanged; TickProfile.StatusesSame += NtSame; TickProfile.StatsCompared += NtCompared;
            NtFull = NtChanged = NtSame = NtCompared = 0;
            if (p == null) return;
            long t0 = timed ? System.Diagnostics.Stopwatch.GetTimestamp() : 0, a1 = timed ? TickJitter.Allocated() : 0;
            TickSent(p.TickId, p.ServerRealTimeMs);
            Client.SendPacket(p);
            if (timed) { TickProfile.NtSend += System.Diagnostics.Stopwatch.GetTimestamp() - t0; TickProfile.AllocNtSend += TickJitter.Allocated() - a1; }

            SightTiles.Clear();
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
