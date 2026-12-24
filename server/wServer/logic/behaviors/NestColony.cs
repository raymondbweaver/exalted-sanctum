using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class NestColonies : Behavior
    {
        private readonly string child;
        private readonly int count;
        private readonly double distance;

        public NestColonies(string child, int count, double distance)
        {
            this.child = child;
            this.count = count;
            this.distance = distance;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            for (int i = 0; i < count; i++)
            {
                double a = i * 2 * Math.PI / count;
                Entity e = Entity.Resolve(host.Manager, child);
                e.Move(host.X + (float)(distance * Math.Cos(a)), host.Y + (float)(distance * Math.Sin(a)));
                host.Owner.EnterWorld(e);
            }
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class ColonyGuards : Behavior
    {
        private static readonly string[] Colours = { "", "Red ", "Blue " };
        private readonly int circling, hunting;
        private readonly bool atDeath;

        public ColonyGuards(int circling, int hunting, bool atDeath = false)
        {
            this.circling = circling;
            this.hunting = hunting;
            this.atDeath = atDeath;
        }

        protected internal override void Resolve(State parent)
        {
            if (atDeath) parent.Death += (sender, e) => Lay(e.Host);
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { if (!atDeath) Lay(host); }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }

        private void Lay(Entity host)
        {
            if (host.Owner == null) return;
            string colour = Colours[Random.Next(Colours.Length)];
            for (int i = 0; i < circling + hunting; i++)
            {
                Entity bee = Entity.Resolve(host.Manager, "EH Ev " + (i < circling ? "" : "Chase ") + colour + "Fat Bees");
                bee.Move(host.X + (float)(Random.NextDouble() - 0.5), host.Y + (float)(Random.NextDouble() - 0.5));
                host.Owner.EnterWorld(bee);
            }
        }
    }

    internal class HealKind : Behavior
    {
        private readonly double range;
        private readonly string kind;
        private readonly int amount;
        private readonly Cooldown coolDown;

        public HealKind(double range, string kind, int amount, Cooldown coolDown)
        {
            this.range = range;
            this.kind = kind;
            this.amount = amount;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = Cooldown.OnEntry(coolDown.Next(Random), time); }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state;
            if (Cooldown.Elapse(ref cool, time))
            {
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
                Enemy hurt = host.GetNearestEntities(range, host.Manager.GameData.IdToObjectType[kind]).OfType<Enemy>()
                    .Where(e => e.HP > 0 && e.HP < e.MaxHP).OrderBy(e => e.DistSqr(host)).FirstOrDefault();
                if (hurt != null)
                {
                    int n = Math.Min(amount, hurt.MaxHP - hurt.HP);
                    hurt.HP += n;
                    hurt.UpdateCount++;
                    host.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = hurt.Id, Color = new ARGB(0xffffffff) }, null);
                    host.Owner.BroadcastPacket(new NotificationPacket
                    {
                        ObjectId = hurt.Id,
                        Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + n + "\"}}",
                        Color = new ARGB(0xff00ff00)
                    }, null);
                }
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
