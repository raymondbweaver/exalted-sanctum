using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        internal const int AbilityJitterMs = 200;
        private int abilityDueMs;
        private bool abilityUsedOnce;

        internal static int AbilityCooldownMs(Item item) { return (int)(Math.Max(0.3f, item.Cooldown > 0 ? item.Cooldown : 0.5f) * 1000f); }

        internal bool AbilityReady(int arrivedMs, out int earlyMs)
        {
            earlyMs = abilityUsedOnce ? abilityDueMs - arrivedMs : 0;
            return earlyMs <= AbilityJitterMs;
        }

        internal void AbilityUsed(Item item, int arrivedMs)
        {
            int from = abilityUsedOnce && abilityDueMs - arrivedMs > 0 ? abilityDueMs : arrivedMs;
            abilityDueMs = from + AbilityCooldownMs(item);
            abilityUsedOnce = true;
        }

        private System.Collections.Generic.Dictionary<ushort, int> consumableDue;

        internal bool ConsumableReady(Item item, int arrivedMs)
        {
            int due;
            if (item.Cooldown <= 0 || consumableDue == null || !consumableDue.TryGetValue(item.ObjectType, out due) || due - arrivedMs <= AbilityJitterMs)
                return true;
            RefuseUse(UseRefusedCooldown, item.ObjectId + " used " + (due - arrivedMs) + " ms before its cooldown ended");
            return false;
        }

        internal void ConsumableUsed(Item item, int arrivedMs)
        {
            if (item.Cooldown <= 0) return;
            if (consumableDue == null) consumableDue = new System.Collections.Generic.Dictionary<ushort, int>();
            consumableDue[item.ObjectType] = arrivedMs + (int)(item.Cooldown * 1000f);
        }

        internal static ItemData BoundAs(Item from, ItemData fromData, ItemData given)
        {
            if (!from.Soulbound && (fromData == null || !fromData.Soulbound)) return given;
            var bound = given != null ? given.Snapshot() : new ItemData();
            bound.Soulbound = true;
            return bound;
        }

        private readonly long[] ruleLineAt = { -100000, -100000, -100000 };
        private readonly int[] ruleCount = new int[3];
        internal const int UseRefusedCooldown = 0, UseRefusedSlot = 1, HitRefusedPath = 2;

        internal void RefuseUse(int kind, string why) { RuleLine(kind, "Use refused for {0}: {1}", "uses", why); }

        internal void RefuseHit(string why) { RuleLine(HitRefusedPath, "Hit refused for {0}: {1}", "hits", why); }

        private void RuleLine(int kind, string format, string what, string why)
        {
            long now = Environment.TickCount64;
            if (now - ruleLineAt[kind] > 10000)
            {
                if (ruleCount[kind] > 1) log.InfoFormat("{0}: {1} {2} refused in 10 s", Name, ruleCount[kind], what);
                log.InfoFormat(format, Name, why);
                ruleLineAt[kind] = now; ruleCount[kind] = 0;
            }
            ruleCount[kind]++;
        }

        private sealed class SentAoe
        {
            public int SentMs;
            public World World;
            public Position At;
            public float Radius;
            public float ServerX, ServerY;
            public Action<IPlayer> Hurt;
            public bool Judged;
        }
        private Queue<SentAoe> sentAoes;
        internal const int AoeAckWaitMs = 1500;
        private const int SentAoesKeepMs = 10000;
        private const int SentAoesMax = 512;
        internal const float AoeCandidateSlack = 3f;
        private long aoeAckLineAt = -100000;
        private int aoeAckRefusals;

        internal void AoeSent(AOEPacket p)
        {
            if (Owner == null) return;
            int now = LogicTicker.ServerMs;
            var q = sentAoes ?? (sentAoes = new Queue<SentAoe>());
            while (q.Count > 0 && (q.Count >= SentAoesMax || now - q.Peek().SentMs > SentAoesKeepMs))
            {
                var old = q.Dequeue();
                if (!old.Judged) JudgeAoe(old, null);
            }
            q.Enqueue(new SentAoe { SentMs = now, World = Owner, At = p.Position, Radius = p.Radius, ServerX = X, ServerY = Y });
        }

        internal bool HoldAoe(Position at, float radius, Action<IPlayer> hurt)
        {
            if (sentAoes == null) return false;
            SentAoe found = null;
            foreach (var s in sentAoes)
                if (!s.Judged && s.World == Owner && s.At.X.CompareTo(at.X) == 0 && s.At.Y.CompareTo(at.Y) == 0 && s.Radius.CompareTo(radius) == 0) found = s;
            if (found == null) return false;
            found.Hurt += hurt;
            return true;
        }

        internal void AoeAcked(AOEAckPacket ack)
        {
            if (sentAoes == null || sentAoes.Count == 0) { AoeAckLine("an AoeAck with no Aoe sent"); return; }
            var s = sentAoes.Dequeue();
            if (!s.Judged) JudgeAoe(s, ack);
        }

        private void AoeTick()
        {
            if (sentAoes == null || sentAoes.Count == 0) return;
            int now = LogicTicker.ServerMs;
            foreach (var s in sentAoes)
                if (!s.Judged && now - s.SentMs > AoeAckWaitMs) JudgeAoe(s, null);
            while (sentAoes.Count > 0 && sentAoes.Peek().Judged && now - sentAoes.Peek().SentMs > AoeAckWaitMs) sentAoes.Dequeue();
        }

        private void JudgeAoe(SentAoe s, AOEAckPacket ack)
        {
            s.Judged = true;
            if (s.Hurt == null || Owner == null || Owner != s.World || !IsValid() || HP <= 0) return;
            float x = s.ServerX, y = s.ServerY;
            if (ack != null)
            {
                string why = AckRefused(ack);
                if (why == null) { x = ack.Position.X; y = ack.Position.Y; }
                else AoeAckLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "AoeAck at {0:0.00},{1:0.00} refused ({2}), judged at the server's {3:0.00},{4:0.00}",
                    ack.Position.X, ack.Position.Y, why, x, y));
            }
            bool hit = MathsUtils.Dist(x, y, s.At.X, s.At.Y) < s.Radius;
            if (!hit) return;
            try { s.Hurt(this); }
            catch (Exception e) { log.Error("An Aoe's hurt failed for " + Name, e); }
        }

        private string AckRefused(AOEAckPacket ack)
        {
            if (!ack.Position.Finite) return "not a number";
            if (awaitingGotoAck) return "a teleport not taken yet";
            if (walk.Dashing) return "dashing";
            return walk.Reaches(new WorldMoveMap(Owner), new MoveCheck.Record(ack.Time, ack.Position.X, ack.Position.Y), WalkSpeedPerMs(walkClock.ElapsedMilliseconds), walkStoodUntil);
        }

        private void AoeAckLine(string what)
        {
            long now = Environment.TickCount64;
            aoeAckRefusals++;
            if (now - aoeAckLineAt < 10000) return;
            log.InfoFormat("Aoe ack for {0}: {1}{2}", Name, what, aoeAckRefusals > 1 ? " (" + aoeAckRefusals + " in 10 s)" : "");
            aoeAckLineAt = now; aoeAckRefusals = 0;
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
