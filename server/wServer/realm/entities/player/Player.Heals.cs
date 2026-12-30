using db;
using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        public void CleansePlayersInRange(float range)
        {
            this.AOE(range, true, player =>
            {
                var plr = (player as Player);
                plr.ApplyConditionEffect(NegativeEffs);
            });
        }

        private static readonly ConditionEffect[] NegativeEffs =
        {
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Slowed,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Paralyzed,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Weak,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Stunned,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Confused,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Blind,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Quiet,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.ArmorBroken,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Bleeding,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Dazed,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Sick,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Drunk,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Hallucinating,
                DurationMS = 0
            },
            new ConditionEffect
            {
                Effect = ConditionEffectIndex.Hexed,
                DurationMS = 0
            }
        };

        private const uint MpColour = 0xff6084e0;

        public void EntityHealHp(Player player, Entity healer, int amount, List<Packet> pkts)
        {
            if (player == null || healer == null || amount < 0 || pkts == null) return;
            if (!player.CanBeHealed) return;
            amount = player.DungeonHeal(amount, healer is Pet);
            int maxHp = player.Stats[0] + player.Boost[0];
            int newHp = Math.Min(maxHp, player.HP + amount);

            if (newHp != player.HP)
            {
                pkts.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Potion,
                    TargetId = player.Id,
                    Color = new ARGB(0xffffffff)
                });
                if (newHp - player.HP > 0)
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xff00ff00),
                        ObjectId = player.Id,
                        Text = "+" + (newHp - player.HP)
                    });
                }
                else
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xffff0000),
                        ObjectId = player.Id,
                        Text = "" + (newHp - player.HP)
                    });
                }
                if (newHp > player.HP) player.Healed(newHp - player.HP);
                player.HP = newHp;
                player.UpdateCount++;
            }
        }

        public void EntityHealMp(Player player, Entity healer, int amount, List<Packet> pkts)
        {
            if (!player.CanGainMp) return;
            amount = player.DungeonMana(amount, healer is Pet);
            int maxMp = player.Stats[1] + player.Boost[1];
            int newMp = Math.Min(maxMp, player.MP + amount);

            if (newMp != player.MP)
            {
                pkts.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Potion,
                    TargetId = player.Id,
                    Color = new ARGB(MpColour)
                });
                if (newMp - player.MP > 0)
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(MpColour),
                        ObjectId = player.Id,
                        Text = "+" + (newMp - player.MP)
                    });
                }
                else
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xffff0000),
                        ObjectId = player.Id,
                        Text = "" + (newMp - player.MP)
                    });
                }
                player.MP = newMp;
                player.UpdateCount++;
            }
        }

        private static void ActivateHealHp(Player player, int amount, List<Packet> pkts)
        {
            if (!player.CanBeHealed)
                return;
            amount = player.DungeonHeal(amount);

            int maxHp = player.Stats[0] + player.Boost[0];
            int newHp = Math.Min(maxHp, player.HP + amount);

            if (newHp != player.HP)
            {
                pkts.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Potion,
                    TargetId = player.Id,
                    Color = new ARGB(0xffffffff)
                });
                if (newHp - player.HP > 0)
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xff00ff00),
                        ObjectId = player.Id,
                        Text = "+" + (newHp - player.HP)
                    });
                }
                else
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xffff0000),
                        ObjectId = player.Id,
                        Text = "" + (newHp - player.HP)
                    });
                }
                if (newHp > player.HP) player.Healed(newHp - player.HP);
                player.HP = newHp;
                player.UpdateCount++;
            }
        }

        private static void ActivateHealMp(Player player, int amount, List<Packet> pkts)
        {
            if (!player.CanGainMp)
                return;
            if (player.ShurikenStopsGenericMana)
                return;
            amount = player.DungeonMana(amount);
            int maxMp = player.Stats[1] + player.Boost[1];
            int newMp = Math.Min(maxMp, player.MP + amount);
            if (newMp != player.MP)
            {
                pkts.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Potion,
                    TargetId = player.Id,
                    Color = new ARGB(0xffffffff)
                });
                pkts.Add(new NotificationPacket
                {
                    Color = new ARGB(0xff6084e0),
                    ObjectId = player.Id,
                    Text = "+" + (newMp - player.MP)
                });
                player.MP = newMp;
                player.UpdateCount++;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
