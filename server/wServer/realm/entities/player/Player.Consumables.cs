using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private void UseLevelTwenty()
        {
            if (Level >= 20) return;
            Experience = Math.Max(Experience, GetLevelExp(20));
            while (CheckLevelUp()) { }
            UpdateCount++;
        }

        private void UseExperience(int amount)
        {
            if (Level >= 20 || amount <= 0) return;
            Experience += amount;
            while (CheckLevelUp()) { }
            UpdateCount++;
        }

        private Item createdForSlot;
        private ItemData usedData;

        private bool UseCreateObject(Item item)
        {
            var gives = new List<Item>();
            foreach (var eff in item.ActivateEffects.Where(e => e.Effect == ActivateEffects.CreateObject))
            {
                if (eff.ClassIds.Length > 0 && !eff.ClassIds.Contains(ObjectType)) continue;
                ushort type;
                if (eff.Id == null || !Manager.GameData.IdToObjectType.TryGetValue(eff.Id, out type) || !Manager.GameData.Items.ContainsKey(type))
                {
                    SendError(eff.Id + " is not in the game yet.");
                    return false;
                }
                gives.Add(Manager.GameData.Items[type]);
            }
            if (gives.Count == 0)
            {
                SendError("Your class cannot use this item.");
                return false;
            }
            return GiveItems(item, gives);
        }

        private bool GiveItems(Item item, List<Item> gives)
        {
            var free = new List<int>();
            for (int i = 4; i < Inventory.Length; i++)
                if (Inventory[i] == null) free.Add(i);
            int ownSlot = item.Consumable ? 1 : 0;
            if (free.Count < gives.Count - ownSlot)
            {
                SendError("Your inventory is full.");
                return false;
            }
            for (int i = ownSlot; i < gives.Count; i++)
            {
                Inventory[free[i - ownSlot]] = gives[i];
                Inventory.Data[free[i - ownSlot]] = BoundAs(item, usedData, null);
            }
            if (ownSlot == 1) createdForSlot = gives[0];
            UpdateCount++;
            return true;
        }

        internal bool TransformInto(int skin, int durationMs)
        {
            if (skin < 0 || !Manager.GameData.ObjectTypeToElement.ContainsKey((ushort)skin))
            {
                Missing("SelfTransform skin", "0x" + skin.ToString("x4"));
                return false;
            }
            long until = Environment.TickCount64 + durationMs;
            transformSkin = skin;
            transformUntil = until;
            UpdateCount++;
            Owner.Timers.Add(new WorldTimer(Math.Max(1, durationMs), (w, t) =>
            {
                if (transformUntil != until) return;
                transformSkin = -1;
                UpdateCount++;
            }));
            return true;
        }

        private const float GroupTransformRadius = 8;

        private void UseGroupTransform(ActivateEffect eff)
        {
            if (!TransformInto(eff.TransformSkin, eff.DurationMS)) return;
            this.AOE(GroupTransformRadius, true, e =>
            {
                var plr = e as Player;
                if (plr != null && plr != this) plr.TransformInto(eff.TransformSkin, eff.DurationMS);
            });
        }

        private void UseLethalStrike(ActivateEffect eff)
        {
            lethalFlat = eff.IgnoreFlat;
            lethalPerc = eff.IgnorePerc;
            lethalUntil = Environment.TickCount64 + eff.DurationMS;
            ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.LethalStrike, DurationMS = eff.DurationMS });
        }

        private World markWorld;
        private Position markPos;
        private long markUntil = Environment.TickCount64;
        private const float MarkAuraRadius = 3, MarkBlastRadius = 5;
        private const int MarkBlastDamage = 1000, MarkArmoredMs = 5000;

        private bool UseMarkAndTeleport(RealmTime time, ActivateEffect eff)
        {
            bool marked = markWorld == Owner && Environment.TickCount64 - markUntil < 0;
            if (!marked)
            {
                markWorld = Owner;
                markPos = new Position { X = X, Y = Y };
                long until = markUntil = Environment.TickCount64 + Math.Max(1000, eff.MaxWaitMS);
                BroadcastSync(new ShowEffectPacket
                {
                    EffectType = EffectType.AreaBlast,
                    TargetId = Id,
                    Color = new ARGB(0xffff0000),
                    PosA = new Position { X = MarkAuraRadius }
                }, p => this.Dist(p) < 25);
                SendInfo("Location has been marked.");
                MarkAura(until);
                return true;
            }
            if (!Owner.AllowAbilityTeleport)
            {
                SendError("Teleporting is disabled.");
                return false;
            }
            string closed = Owner.ArrivalRefusal(this, markPos.X, markPos.Y);
            if (closed != null) { SendError(closed); return false; }
            markUntil = Environment.TickCount64;
            ServerTeleport(markPos.X, markPos.Y);
            this.AOE(MarkBlastRadius, false, e =>
            {
                var enemy = e as Enemy;
                if (enemy != null && !enemy.HasConditionEffect(ConditionEffects.Invincible)) enemy.Damage(this, time, MarkBlastDamage, false, false, null);
            });
            ArmorAround(Owner, markPos);
            BroadcastSync(new Packet[]
            {
                new ShowEffectPacket { EffectType = EffectType.Teleport, TargetId = Id, PosA = new Position { X = X, Y = Y }, Color = new ARGB(0xFFFFFFFF) },
                new ShowEffectPacket { EffectType = EffectType.AreaBlast, TargetId = Id, Color = new ARGB(0xffff0000), PosA = new Position { X = MarkBlastRadius } }
            }, p => this.Dist(p) < 25);
            return true;
        }

        private static void ArmorAround(World world, Position at)
        {
            foreach (var plr in world.Players.Values)
                if (MathsUtils.DistSqr(plr.X, plr.Y, at.X, at.Y) <= MarkBlastRadius * MarkBlastRadius)
                    plr.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Armored, DurationMS = MarkArmoredMs });
        }

        private void MarkAura(long until)
        {
            var world = Owner;
            var pos = markPos;
            Action<World> pulse = null;
            pulse = w =>
            {
                if (Owner != world) return;
                if (Environment.TickCount64 - until >= 0)
                {
                    ArmorAround(w, pos);
                    return;
                }
                foreach (var plr in w.Players.Values)
                {
                    if (MathsUtils.DistSqr(plr.X, plr.Y, pos.X, pos.Y) > MarkAuraRadius * MarkAuraRadius) continue;
                    plr.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Berserk, DurationMS = 1000 });
                }
                Manager.Logic.AddPendingAction(_ => w.Timers.Add(new WorldTimer(500, (w2, t) => pulse(w2))), PendingPriority.Creation);
            };
            pulse(world);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
