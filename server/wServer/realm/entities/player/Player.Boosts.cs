using System;
using System.Collections.Generic;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private readonly List<TimedBoost> timedBoosts = new List<TimedBoost>();

        private sealed class TimedBoost { public string Key; public string Group; public string Channel; public int Index; public float Amount; public int End; }

        private static readonly float[] DiminishingShares = { 1f, 0.75f, 0.5f };
        private static readonly float[] Diminishing50Shares = { 1f, 0.5f };

        private static float[] SharesOf(string channel)
        {
            switch (channel)
            {
                case "diminishingReturns":
                case "statConsumables": return DiminishingShares;
                case "diminishingReturns50": return Diminishing50Shares;
                default: return null;
            }
        }

        public static float DiminishedAmount(string channel, int rank, int amount)
        {
            float[] shares = SharesOf(channel);
            if (shares == null) return amount;
            return amount * shares[Math.Min(rank, shares.Length - 1)];
        }

        public static int RoundBoost(float sum) { return (int)Math.Round(sum, MidpointRounding.AwayFromZero); }

        public bool AddTimedBoost(int itemType, string channel, int idx, int amount, int durationMS)
        {
            if (idx < 0 || durationMS <= 0) return false;
            string key = null, group = null;
            switch (channel ?? "stack")
            {
                case "stack": break;
                case "noStackItm": key = channel + "/" + itemType + "/" + idx; break;
                case "enchantProc":
                    key = channel + "/" + idx;
                    if (timedBoosts.Exists(b => b.Key == key && unchecked(Environment.TickCount - b.End) < 0)) return false;
                    break;
                case "diminishingReturns":
                case "diminishingReturns50":
                case "statConsumables": group = channel + "/" + idx; break;
                default: key = channel + "/" + idx; break;
            }
            int now = Environment.TickCount;
            if (key != null)
            {
                int i = timedBoosts.FindIndex(b => b.Key == key);
                if (i >= 0)
                {
                    if (channel == "maxStack" && timedBoosts[i].Amount > amount && unchecked(now - timedBoosts[i].End) < 0) return false;
                    timedBoosts.RemoveAt(i);
                }
            }
            float adds = amount;
            if (group != null) adds = DiminishedAmount(channel, timedBoosts.FindAll(b => b.Group == group && unchecked(now - b.End) < 0).Count, amount);
            timedBoosts.Add(new TimedBoost { Key = key, Group = group, Channel = channel, Index = idx, Amount = adds, End = now + durationMS });
            CalculateBoost();
            UpdateStatStateBits();
            UpdateCount++;
            return true;
        }

        private void AddTimedBoosts()
        {
            if (timedBoosts.Count == 0) return;
            var sums = new float[Boost.Length];
            foreach (var b in timedBoosts) sums[b.Index] += b.Amount;
            for (int i = 0; i < sums.Length; i++) Boost[i] += RoundBoost(sums[i]);
        }

        public bool HasStatState(int stat, bool boost)
        {
            int idx = BoostIndex(stat);
            int now = Environment.TickCount;
            return timedBoosts.Exists(b => b.Index == idx && (boost ? b.Amount > 0 : b.Amount < 0) && unchecked(now - b.End) < 0);
        }

        private void UpdateStatStateBits()
        {
            for (int idx = 0; idx < 8; idx++)
            {
                bool up = false, down = false;
                foreach (var b in timedBoosts)
                    if (b.Index == idx) { up |= b.Amount > 0; down |= b.Amount < 0; }
                HoldConditionEffect(ConditionEffectIndex.HPBoost + idx, up);
                HoldConditionEffect(ConditionEffectIndex.HPDebuff + idx, down);
            }
        }

        private void ExpireTimedBoosts()
        {
            if (timedBoosts.Count == 0) return;
            int now = Environment.TickCount;
            bool due = false;
            for (int i = 0; i < timedBoosts.Count; i++) if (unchecked(now - timedBoosts[i].End) >= 0) { due = true; break; }
            if (!due) return;
            DropTimedBoosts(now);
            CalculateBoost();
            UpdateStatStateBits();
            UpdateCount++;
        }

        private void DropTimedBoosts(int now) { timedBoosts.RemoveAll(b => unchecked(now - b.End) >= 0); }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
