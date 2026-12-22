using System;
using System.Linq;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public class Crier : StaticObject
    {
        public const int DefaultEverySeconds = 60, MinEverySeconds = 5;
        public string[] Lines = new string[0];
        public int EverySeconds = DefaultEverySeconds;
        static Random rand => wServer.logic.Behavior.Random;

        public Crier(RealmManager manager, ushort objType) : base(manager, objType, null, false, false, false)
        {
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return false;
        }

        public override void Init(World owner)
        {
            base.Init(owner);
            if (owner != null) Schedule(owner);
        }

        void Schedule(World world)
        {
            int ms = Math.Max(MinEverySeconds, EverySeconds) * 1000;
            world.Timers.Add(new WorldTimer(ms, (w, t) =>
            {
                if (Owner != w) return;
                Speak(w);
                Schedule(w);
            }));
        }

        void Speak(World w)
        {
            var lines = Lines.Where(l => !string.IsNullOrWhiteSpace(l)).ToArray();
            if (lines.Length == 0) return;
            var packet = new TextPacket
            {
                Name = "#" + (!string.IsNullOrEmpty(Name) ? Name : ObjectDesc.DisplayId ?? ObjectDesc.ObjectId),
                ObjectId = Id,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = lines[rand.Next(lines.Length)],
                CleanText = ""
            };
            float r = w.SightRadius;
            foreach (var p in w.Players.Values)
                if (p.Client != null && p.DistSqr(this) <= r * r) p.Client.SendPacket(packet);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
