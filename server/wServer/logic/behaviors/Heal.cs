#region

using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

#endregion

namespace wServer.logic.behaviors
{
    public class Heal : Behavior
    {

        private readonly string group;
        private readonly double range;
        private readonly int amount;
        private readonly string kind;
        private readonly bool chain;
        private Cooldown coolDown;

        private sealed class HealState
        {
            public int Cool;
            public long LastHeal = long.MinValue / 2;
        }

        public Heal(double range, string group, Cooldown coolDown = new Cooldown(), int amount = 0, string kind = null, bool chain = false)
        {
            this.range = (float)range;
            this.group = group;
            this.coolDown = coolDown.Normalize();
            this.amount = amount;
            this.kind = kind;
            this.chain = chain;
        }

        private int HealedHp(Enemy entity)
        {
            return amount > 0 ? Math.Min(entity.MaxHP, entity.HP + amount) : entity.MaxHP;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new HealState { Cool = Cooldown.OnEntry(0, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            HealState st = (HealState)state;
            bool ready = Cooldown.Elapse(ref st.Cool, time);
            bool chained = chain && time.tickTimes - st.LastHeal <= LogicTicker.ExaltTickMs;
            if (!ready && !chained)
                return;

            if (HealAll(host))
                st.LastHeal = time.tickTimes;
            if (ready)
                st.Cool = Cooldown.Rearm(st.Cool, coolDown.Next(Random), time);
            else if (st.LastHeal == time.tickTimes)
                st.Cool = coolDown.Next(Random);
        }

        private bool HealAll(Entity host)
        {
            bool healed = false;
            if (group == "Self")
            {
                Enemy entity = host as Enemy;
                int newHp = HealedHp(entity);
                if (newHp != entity.HP)
                {
                    int n = newHp - entity.HP;
                    entity.HP = newHp;
                    entity.UpdateCount++;
                    healed = true;
                    entity.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Potion,
                        TargetId = entity.Id,
                        Color = new ARGB(0xffffffff)
                    }, null);
                    entity.Owner.BroadcastPacket(new NotificationPacket
                    {
                        ObjectId = entity.Id,
                        Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + n + "\"}}",
                        Color = new ARGB(0xff00ff00)
                    }, null);
                }
            }
            else
            {
                foreach (Enemy entity in host.GetNearestEntitiesByGroup(range, group).OfType<Enemy>().Where(e => kind == null || e.ObjectDesc?.ObjectId == kind))
                {
                    int newHp = HealedHp(entity);
                    if (newHp != entity.HP)
                    {
                        int n = newHp - entity.HP;
                        entity.HP = newHp;
                        entity.UpdateCount++;
                        healed = true;
                        entity.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Potion,
                            TargetId = entity.Id,
                            Color = new ARGB(0xffffffff)
                        }, null);
                        entity.Owner.BroadcastPacket(new ShowEffectPacket
                        {
                            EffectType = EffectType.Trail,
                            TargetId = host.Id,
                            PosA = new Position { X = entity.X, Y = entity.Y },
                            Color = new ARGB(0xffffffff)
                        }, null);
                        entity.Owner.BroadcastPacket(new NotificationPacket
                        {
                            ObjectId = entity.Id,
                            Text = "{\"key\":\"blank\",\"tokens\":{\"data\":\"+" + n + "\"}}",
                            Color = new ARGB(0xff00ff00)
                        }, null);
                    }
                }
            }
            return healed;
        }
    }
}
// Last modified by raymond at 11:23 AM EST December 11th, 2026
