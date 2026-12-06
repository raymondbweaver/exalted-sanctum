using db;
using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private float procHeal = float.MaxValue;

        private void ProcFillMeter(Item item, ProcEffect eff)
        {
            for (int slot = 0; slot < 4; slot++)
                if (Inventory[slot] == item)
                {
                    AddMeter(slot, eff.AmountWorn);
                    return;
                }
        }

        private void AddMeter(int slot, int gain)
        {
            Item item = Inventory[slot];
            if (item == null || item.MeterMax <= 0 || gain <= 0) return;
            ItemData data = Inventory.Data[slot] ?? (Inventory.Data[slot] = new ItemData());
            if (data.Meter >= item.MeterMax) return;
            data.Meter = Math.Min(item.MeterMax, data.Meter + gain);
            UpdateCount++;
            if (data.Meter < item.MeterMax || item.MeterFullItem == null) return;
            ushort next;
            if (!Manager.GameData.IdToObjectType.TryGetValue(item.MeterFullItem, out next) || !Manager.GameData.Items.ContainsKey(next))
            {
                log.WarnFormat("{0}: the meter of {1} is full but {2} is not an item", Name, item.ObjectId, item.MeterFullItem);
                return;
            }
            Item swapped = Manager.GameData.Items[next];
            Inventory.Data[slot] = null;
            Inventory[slot] = swapped;
            SendInfo("Your " + (item.DisplayId ?? item.ObjectId) + " has become " + (swapped.DisplayId ?? swapped.ObjectId) + "!");
        }

        internal void Healed(int amount)
        {
            if (amount <= 0 || Owner == null) return;
            procHeal = amount;
            try { RunProcs(Manager.Logic.globalTime, "OnPlayerHealActivate", new Position { X = X, Y = Y }, 0f, null); }
            finally { procHeal = float.MaxValue; }
        }

        private void ActivateVampireBlast(RealmTime time, ActivateEffect eff, Position target)
        {
            Position at = eff.AtPlayer ? new Position { X = X, Y = Y } : AimTile(target);
            ARGB colour = EffectColor(eff.Color ?? 0xff0000);
            var pkts = new List<Packet>
            {
                new ShowEffectPacket { EffectType = EffectType.Trail, TargetId = Id, PosA = at, Color = colour },
                new ShowEffectPacket
                {
                    EffectType = EffectType.Diffuse,
                    TargetId = Id,
                    PosA = at,
                    PosB = new Position { X = at.X + eff.Radius, Y = at.Y },
                    Color = colour
                }
            };
            var hit = new List<Entity>();
            Owner.AOE(at, eff.Radius, false, e => { if (e is Enemy) hit.Add(e); });
            foreach (Enemy enemy in hit)
                enemy.Damage(this, time, eff.TotalDamage, false, null, null, new ConditionEffect[0], (int)eff.IgnoreDefAmount);
            var healed = new List<Entity>();
            if (hit.Count > 0)
            {
                if (eff.HealRange > 0)
                    this.AOE(eff.HealRange, true, p => { if (p is Player) healed.Add(p); });
                if (!healed.Contains(this)) healed.Add(this);
                foreach (Player p in healed)
                {
                    if (eff.Heal > 0) ActivateHealHp(p, this, eff.Heal, pkts);
                    if (eff.HitsForGroupPuri > 0 && hit.Count >= eff.HitsForGroupPuri || p == this && eff.HitsForSelfPuri > 0 && hit.Count >= eff.HitsForSelfPuri)
                        p.ApplyConditionEffect(NegativeEffs);
                }
                if (eff.AllyCondEffect != null && hit.Count >= Math.Max(1, eff.HitsForSelfEffect))
                    ApplyConditionEffect(new ConditionEffect { Effect = eff.AllyCondEffect.Value, DurationMS = eff.AllyCondDurationMS });
                for (int i = 0; i < 5; i++)
                {
                    Entity from = hit[procRandom.Next(hit.Count)];
                    pkts.Add(new ShowEffectPacket
                    {
                        EffectType = EffectType.Flow,
                        TargetId = healed[procRandom.Next(healed.Count)].Id,
                        PosA = new Position { X = from.X, Y = from.Y },
                        Color = new ARGB(0xffffffff)
                    });
                }
            }
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void ProcVampireBlast(RealmTime time, ProcEffect eff)
        {
            ActivateEffect a = eff.Activate.ScaledFor(ScalingStatValue(eff.Activate));
            ActivateVampireBlast(time, a, procAim ?? new Position { X = X, Y = Y });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
