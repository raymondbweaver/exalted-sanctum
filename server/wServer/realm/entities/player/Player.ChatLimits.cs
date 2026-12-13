using System;
using System.Collections.Generic;

namespace wServer.realm.entities
{
    public class ChatLimits
    {
        public readonly PartyLimiter Line = new PartyLimiter(12, 10);
        public readonly PartyLimiter Request = new PartyLimiter(10, 30), RequestBurst = new PartyLimiter(3, 6);
        private readonly Dictionary<string, DateTime> RequestedAt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public const double RequestSamePerson = 5;
        public const string TooFast = "You are sending messages too fast";
        static readonly Dictionary<int, ChatLimits> byAccount = new Dictionary<int, ChatLimits>();

        public static ChatLimits Of(Player p)
        {
            lock (byAccount)
            {
                ChatLimits l;
                if (!byAccount.TryGetValue(p.AccountId, out l)) byAccount[p.AccountId] = l = new ChatLimits();
                return l;
            }
        }

        public static bool TakeLine(Player p)
        {
            var l = Of(p);
            if (!l.Line.Ready) { p.SendError(TooFast); return false; }
            l.Line.Use();
            return true;
        }

        public static bool TakeRequest(Player p, string target)
        {
            var l = Of(p);
            DateTime last;
            if (l.RequestedAt.TryGetValue(target ?? "", out last) && (DateTime.UtcNow - last).TotalSeconds < RequestSamePerson)
            { p.SendInfo("You asked this player just a moment ago"); return false; }
            if (!l.Request.Ready || !l.RequestBurst.Ready) { p.SendInfo("Wait before asking more people"); return false; }
            l.Request.Use(); l.RequestBurst.Use();
            l.RequestedAt[target ?? ""] = DateTime.UtcNow;
            return true;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
