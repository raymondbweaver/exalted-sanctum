using System;
using System.Collections.Generic;
using System.Diagnostics;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int WalkGraceMs = 1000;
        public const int GotoAckWaitMs = 3000;

        private static readonly Stopwatch walkClock = Stopwatch.StartNew();
        private readonly MoveCheck walk = new MoveCheck();
        private bool walkStarted, awaitingGotoAck;
        private long ackedEarly = -1;
        private long gotoSentAt;
        private float walkPerMs = -1f;
        private long walkPerMsAt;
        private readonly List<KeyValuePair<long, float>> endedSpeeds = new List<KeyValuePair<long, float>>();
        private int walkRefusals;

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
            if (walkPerMs >= 0f && perMs != walkPerMs) endedSpeeds.Add(new KeyValuePair<long, float>(walkPerMsAt, walkPerMs));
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
            else if (!awaitingGotoAck && (X != walk.X || Y != walk.Y))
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
            var records = new MoveCheck.Record[any ? packet.Records.Length : 1];
            if (any)
                for (int i = 0; i < records.Length; i++)
                    records[i] = new MoveCheck.Record(packet.Records[i].Time, packet.Records[i].Position.X, packet.Records[i].Position.Y);
            else records[0] = new MoveCheck.Record(packet.Time, packet.Position.X, packet.Position.Y);

            float wasX = walk.X, wasY = walk.Y; int wasTime = walk.Time; bool hadTime = walk.HasTime;
            float perMs = WalkSpeedPerMs(now);
            var moveMap = new WorldMoveMap(Owner);
            string why = walk.Check(moveMap, records, perMs, now);
            x = walk.X; y = walk.Y;
            if (why == null) return;

            walkRefusals++;
            if (walkRefusals <= 5 || walkRefusals % 100 == 0)
            {
                log.InfoFormat(System.Globalization.CultureInfo.InvariantCulture, "Walk refused ({0} so far): {1} in {2}: {3} (walk {4:0.00} tiles a second, from {5:0.00},{6:0.00})", walkRefusals, Name, Owner.Name, why, perMs * 1000f, x, y);
                var sb = new System.Text.StringBuilder();
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                sb.AppendFormat(inv, "Walk refused detail: {0} from {1:0.000},{2:0.000} t{3}{4}, {5:0.00000} tiles/ms, packet t{6} at {7:0.000},{8:0.000}; records:",
                    Name, wasX, wasY, wasTime, hadTime ? "" : " (no time)", perMs, packet.Time, packet.Position.X, packet.Position.Y);
                foreach (var r in records)
                {
                    int tx = (int)Math.Floor(r.X), ty = (int)Math.Floor(r.Y);
                    sb.AppendFormat(inv, " t{0} {1:0.000},{2:0.000} [g{3:0.00} p{4:0.0000}]", r.Time, r.X, r.Y, moveMap.GroundSpeed(tx, ty), moveMap.PushPerMs(tx, ty));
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

        internal void WalkGotoAcked()
        {
            if (!awaitingGotoAck) { ackedEarly = walkClock.ElapsedMilliseconds; return; }
            awaitingGotoAck = false;
            if (walk.HasTime && X == walk.X && Y == walk.Y) return;
            walk.Reset(X, Y, walkClock.ElapsedMilliseconds);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
