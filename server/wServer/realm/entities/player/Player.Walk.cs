using System;
using System.Collections.Generic;
using System.Diagnostics;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int WalkGraceMs = 1000;
        public const int GotoAckWaitMs = 3000;

        private static readonly Stopwatch walkClock = Stopwatch.StartNew();
        private readonly MoveCheck walk = new MoveCheck();
        private MoveCheck.Record[] walkRecords = new MoveCheck.Record[8];
        private bool walkStarted, awaitingGotoAck;
        private long ackedEarly = -1;
        private long gotoSentAt;
        private float walkPerMs = -1f;
        private long walkPerMsAt;
        private readonly List<KeyValuePair<long, float>> endedSpeeds = new List<KeyValuePair<long, float>>();
        private int walkRefusals;
        private int walkStoodUntil;

        public int WalkRefusals { get { return walkRefusals; } }

        public string WalkSummary
        {
            get
            {
                return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} steps, closest {1:0.0}% of the speed, {2} refused",
                    walk.Steps, walk.Closest * 100f, walkRefusals);
            }
        }

        private float WalkSpeedPerMs(long now)
        {
            float perMs = Paused || HasConditionEffect(ConditionEffects.Stasis) ? 0f : statsMgr.GetSpeed() / 1000f;
            if (walkPerMs >= 0f && perMs.CompareTo(walkPerMs) != 0) endedSpeeds.Add(new KeyValuePair<long, float>(walkPerMsAt, walkPerMs));
            walkPerMs = perMs; walkPerMsAt = now;
            while (endedSpeeds.Count > 0 && now - endedSpeeds[0].Key > WalkGraceMs) endedSpeeds.RemoveAt(0);
            float fastest = perMs;
            foreach (var e in endedSpeeds) fastest = Math.Max(fastest, e.Value);
            return fastest;
        }

        internal void AcceptWalk(MovePacket packet, out float x, out float y)
        {
            long now = walkClock.ElapsedMilliseconds;
            x = X; y = Y;
            if (!walkStarted) { walk.Reset(X, Y, now); walkStarted = true; }
            else if (!awaitingGotoAck && (X.CompareTo(walk.X) != 0 || Y.CompareTo(walk.Y) != 0))
            {
                if (ackedEarly >= 0 && now - ackedEarly < GotoAckWaitMs) walk.Reset(X, Y, now);
                else { awaitingGotoAck = true; gotoSentAt = now; }
                ackedEarly = -1;
            }
            if (awaitingGotoAck)
            {
                if (now - gotoSentAt < GotoAckWaitMs) return;
                WalkGotoAcked();
            }

            bool any = packet.Records != null && packet.Records.Length > 0;
            int count = any ? packet.Records.Length : 1;
            if (walkRecords.Length < count) walkRecords = new MoveCheck.Record[count];
            var records = walkRecords;
            if (any)
                for (int i = 0; i < count; i++)
                    records[i] = new MoveCheck.Record(packet.Records[i].Time, packet.Records[i].Position.X, packet.Records[i].Position.Y);
            else records[0] = new MoveCheck.Record(packet.Time, packet.Position.X, packet.Position.Y);

            float wasX = walk.X, wasY = walk.Y; int wasTime = walk.Time; bool hadTime = walk.HasTime;
            float perMs = WalkSpeedPerMs(now);
            var moveMap = Owner.MoveMap;
            string why = walk.Check(moveMap, records, count, perMs, now);
            x = walk.X; y = walk.Y;
            walkStoodUntil = why == null && packet.Time > walk.Time ? packet.Time : walk.Time;
            if (why == null) return;

            walkRefusals++;
            if (walkRefusals <= 5 || walkRefusals % 100 == 0)
            {
                log.InfoFormat(System.Globalization.CultureInfo.InvariantCulture, "Walk refused ({0} so far): {1} in {2}: {3} (walk {4:0.00} tiles a second, from {5:0.00},{6:0.00})", walkRefusals, Name, Owner.Name, why, perMs * 1000f, x, y);
                var sb = new System.Text.StringBuilder();
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                sb.AppendFormat(inv, "Walk refused detail: {0} from {1:0.000},{2:0.000} t{3}{4}, {5:0.00000} tiles/ms, packet t{6} at {7:0.000},{8:0.000}; records:",
                    Name, wasX, wasY, wasTime, hadTime ? "" : " (no time)", perMs, packet.Time, packet.Position.X, packet.Position.Y);
                for (int k = 0; k < count; k++)
                {
                    var r = records[k];
                    int tx = (int)Math.Floor(r.X), ty = (int)Math.Floor(r.Y);
                    sb.AppendFormat(inv, " t{0} {1:0.000},{2:0.000} [g{3:0.00} p{4:0.0000}]", r.Time, r.X, r.Y, moveMap.GroundSpeed(tx, ty), moveMap.PushPerMs(tx, ty));
                }
                var bad = records[Math.Max(0, count - 1)];
                for (int k = 0; k < count; k++)
                    if (!moveMap.Walkable((int)Math.Floor(records[k].X), (int)Math.Floor(records[k].Y))) { bad = records[k]; break; }
                int bx = (int)Math.Floor(bad.X), by = (int)Math.Floor(bad.Y);
                sb.AppendFormat(inv, "; tile {0},{1}:", bx, by);
                var tileObj = bx >= 0 && by >= 0 && bx < Owner.Map.Width && by < Owner.Map.Height ? Owner.Map[bx, by].ObjType : (ushort)0;
                if (tileObj != 0) sb.Append(" map object 0x" + tileObj.ToString("x4"));
                foreach (var id in Owner.Blockers.On(bx, by))
                {
                    var e = Owner.GetEntity(id);
                    sb.Append(" " + (e?.ObjectDesc?.ObjectId ?? "?") + " #" + id + (e != null && HasOnClient(e) ? " (sent)" : " (not sent)"));
                }
                log.Info(sb.ToString());
            }
            awaitingGotoAck = true; gotoSentAt = now;
            Client.SendPacket(new GotoPacket { ObjectId = Id, Position = new Position { X = x, Y = y } });
        }

        internal void WalkTeleported()
        {
            walkStarted = true;
            ackedEarly = -1;
            awaitingGotoAck = true; gotoSentAt = walkClock.ElapsedMilliseconds;
            walk.Reset(X, Y, gotoSentAt);
        }

        internal void ServerTeleport(float x, float y)
        {
            Move(x, y);
            WalkTeleported();
            UpdateCount++;
            Owner.BroadcastPacket(new GotoPacket { ObjectId = Id, Position = new Position { X = X, Y = Y } }, null);
        }

        internal void WalkGotoAcked()
        {
            if (!awaitingGotoAck) { ackedEarly = walkClock.ElapsedMilliseconds; return; }
            awaitingGotoAck = false;
            if (walk.HasTime && X.CompareTo(walk.X) == 0 && Y.CompareTo(walk.Y) == 0) return;
            walk.Reset(X, Y, walkClock.ElapsedMilliseconds);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
