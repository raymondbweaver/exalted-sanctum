using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class HallChatter : Behavior
    {
        public const byte Bubble = 4;
        private readonly string[] lines;
        internal string[] Lines { get { return lines; } }
        private readonly Cooldown cooldown;
        private readonly float greetRange;
        private readonly int minGapMs;

        private sealed class S
        {
            public int Left, SinceLast;
            public HashSet<int> Near = new HashSet<int>();
        }

        public HallChatter(Cooldown cooldown, float greetRange, int minGapMs, params string[] lines)
        {
            this.cooldown = cooldown.Normalize();
            this.greetRange = greetRange;
            this.minGapMs = minGapMs;
            this.lines = lines;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new S { Left = cooldown.Next(Random), SinceLast = int.MaxValue / 2 };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as S;
            if (s == null || host.Owner == null) return;
            s.SinceLast += time.thisTickTimes;
            bool greet = false;
            if (greetRange > 0)
            {
                var near = new HashSet<int>(host.Owner.Players.Values.Where(p => p.DistSqr(host) <= greetRange * greetRange).Select(p => p.Id));
                greet = near.Any(id => !s.Near.Contains(id)) && s.SinceLast >= minGapMs;
                s.Near = near;
            }
            if (!Cooldown.Elapse(ref s.Left, time) && !greet) return;
            s.Left = cooldown.Next(Random);
            s.SinceLast = 0;
            Say(host, lines[Random.Next(lines.Length)]);
        }

        internal static void Say(Entity host, string text)
        {
            var w = host.Owner;
            if (w == null) return;
            var packet = new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId),
                ObjectId = host.Id,
                Stars = -1,
                BubbleTime = Bubble,
                Recipient = "",
                Text = text,
                CleanText = ""
            };
            float r = w.SightRadius;
            foreach (var p in w.Players.Values)
                if (p.Client != null && p.DistSqr(host) <= r * r) p.Client.SendPacket(packet);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
