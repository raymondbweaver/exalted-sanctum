using db;
using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        public void UseItem(RealmTime time, int objId, int slot, Position pos, int arrivedMs)
        {
            var container = Owner.GetEntity(objId) as IContainer;
            if (container == null || slot < 0 || slot >= container.Inventory.Length) return;
            if (container != this && (container is Player || !wServer.networking.handlers.UsePortalPacketHandler.InReach(this, (Entity)container, "UseItem from " + ((Entity)container).Name)))
                return;
            var owners = (container as Container)?.BagOwners;
            if (owners?.Length > 0 && Array.IndexOf(owners, AccountId) == -1) return;
            Item item = container.Inventory[slot];
            if (item == null) return;
            if (container is worlds.Vault.GiftStorage)
            {
                SendError("You must move it to your inventory first.");
                return;
            }
            if (item.QuickSlotOnly)
            {
                SendError("This item can only be used from a quick slot.");
                return;
            }
            if (container is worlds.Vault.PotionStorage && this.Dist(container as Entity) > worlds.Vault.VaultStorage.Range) return;
            bool abilitySlot = container == this && slot == 1;
            if (!item.Consumable && item.SlotType != 10 && !(abilitySlot && item.SlotType == SlotTypes[1]))
            {
                RefuseUse(UseRefusedSlot, item.ObjectId + " is not in the ability slot (slot " + slot + (container == this ? "" : " of " + ((Entity)container).Name) + ")");
                return;
            }
            int earlyMs = 0;
            if (abilitySlot && !item.Consumable && !AbilityReady(arrivedMs, out earlyMs))
            {
                RefuseUse(UseRefusedCooldown, item.ObjectId + " used " + earlyMs + " ms before its cooldown ended");
                return;
            }
            if (item.Consumable && !ConsumableReady(item, arrivedMs)) { ResendSlots((Entity)container); return; }
            ItemData itemData = container.Inventory.Data[slot];
            int packSlots = item.BackpackSlots > 0 ? (container == this ? BackpackGrant(item) : -1) : 0;
            if (packSlots < 0)
            {
                ResendSlots(this);
                return;
            }
            if (abilitySlot) pos = CastAim(ActivatesOf(item, slot), pos);
            createdForSlot = null;
            chestUseContainer = container;
            usedData = itemData;
            bool use = Activate(time, item, itemData, slot, pos);
            usedData = null;
            chestUseContainer = null;
            Item created = createdForSlot;
            createdForSlot = null;
            if (use && packSlots > 0)
                GrowInventory(BaseSlots + packSlots);

            if ((item.Consumable && (itemData == null || !itemData.MultiUse)) && use)
            {
                if (item.XpBoost != null)
                    XpBoost = item.XpBoost;
                UseLootBoost(item);
                Item exchanged = ExchangeFor(item);
                if (exchanged != null)
                {
                    container.Inventory[slot] = exchanged;
                    container.Inventory.Data[slot] = null;
                }
                else if (created != null)
                {
                    container.Inventory[slot] = created;
                    container.Inventory.Data[slot] = BoundAs(item, itemData, null);
                }
                else if (item.SuccessorId != null)
                    container.Inventory[slot] =
                        Manager.GameData.Items[Manager.GameData.IdToObjectType[item.SuccessorId]];
                else
                {
                    container.Inventory[slot] = null;
                    container.Inventory.Data[slot] = null;
                } 
                (container as Entity).UpdateCount++;
                UpdateCount++;
            }
            if (use && item.Potion)
            {
                if (!item.ActivateEffects.Any(a => a.Effect == ActivateEffects.LevelTwenty)) fames.DrinkPot();
            }
            else if (use && container == this && slot == 1)
                fames.UseAbility();
            if (use && abilitySlot && !item.Consumable) AbilityUsed(item, arrivedMs);
            if (use && item.Consumable) ConsumableUsed(item, arrivedMs);
            if (use && container == this && slot == 1)
                RunAbilityProcs(time, pos);
        }

        private void UnlockCharSlot()
        {
            int accId = AccountId;
            DatabaseStep(db =>
            {
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = "UPDATE accounts SET maxCharSlot = maxCharSlot + 1 WHERE id=@accId";
                    cmd.Parameters.AddWithValue("@accId", accId);
                    cmd.ExecuteNonQuery();
                }
                return true;
            }, (ok, error) =>
            {
                if (error != null) { SendError("The character slot could not be unlocked: the database failed."); return; }
                SendInfo("A character slot has been unlocked!");
            });
        }

        private Item ExchangeFor(Item item)
        {
            var eff = item.ActivateEffects.FirstOrDefault(e => e.Effect == ActivateEffects.Exchange);
            ushort type;
            Item into;
            return eff != null && eff.Id != null && Manager.GameData.IdToObjectType.TryGetValue(eff.Id, out type) &&
                Manager.GameData.Items.TryGetValue(type, out into) ? into : null;
        }

        private void UnlockSkin(Item item, ItemData itemData, int slot, int skinType)
        {
            var stacks = new List<ushort>();
            for (int left = ExaltedSanctum.Protocol.ForgeRules.SkinCrystals(item.ItemTier, item.Soulbound); left > 0; left -= ExaltedSanctum.Protocol.ForgeRules.CrystalStack)
            {
                ushort crystal;
                if (!Manager.GameData.IdToObjectType.TryGetValue("Crystal of Fortune x" + Math.Min(left, ExaltedSanctum.Protocol.ForgeRules.CrystalStack), out crystal)) { stacks.Clear(); break; }
                stacks.Add(crystal);
            }
            int accId = AccountId;
            var acc = Client.Account;
            string data = new ItemData { Soulbound = true }.GetJson();
            DatabaseStep(db =>
            {
                if (db.AddOwnedSkin(accId, skinType)) { db.ReadOwnedSkins(acc); return null; }
                var gifts = new List<Database.Gift>();
                foreach (var crystal in stacks)
                    gifts.Add(new Database.Gift { Id = db.AddGift(acc.Storage, crystal, data), Type = crystal, Data = data });
                return gifts;
            }, (gifts, error) =>
            {
                if (error == null && gifts == null)
                {
                    SendInfo("New skin unlocked successfully. Change skins in your Vault, or start a new character to use.");
                    return;
                }
                if (error == null && gifts.Count > 0)
                {
                    var vault = Owner as worlds.Vault;
                    if (vault != null) foreach (var gift in gifts) vault.GiftArrived(gift);
                    SendInfo("Skin successfully dismantled. Crystals of Fortune have been sent to your gift chest!");
                    return;
                }
                GiveOrGift(item, itemData, slot);
                SendError(error != null ? "The skin could not be unlocked, try again." : "The skin is already unlocked and the item can’t be exchanged for Crystals of Fortune.");
            });
        }

        private void ActivateShoot(RealmTime time, Item item, Position target, int bonus = 0, int attack = 0, Position? from = null)
        {
            Position at = from ?? new Position { X = X, Y = Y };
            double arcGap = item.ArcGap * Math.PI / 180;
            double startAngle = Math.Atan2(target.Y - at.Y, target.X - at.X) - (item.NumProjectiles - 1) / 2.0 * arcGap;
            ProjectileDesc prjDesc = item.Projectiles[attack < item.Projectiles.Length ? attack : 0];

            for (int i = 0; i < item.NumProjectiles; i++)
            {
                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                Projectile proj = CreateProjectile(prjDesc, item.ObjectType,
                    (int)statsMgr.GetAttackDamage(prjDesc.MinDamage, prjDesc.MaxDamage) + bonus,
                    time.tickTimes, at, (float)(startAngle + arcGap * i), 1);
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                BroadcastSync(new AllyShootPacket
                {
                    OwnerId = Id,
                    Angle = proj.Angle,
                    ContainerType = item.ObjectType,
                    BulletId = proj.ProjectileId,
                    Damage = proj.Damage,
                    Position = at
                }, p => this.Dist(p) < 25);
            }
        }

        private int abilityShotCounter;

        private void PoisonEnemy(Enemy enemy, ActivateEffect eff)
        {
            var remainingDmg = (int)StatsManager.GetEnemyDamage(enemy, eff.TotalDamage, enemy.Defense);
            if (eff.DurationMS <= 0)
            {
                enemy.Damage(this, Manager.Logic.globalTime, remainingDmg, true, false, null);
                return;
            }
            int chunks = Math.Max(1, (eff.DurationMS + 999) / 1000);
            long next = -1;
            WorldTimer tmr = null;
            tmr = new WorldTimer(100, (w, t) =>
            {
                if (enemy.Owner == null) return;
                w.BroadcastPacket(new ShowEffectPacket
                {
                    EffectType = EffectType.Dead,
                    TargetId = enemy.Id,
                    Color = new ARGB(0xffddff00)
                }, null);

                if (next < 0) next = t.tickTimes;
                if (t.tickTimes >= next)
                {
                    int thisDmg = remainingDmg / chunks;
                    enemy.Damage(this, t, thisDmg, true, false, null);
                    remainingDmg -= thisDmg;
                    if (--chunks <= 0 || remainingDmg <= 0) return;
                    next += 1000;
                }

                tmr.Reset();
                w.Manager.Logic.AddPendingAction(_ => w.Timers.Add(tmr), PendingPriority.Creation);
            });
            Owner.Timers.Add(tmr);
        }

        private bool CanTeleportTo(Item item, Position target)
        {
            foreach (ActivateEffect eff in ActivatesOf(item, 1))
                if (eff.Effect == ActivateEffects.Teleport)
                {
                    if (eff.MaximumDistance > 0 && MathsUtils.DistSqr(target.X, target.Y, X, Y) > eff.MaximumDistance * eff.MaximumDistance)
                    {
                        return false;
                    }
                    return TileSent((int)target.X, (int)target.Y) && this.Validate(target.X, target.Y) && Owner.ArrivalRefusal(this, target.X, target.Y) == null;
                }
            return true;
        }

        private int ClassStatMax(int idx)
        {
            var el = Manager.GameData.ObjectTypeToElement[ObjectType].Element(StatsManager.StatsIndexToName(idx));
            var max = el?.Attribute("max");
            return max != null ? int.Parse(max.Value) : -1;
        }

        private static readonly string[] PotionStatNames =
            { "Life", "Mana", "Attack", "Defense", "Speed", "Vitality", "Wisdom", "Dexterity" };

        private string MaxedIncrementStat(Item item)
        {
            string maxed = null;
            foreach (ActivateEffect eff in item.ActivateEffects)
            {
                if (eff.Effect != ActivateEffects.IncrementStat || eff.Amount <= 0) continue;
                int idx = BoostIndex(eff.Stats);
                if (idx < 0) continue;
                int max = ClassStatMax(idx);
                if (max < 0 || Stats[idx] < max) return null;
                maxed = PotionStatNames[idx];
            }
            return maxed;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
