using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using wServer.networking.cliPackets;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private struct ShotClockSpot { public int At; public float X, Y; }
        private const int SpotRing = 128;
        private readonly ShotClockSpot[] spots = new ShotClockSpot[SpotRing];
        private int spotNext, spotCount, spotLastTime;
        private World spotWorld;

        private const int HitRing = 256;
        private readonly long[] hitKeys = new long[HitRing];
        private readonly int[] hitKeyAt = new int[HitRing];
        private int hitKeyNext;

        private struct EndedShot { public Projectile Shot; public World World; public int SentMs, FlownMs; public int DueMs; }
        private Queue<EndedShot> endedShots;
        private const int EndedShotsMax = 512;

        private int unhittableAtMs; private bool everUnhittable;
        private int missedSinceLine, missedLineAt; private bool missedLined;
        private const int MissedLineMs = 10000;

        public int MissedHits { get; private set; }

        private int MissedHitMarginMs { get { return Math.Max(150, Math.Max(0, LastRttMs) + Manager.Logic.MsPT); } }

        internal void NoteMoveForHits(MovePacket packet, int arrived)
        {
            if (spotWorld != Owner || awaitingGotoAck)
            {
                spotWorld = Owner; spotCount = 0;
                if (awaitingGotoAck) return;
            }
            int clock = arrived - Math.Max(0, LastRttMs);
            if (packet.Records != null)
                foreach (var r in packet.Records) AddSpot(clock, packet.Time, r.Time, r.Position.X, r.Position.Y);
            AddSpot(clock, packet.Time, packet.Time, packet.Position.X, packet.Position.Y);
        }

        private void AddSpot(int clock, int moveTime, int time, float x, float y)
        {
            if (spotCount > 0 && time - spotLastTime <= 0) return;
            if (moveTime - time < 0 || moveTime - time > 1500) return;
            spotLastTime = time;
            spots[spotNext] = new ShotClockSpot { At = clock - (moveTime - time), X = x, Y = y };
            spotNext = (spotNext + 1) % SpotRing;
            if (spotCount < SpotRing) spotCount++;
        }

        internal void NoteReportedHit(int ownerId, byte bulletId)
        {
            hitKeys[hitKeyNext] = World.ShotKey(ownerId, bulletId);
            hitKeyAt[hitKeyNext] = LogicTicker.ServerMs;
            hitKeyNext = (hitKeyNext + 1) % HitRing;
        }

        internal static void EnemyShotEnded(Projectile shot)
        {
            var world = shot.Owner;
            if (world == null || world.PlayerCount == 0 || shot.FlownMs <= 0 || shot.Descriptor.LaserDistance > 0) return;
            var shooter = shot.ProjectileOwner.Self;
            var logic = world.Manager.Logic;
            int sentMs = (int)(LogicTicker.LastLoopAt - (logic.globalTime.tickTimes - shot.BeginTime));
            var end = shot.GetPosition(shot.FlownMs);
            float bx = shot.BeginPos.X, by = shot.BeginPos.Y;
            double reach = Math.Sqrt((end.X - bx) * (end.X - bx) + (end.Y - by) * (end.Y - by)) / 2 + 4;
            foreach (Entity e in world.PlayersCollision.HitTest((bx + end.X) / 2, (by + end.Y) / 2, reach))
            {
                var p = e as Player;
                if (p != null) p.ShotPassed(shot, world, shooter, sentMs, end);
            }
        }

        private void ShotPassed(Projectile shot, World world, Entity shooter, int sentMs, Position end)
        {
            float sx = end.X - shot.BeginPos.X, sy = end.Y - shot.BeginPos.Y, len2 = sx * sx + sy * sy;
            float u = len2 > 0 ? Math.Max(0, Math.Min(1, ((X - shot.BeginPos.X) * sx + (Y - shot.BeginPos.Y) * sy) / len2)) : 0;
            float ox = shot.BeginPos.X + u * sx - X, oy = shot.BeginPos.Y + u * sy - Y;
            if (ox * ox + oy * oy > 9) return;
            if (shooter == null || !HasOnClient(shooter)) return;
            float dx = shot.BeginPos.X - X, dy = shot.BeginPos.Y - Y, sight = Math.Max(0, Radius - 3);
            if (dx * dx + dy * dy > sight * sight) return;
            int margin = MissedHitMarginMs;
            if (everUnhittable && unhittableAtMs - (sentMs - margin) >= 0) return;
            if (endedShots == null) endedShots = new Queue<EndedShot>();
            if (endedShots.Count >= EndedShotsMax) return;
            endedShots.Enqueue(new EndedShot { Shot = shot, World = world, SentMs = sentMs, FlownMs = (int)shot.FlownMs,
                DueMs = LogicTicker.ServerMs + Math.Max(0, LastRttMs) + margin + 2 * Manager.Logic.MsPT });
        }

        private void MissedHitTick()
        {
            if (HasConditionEffect(ConditionEffects.Invulnerable | ConditionEffects.Invincible | ConditionEffects.Stasis) || Paused || DashUnhittable)
            {
                unhittableAtMs = LogicTicker.ServerMs; everUnhittable = true;
            }
            if (endedShots == null || endedShots.Count == 0) return;
            int now = LogicTicker.ServerMs;
            long t0 = Stopwatch.GetTimestamp();
            while (endedShots.Count > 0 && now - endedShots.Peek().DueMs >= 0)
                JudgeShot(endedShots.Dequeue());
            TickProfile.MissedHitTicks += Stopwatch.GetTimestamp() - t0;
        }

        private static readonly ShotClockSpot[] window = new ShotClockSpot[SpotRing];

        private void JudgeShot(EndedShot e)
        {
            TickProfile.MissedHitShots++;
            var shot = e.Shot;
            if (e.World != Owner) return;
            int margin = MissedHitMarginMs, from = e.SentMs - margin, to = e.SentMs + e.FlownMs + margin;
            if (everUnhittable && unhittableAtMs - from >= 0) return;
            if (shot.Descriptor.SeenOver != null) return;
            long key = World.ShotKey(shot.ProjectileOwner.Self.Id, shot.ProjectileId);
            for (int i = 0; i < HitRing; i++)
                if (hitKeys[i] == key && hitKeyAt[i] - e.SentMs >= 0) return;

            int n = 0;
            for (int i = 0; i < spotCount; i++)
            {
                var s = spots[i];
                if (s.At - (from - 1000) < 0 || s.At - (to + 1000) > 0) continue;
                int j = n++;
                while (j > 0 && window[j - 1].At - s.At > 0) { window[j] = window[j - 1]; j--; }
                window[j] = s;
            }
            if (n < 2) return;
            TickProfile.MissedHitReplays++;

            float half = 0.5f * (ObjectDesc != null ? ObjectDesc.HitboxScale : 1f) * shot.Descriptor.CollisionMult;
            const int StepMs = 20;
            int lo = 0;
            for (int t = 0; t <= e.FlownMs; t += StepMs)
            {
                int at = e.SentMs + t;
                while (lo + 1 < n && window[lo + 1].At - (at - margin) <= 0) lo++;
                if (window[lo].At - (at - margin) > 0) continue;
                int hi = lo;
                while (hi < n - 1 && window[hi].At - (at + margin) < 0) hi++;
                if (window[hi].At - (at + margin) < 0) break;
                float x0 = window[lo].X, x1 = x0, y0 = window[lo].Y, y1 = y0;
                for (int k = lo + 1; k <= hi; k++)
                {
                    x0 = Math.Min(x0, window[k].X); x1 = Math.Max(x1, window[k].X);
                    y0 = Math.Min(y0, window[k].Y); y1 = Math.Max(y1, window[k].Y);
                }
                if (x1 - x0 >= 2 * half || y1 - y0 >= 2 * half) continue;
                var p = shot.GetPosition(t);
                float far = 0, step = 0;
                for (int k = lo; k <= hi; k++)
                {
                    far = Math.Max(far, Math.Max(Math.Abs(window[k].X - p.X), Math.Abs(window[k].Y - p.Y)));
                    if (k > lo) step = Math.Max(step, Distance(window[k], window[k - 1]));
                }
                float inside = half - step;
                if (far >= inside) continue;
                var a = shot.GetPosition(Math.Max(0, t - 25));
                var b = shot.GetPosition(t + 25);
                float frame = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y)) / 2;
                if (far >= inside - frame) continue;
                MissedHit(shot, t, p, window[lo], window[hi], half, step, frame, margin);
                return;
            }
        }

        private static float Distance(ShotClockSpot a, ShotClockSpot b)
        {
            return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
        }

        private void MissedHit(Projectile shot, int t, Position at, ShotClockSpot first, ShotClockSpot last, float half, float step, float frame, int margin)
        {
            MissedHits++; missedSinceLine++;
            TickProfile.MissedHit(Name, MissedHits);
            int now = LogicTicker.ServerMs;
            if (missedLined && now - missedLineAt < MissedLineMs) return;
            var shooter = shot.ProjectileOwner.Self;
            log.WarnFormat(CultureInfo.InvariantCulture,
                "[MissedHit] {0} in {1}: shot {2} of {3} ({4}) was at {5:0.00},{6:0.00} {7} ms into its flight while the player stood at {8:0.00},{9:0.00} to {10:0.00},{11:0.00}, and no PlayerHit came; hit box {12:0.00}, a Move step {13:0.00}, a frame {14:0.00} tiles, lag margin {15} ms (round trip {16} ms) | {17} missed since the last line, {18} in this world",
                Name, Owner != null ? Owner.Name : "?", shot.ProjectileId, shooter.ObjectDesc != null ? shooter.ObjectDesc.ObjectId : shooter.Name, shooter.Id, at.X, at.Y, t, first.X, first.Y, last.X, last.Y,
                half, step, frame, margin, LastRttMs, missedSinceLine, MissedHits);
            missedLined = true; missedLineAt = now; missedSinceLine = 0;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
