using System;
using System.Collections.Generic;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private readonly List<TimedBoost> timedBoosts = new List<TimedBoost>();

        private class TimedBoost { public string Key; public string Group; public string Channel; public int Index; public int Amount; public int End; }

        private static readonly float[] DiminishingShares = { 1f, 0.8f, 0.5f };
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

        public static int DiminishedAmount(string channel, int rank, int amount)
        {
            float[] shares = SharesOf(channel);
            if (shares == null) return amount;
            return (int)(amount * shares[Math.Min(rank, shares.Length - 1)]);
        }

        public bool AddTimedBoost(int itemType, string channel, int idx, int amount, int durationMS)
        {
            if (idx < 0 || durationMS <= 0) return false;
            string key = null, group = null;
            switch (channel ?? "stack")
            {
                case "stack": break;
                case "noStackItm":
                case "maxStack": key = channel + "/" + itemType + "/" + idx; break;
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
                    if (channel == "maxStack" && timedBoosts[i].Amount > amount) return false;
                    timedBoosts.RemoveAt(i);
                }
            }
            timedBoosts.Add(new TimedBoost { Key = key, Group = group, Channel = channel, Index = idx, Amount = amount, End = now + durationMS });
            CalculateBoost();
            UpdateStatStateBits();
            UpdateCount++;
            return true;
        }

        private void AddTimedBoosts()
        {
            Dictionary<string, int> ranks = null;
            foreach (var b in timedBoosts)
            {
                int amount = b.Amount;
                if (b.Group != null)
                {
                    if (ranks == null) ranks = new Dictionary<string, int>();
                    int rank;
                    ranks.TryGetValue(b.Group, out rank);
                    ranks[b.Group] = rank + 1;
                    amount = DiminishedAmount(b.Channel, rank, b.Amount);
                }
                Boost[b.Index] += amount;
            }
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
            if (timedBoosts.RemoveAll(b => unchecked(now - b.End) >= 0) == 0) return;
            CalculateBoost();
            UpdateStatStateBits();
            UpdateCount++;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
