using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class HealOthers : Behavior
    {
        private readonly double range;
        private readonly int amount, orAmount;
        private readonly Cooldown coolDown;

        public HealOthers(double range, int amount, Cooldown coolDown, int orAmount = 0)
        {
            this.range = range;
            this.amount = amount;
            this.orAmount = orAmount;
            this.coolDown = coolDown.Normalize();
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = coolDown.Next(Random);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int) state - time.thisTickTimes;
            if (cool <= 0)
            {
                foreach (Enemy e in host.Owner.EnemiesCollision.HitTest(host.X, host.Y, range).OfType<Enemy>())
                {
                    if (e == host || !e.IsValid() || e.Dist(host) >= range || e.ObjectType == host.ObjectType || e.HP >= e.MaxHP || e.MaxHP == 0) continue;
                    int heal = orAmount > 0 && Random.Next(2) == 0 ? orAmount : amount;
                    int healed = System.Math.Min(heal, e.MaxHP - e.HP);
                    e.HP += healed;
                    e.UpdateCount++;
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Trail,
                        TargetId = e.Id,
                        PosA = new Position { X = host.X, Y = host.Y },
                        Color = new ARGB(0xffffffff)
                    }, null);
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Potion,
                        TargetId = e.Id,
                        Color = new ARGB(0xffffffff)
                    }, null);
                    host.Owner.BroadcastPacket(new NotificationPacket
                    {
                        ObjectId = e.Id,
                        Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + healed + "\"}}",
                        Color = new ARGB(0xff00ff00)
                    }, null);
                }
                cool += coolDown.Next(Random);
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
