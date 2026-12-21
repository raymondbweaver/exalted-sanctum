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
        public void CleansePlayersInRange(float range)
        {
            this.AOE(range, true, player =>
            {
                var plr = (player as Player);
                if (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)
                    return;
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

            if ((item.Consumable && (itemData != null ? !itemData.MultiUse : true)) && use)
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
                    Color = new ARGB(0xff000000)
                });
                if (newHp - player.HP > 0)
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xff00ff00),
                        ObjectId = player.Id,
                        Text = "+ " + (newHp - player.HP)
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
                    Color = new ARGB(0xff000000)
                });
                if (newMp - player.MP > 0)
                {
                    pkts.Add(new NotificationPacket
                    {
                        Color = new ARGB(0xff64B5F6),
                        ObjectId = player.Id,
                        Text = "+ " + (newMp - player.MP)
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

        private static void ActivateHealHp(Player player, Player healer, int amount, List<Packet> pkts)
        {
            if (healer.PvP && (healer.Team == 0 || player.Team != healer.Team) && player != healer)
                return;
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
                        Text = "+ " + (newHp - player.HP)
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

        private static void ActivateHealMp(Player player, Player healer, int amount, List<Packet> pkts)
        {
            if (healer.PvP && (healer.Team == 0 || player.Team != healer.Team) && player != healer)
                return;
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
                    gifts.Add(new Database.Gift { Id = db.AddGift(accId, crystal, data), Type = crystal, Data = data });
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
                    return TileSent((int)target.X, (int)target.Y) && this.Validate(target.X, target.Y);
                }
            return true;
        }

        private static int IncrementStatIndex(StatsType stat)
        {
            switch (stat)
            {
                case StatsType.MaximumHP: return 0;
                case StatsType.MaximumMP: return 1;
                case StatsType.Attack: return 2;
                case StatsType.Defense: return 3;
                case StatsType.Speed: return 4;
                case StatsType.Vitality: return 5;
                case StatsType.Wisdom: return 6;
                case StatsType.Dexterity: return 7;
            }
            return -1;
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
                int idx = IncrementStatIndex((StatsType)eff.Stats);
                if (idx < 0) continue;
                int max = ClassStatMax(idx);
                if (max < 0 || Stats[idx] < max) return null;
                maxed = PotionStatNames[idx];
            }
            return maxed;
        }

        private bool Activate(RealmTime time, Item item, ItemData data, int itemSlot, Position target)
        {
            if (item.AddsQuickslot) return UseQuickslotBelt();
            if (item.SaddlebagSlots > 0) return UseSaddlebagExtender(item);
            int needStars = KeyStars.Needed(item);
            if (needStars > 0 && !HasStars(needStars))
            {
                SendError(KeyStars.Sentence(item, needStars));
                return false;
            }
            if (item.ObjectId == worlds.OryxmaniaRumble.KeyId) return worlds.OryxmaniaRumble.UseKey(this);
            string maxedStat = MaxedIncrementStat(item);
            if (maxedStat != null)
            {
                SendError(maxedStat + " is already maxed.");
                return false;
            }
            if (item.Consumable && !CanBeHealed && item.ActivateEffects.Any(a => a.Effect == ActivateEffects.Heal || a.Effect == ActivateEffects.HealNova) &&
                !item.ActivateEffects.Any(a => a.Effect == ActivateEffects.RemoveNegativeConditions || a.Effect == ActivateEffects.RemoveNegativeConditionsSelf))
                return false;
            if ((item.Consumable && item.ActivateEffects.Length > 0 && item.ActivateEffects.All(a => a.Effect == ActivateEffects.Unknown)) ||
                (item.SlotType == 10 && item.ActivateEffects.Length == 0 && item.BackpackSlots == 0 && item.XpBoost == null && item.BoostTimer == 0 && item.SuccessorId == null))
            {
                System.Xml.Linq.XElement food;
                bool petFood = Manager.GameData.ObjectTypeToElement.TryGetValue(item.ObjectType, out food) && food.Element("PetFood") != null;
                SendError(petFood ? "Used to feed your pet in the pet yard" : "This item cannot be used here yet.");
                return false;
            }
            if (item.ActivateEffects.Any(a => a.OnlyIn == "vault") && !(Owner is worlds.Vault))
            {
                SendError("Only usable in the Vault.");
                return false;
            }
            if (item.ObjectId.StartsWith("City Cat Bell ", StringComparison.Ordinal) && !(Owner is worlds.GameWorld))
                return false;
            if (item.ActivateEffects.Any(a => a.OnlyIn == "realm") && !(Owner is worlds.GameWorld))
            {
                SendError("Only usable in the Realm.");
                return false;
            }
            var areaKey = item.ActivateEffects.FirstOrDefault(a => a.Effect == ActivateEffects.Create && !string.IsNullOrEmpty(a.OnlyInArea));
            if (areaKey != null)
            {
                var areas = areaKey.OnlyInArea.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(a => a.Trim()).ToArray();
                if (!areas.Contains(Owner.Name))
                {
                    SendError("This item can only be used in " + string.Join(" or ", areas) + ".");
                    return false;
                }
            }
            var block = itemSlot == 1 ? CurrentAbility(item) : null;
            int mpCost = AbilityMpCost(item, block);
            if (!item.Consumable && (itemSlot == 1 || item.MpCost > 0) && HasConditionEffect(ConditionEffects.Silenced))
                return false;
            if (itemSlot == 1 && (HasConditionEffect(ConditionEffects.Paralyzed) || HasConditionEffect(ConditionEffects.Petrified)) &&
                (block != null ? block.ActivateEffects : item.ActivateEffects).Any(a => a.Name == "ChannelDash"))
                return false;
            if (item.Consumable && HasConditionEffect(ConditionEffects.Drought))
                return false;
            if (MP < mpCost)
                return false;
            if (!CanTeleportTo(item, target))
            {
                SendError("You can only teleport to a spot you can see.");
                return false;
            }
            MP -= mpCost;
            bool success = true;
            bool portalOpened = false;
            foreach (ActivateEffect baseEff in ActivatesOf(item, itemSlot).OrderBy(e => e.Effect == ActivateEffects.Heal || e.Effect == ActivateEffects.HealNova ? 1 : 0))
            {
                ActivateEffect eff = baseEff.ScaledFor(ScalingStatValue(baseEff)).WisFor(ProcStatValue((int)StatsType.Wisdom));
                switch (eff.Effect)
                {
                    case ActivateEffects.BulletNova:
                        {
                            ProjectileDesc prjDesc = item.Projectiles[0];
                            int novaShots = Math.Min(64, eff.NumShots > 0 ? eff.NumShots : item.NumProjectiles > 1 ? item.NumProjectiles : 20);
                            double novaStep = (item.ArcGap * novaShots >= 350 && item.ArcGap * novaShots <= 361) ? item.ArcGap * Math.PI / 180 : Math.PI * 2 / novaShots;
                            var batch = new Packet[novaShots + 1];
                            uint s = Random.CurrentSeed;
                            Random.CurrentSeed = (uint)(s * time.tickTimes);
                            for (int i = 0; i < novaShots; i++)
                            {
                                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                                Projectile proj = CreateProjectile(prjDesc, item.ObjectType,
                                    (int)statsMgr.GetAttackDamage(prjDesc.MinDamage, prjDesc.MaxDamage) + eff.DamageBonus,
                                    time.tickTimes, target, (float)(i * novaStep));
                                Owner.EnterWorld(proj);
                                fames.Shoot(proj);
                                batch[i] = new ShootPacket
                                {
                                    BulletId = proj.ProjectileId,
                                    OwnerId = Id,
                                    ContainerType = item.ObjectType,
                                    Position = target,
                                    Angle = proj.Angle,
                                    Damage = (short)proj.Damage
                                };
                            }
                            Random.CurrentSeed = s;
                            batch[novaShots] = new ShowEffectPacket
                            {
                                EffectType = EffectType.Trail,
                                PosA = target,
                                TargetId = Id,
                                Color = new ARGB(0xFF000000)
                            };
                            BroadcastSync(batch, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.Shoot:
                        {
                            ActivateShoot(time, item, target, eff.DamageBonus, block != null ? block.AttackIndex : 0);
                        }
                        break;
                    case ActivateEffects.BulletCreate:
                        ActivateBulletCreate(time, item, block, eff, target);
                        break;
                    case ActivateEffects.DamageNova:
                        ActivateDamageNova(eff, target);
                        break;
                    case ActivateEffects.EffectBlast:
                        ActivateEffectBlast(eff, target);
                        break;
                    case ActivateEffects.DazeBlast:
                        ActivateDazeBlast(time, eff, target);
                        break;
                    case ActivateEffects.StatBoostSelf:
                        {
                            var idx = -1;
                            switch ((StatsType)eff.Stats)
                            {
                                case StatsType.MaximumHP:
                                    idx = 0;
                                    break;
                                case StatsType.MaximumMP:
                                    idx = 1;
                                    break;
                                case StatsType.Attack:
                                    idx = 2;
                                    break;
                                case StatsType.Defense:
                                    idx = 3;
                                    break;
                                case StatsType.Speed:
                                    idx = 4;
                                    break;
                                case StatsType.Vitality:
                                    idx = 5;
                                    break;
                                case StatsType.Wisdom:
                                    idx = 6;
                                    break;
                                case StatsType.Dexterity:
                                    idx = 7;
                                    break;
                            }
                            AddTimedBoost(item.ObjectType, eff.Channel, idx, eff.Amount, eff.DurationMS);
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.Potion,
                                TargetId = Id,
                                Color = new ARGB(0xffffffff)
                            }, null);
                        }
                        break;
                    case ActivateEffects.StatBoostAura:
                        {
                            int idx = -1;
                            switch ((StatsType)eff.Stats)
                            {
                                case StatsType.MaximumHP:
                                    idx = 0;
                                    break;
                                case StatsType.MaximumMP:
                                    idx = 1;
                                    break;
                                case StatsType.Attack:
                                    idx = 2;
                                    break;
                                case StatsType.Defense:
                                    idx = 3;
                                    break;
                                case StatsType.Speed:
                                    idx = 4;
                                    break;
                                case StatsType.Vitality:
                                    idx = 5;
                                    break;
                                case StatsType.Wisdom:
                                    idx = 6;
                                    break;
                                case StatsType.Dexterity:
                                    idx = 7;
                                    break;
                            }
                            int s = eff.Amount;
                            this.AOE(eff.Range, true, player =>
                            {
                                var plr = (player as Player);
                                if (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)
                                    return;
                                plr.AddTimedBoost(item.ObjectType, eff.Channel, idx, s, eff.DurationMS);
                            });
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xffffffff),
                                PosA = new Position { X = eff.Range }
                            }, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.ConditionEffectSelf:
                        {
                            ApplyConditionEffect(new ConditionEffect
                            {
                                Effect = eff.ConditionEffect.Value,
                                DurationMS = eff.DurationMS
                            });
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xffffffff),
                                PosA = new Position { X = 1 }
                            }, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.ConditionEffectAura:
                        {
                            this.AOE(eff.Range, true, player =>
                            {
                                var plr = (player as Player);
                                if (PvP && (plr.Team == 0 || plr.Team != Team) && plr != this)
                                    return;
                                player.ApplyConditionEffect(new ConditionEffect
                                {
                                    Effect = eff.ConditionEffect.Value,
                                    DurationMS = eff.DurationMS
                                });
                            });
                            uint color = 0xff000000 | (eff.Color ?? 0xffffffu);
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(color),
                                PosA = new Position { X = eff.Range }
                            }, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.Heal:
                        {
                            var pkts = new List<Packet>();
                            ActivateHealHp(this, this, eff.Amount, pkts);
                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.HealNova:
                        {
                            if (eff.Damage > 0) { HealNovaBurst(time, eff); break; }
                            var pkts = new List<Packet>();
                            this.AOE(eff.Range, true,
                                player => { ActivateHealHp(player as Player, this, eff.Amount, pkts); });
                            pkts.Add(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xe91e63),
                                PosA = new Position { X = eff.Range }
                            });
                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.Magic:
                        {
                            var pkts = new List<Packet>();
                            ActivateHealMp(this, this, eff.Amount, pkts);
                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.MagicNova:
                        {
                            var pkts = new List<Packet>();
                            this.AOE(eff.Range, true,
                                player => { ActivateHealMp(player as Player, this, eff.Amount, pkts); });
                            pkts.Add(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xe91e63),
                                PosA = new Position { X = eff.Range }
                            });
                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.Teleport:
                        {
                            if (!Owner.AllowAbilityTeleport)
                            {
                                SendError("Teleporting is disabled.");
                                break;
                            }
                            ServerTeleport(target.X, target.Y);
                            foreach (Player i in Owner.Players.Values)
                                if (this.Dist(i) < 25)
                                    if ((PvP && i.Team != 0 && i.Team == Team) || !PvP)
                                        i.Client.SendPackets(new Packet[]
                                        {
                                        new ShowEffectPacket
                                        {
                                            EffectType = EffectType.Teleport,
                                            TargetId = Id,
                                            PosA = new Position
                                            {
                                                X = X,
                                                Y = Y
                                            },
                                            Color = new ARGB(0xFFFFFFFF)
                                        }
                                        });
                        }
                        break;
                    case ActivateEffects.VampireBlast:
                        ActivateVampireBlast(time, eff, target);
                        break;
                    case ActivateEffects.Trap:
                        {
                            ThrowTrap(eff, target);
                        }
                        break;
                    case ActivateEffects.StasisBlast:
                        {
                            var pkts = new List<Packet>();

                            pkts.Add(new ShowEffectPacket
                            {
                                EffectType = EffectType.Concentrate,
                                TargetId = Id,
                                PosA = target,
                                PosB = new Position { X = target.X + 3, Y = target.Y },
                                Color = new ARGB(0xffffffff)
                            });
                            Owner.AOE(target, 3, false, enemy =>
                            {
                                if (enemy is Enemy unseen && unseen.Hidden) return;
                                if (enemy.HasConditionEffect(ConditionEffects.StasisImmune) || enemy.ObjectDesc.StasisImmune)
                                {
                                    pkts.Add(new NotificationPacket
                                    {
                                        ObjectId = enemy.Id,
                                        Color = new ARGB(0xff00ff00),
                                        Text = "Immune"
                                    });
                                }
                                else if (!enemy.HasConditionEffect(ConditionEffects.Stasis))
                                {
                                    enemy.ApplyConditionEffect(
                                        new ConditionEffect
                                        {
                                            Effect = ConditionEffectIndex.Stasis,
                                            DurationMS = eff.DurationMS
                                        },
                                        new ConditionEffect
                                        {
                                            Effect = ConditionEffectIndex.Confused,
                                            DurationMS = eff.DurationMS
                                        }
                                        );
                                }
                                Owner.Timers.Add(new WorldTimer(eff.DurationMS, (world, t) => enemy.ApplyConditionEffect(new ConditionEffect
                                {
                                    Effect = ConditionEffectIndex.StasisImmune,
                                    DurationMS = 3000
                                })));
                                pkts.Add(new NotificationPacket
                                {
                                    ObjectId = enemy.Id,
                                    Color = new ARGB(0xffff0000),
                                    Text = "Stasis"
                                });
                            });
                            if (PvP)
                            {
                                Owner.AOE(target, 3, true, enemy =>
                                {
                                    var plr = (enemy as Player);
                                    if (!plr.PvP || (plr.PvP && plr.Team != 0 && plr.Team == Team) || plr == this)
                                        return;
                                    if (enemy.HasConditionEffect(ConditionEffects.StasisImmune))
                                    {
                                        pkts.Add(new NotificationPacket
                                        {
                                            ObjectId = enemy.Id,
                                            Color = new ARGB(0xff00ff00),
                                            Text = "Immune"
                                        });
                                    }
                                    else if (!enemy.HasConditionEffect(ConditionEffects.Stasis))
                                    {
                                        if (enemy is Player && Owner.PvP)
                                        {
                                            if (enemy.Id == Id)
                                                return;
                                            enemy.ApplyConditionEffect(
                                                new ConditionEffect
                                                {
                                                    Effect = ConditionEffectIndex.Stasis,
                                                    DurationMS = eff.DurationMS
                                                },
                                                new ConditionEffect
                                                {
                                                    Effect = ConditionEffectIndex.Confused,
                                                    DurationMS = eff.DurationMS
                                                }
                                                );
                                        }
                                        Owner.Timers.Add(new WorldTimer(eff.DurationMS, (world, t) => enemy.ApplyConditionEffect(new ConditionEffect
                                        {
                                            Effect = ConditionEffectIndex.StasisImmune,
                                            DurationMS = 3000
                                        })));
                                        pkts.Add(new NotificationPacket
                                        {
                                            ObjectId = enemy.Id,
                                            Color = new ARGB(0xffff0000),
                                            Text = "Stasis"
                                        });
                                    }
                                });
                            }
                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.Decoy:
                        {
                            SpawnDecoy(eff.ObjectId, eff.DurationMS, eff.DecoySpeed, item, eff.NumShots);
                        }
                        break;
                    case ActivateEffects.Lightning:
                        {
                            if (!PvP)
                                AbilityLightning(time, eff, target);
                            if (PvP)
                            {
                                Player start = null;
                                double angle = Math.Atan2(target.Y - Y, target.X - X);
                                double diff = Math.PI / 3;
                                Owner.AOE(target, 6, true, enemy =>
                                {
                                    var plr = (enemy as Player);
                                    if (!plr.PvP || (plr.PvP && plr.Team != 0 && plr.Team == Team) || plr == this)
                                        return;
                                    double x = Math.Atan2(enemy.Y - Y, enemy.X - X);
                                    if (Math.Abs(angle - x) < diff)
                                    {
                                        start = enemy as Player;
                                        diff = Math.Abs(angle - x);
                                    }
                                });
                                if (start == null)
                                    break;

                                Player current = start;
                                var targets = new Player[Math.Min(15, eff.MaxTargets + eff.MaxTargetsBonus)];
                                for (int i = 0; i < targets.Length; i++)
                                {
                                    targets[i] = current;
                                    var next = current.GetNearestEntity(8, true,
                                        enemy =>
                                            enemy is Player && enemy.Id != Id &&
                                            Array.IndexOf(targets, enemy) == -1 &&
                                            (enemy as Player).PvP &&
                                            ((enemy as Player).Team == 0 || (enemy as Player).Team != Team) &&
                                            this.Dist(enemy) <= 6) as Player;

                                    if (next == null) break;
                                    current = next;
                                }

                                var pkts = new List<Packet>();
                                for (int i = 0; i < targets.Length; i++)
                                {
                                    if (targets[i] == null) break;
                                    Entity prev = i == 0 ? this : targets[i - 1];
                                    targets[i].Damage(eff.TotalDamage, targets[i], false, true, 0.20f);
                                    if (eff.ConditionEffect != null)
                                        targets[i].ApplyConditionEffect(new ConditionEffect
                                        {
                                            Effect = eff.ConditionEffect.Value,
                                            DurationMS = (int)(eff.EffectDuration * 1000)
                                        });
                                    pkts.Add(new ShowEffectPacket
                                    {
                                        EffectType = EffectType.Lightning,
                                        TargetId = prev.Id,
                                        Color = new ARGB(0xffff0088),
                                        PosA = new Position
                                        {
                                            X = targets[i].X,
                                            Y = targets[i].Y
                                        },
                                        PosB = new Position { X = 350 }
                                    });
                                }
                                BroadcastSync(pkts, p => this.Dist(p) < 25);
                            }
                        }
                        break;
                    case ActivateEffects.PoisonGrenade:
                        {
                            ThrowPoison(eff, target);
                        }
                        break;
                    case ActivateEffects.RemoveNegativeConditions:
                        {
                            CleansePlayersInRange(eff.Range);
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xffffffff),
                                PosA = new Position { X = eff.Range }
                            }, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.RemoveNegativeConditionsSelf:
                        {
                            ApplyConditionEffect(NegativeEffs);
                            BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.AreaBlast,
                                TargetId = Id,
                                Color = new ARGB(0xffffffff),
                                PosA = new Position { X = 1 }
                            }, p => this.Dist(p) < 25);
                        }
                        break;
                    case ActivateEffects.IncrementStat:
                        {
                            int idx = -1;
                            string x = "";
                            switch ((StatsType)eff.Stats)
                            {
                                case StatsType.MaximumHP:
                                    x = "Life";
                                    idx = 0;
                                    break;
                                case StatsType.MaximumMP:
                                    x = "Mana";
                                    idx = 1;
                                    break;
                                case StatsType.Attack:
                                    x = "Attack";
                                    idx = 2;
                                    break;
                                case StatsType.Defense:
                                    x = "Defense";
                                    idx = 3;
                                    break;
                                case StatsType.Speed:
                                    x = "Speed";
                                    idx = 4;
                                    break;
                                case StatsType.Vitality:
                                    x = "Vitality";
                                    idx = 5;
                                    break;
                                case StatsType.Wisdom:
                                    x = "Wisdom";
                                    idx = 6;
                                    break;
                                case StatsType.Dexterity:
                                    x = "Dexterity";
                                    idx = 7;
                                    break;
                            }
                            if (idx < 0) break;
                            Stats[idx] += eff.Amount;

                            client.Player.SendInfo("Potion of " + x + "++");

                            int limit =
                                int.Parse(
                                    Manager.GameData.ObjectTypeToElement[ObjectType].Element(
                                        StatsManager.StatsIndexToName(idx)).Attribute("max").Value);
                            if (Stats[idx] > limit)
                                Stats[idx] = limit;
                            if (idx == 0 && BloodRitualLevel != 0) CalculateBoost();
                            UpdateCount++;
                        }
                        break;
                    case ActivateEffects.Create:
                        {
                            if (!success) break;
                            ushort objType;
                            bool known = Manager.GameData.IdToObjectType.TryGetValue(eff.Id, out objType);
                            if (known && Manager.GameData.Items.ContainsKey(objType))
                            {
                                success = GiveItems(item, new List<Item> { Manager.GameData.Items[objType] });
                                break;
                            }
                            if (known && !Manager.GameData.Portals.ContainsKey(objType))
                            {
                                OpenQuestChest(objType);
                                break;
                            }
                            if (!known && portalOpened)
                            {
                                Missing("Create", eff.Id);
                                break;
                            }
                            if (!known || !wServer.networking.handlers.UsePortalPacketHandler.Opens.Contains(objType))
                            {
                                string dungeon = known ? Manager.GameData.Portals[objType].DungeonName : null;
                                if (string.IsNullOrEmpty(dungeon)) dungeon = eff.Id.EndsWith(" Portal") ? eff.Id.Substring(0, eff.Id.Length - 7) : eff.Id;
                                SendError(wServer.networking.handlers.UsePortalPacketHandler.NotInGame(dungeon));
                                success = false;
                                break;
                            }
                            string offSeason = wServer.networking.handlers.UsePortalPacketHandler.SeasonRefusal(objType, Manager);
                            if (offSeason != null)
                            {
                                SendError(offSeason);
                                success = false;
                                break;
                            }
                            string tooClose = wServer.networking.handlers.UsePortalPacketHandler.KeyRefusal(this);
                            if (tooClose != null)
                            {
                                SendError(tooClose);
                                success = false;
                                break;
                            }
                            Entity entity = Resolve(Manager, objType);
                            entity.Move(X, Y);
                            int TimeoutTime = Manager.GameData.Portals[objType].TimeoutTime;
                            string DungeonName = Manager.GameData.Portals[objType].DungeonName;

                            if (entity is Portal opened)
                            {
                                opened.Open(TimeoutTime * 1000);
                                if (data != null && !string.IsNullOrEmpty(data.DungeonMods))
                                    opened.Modifiers = db.DungeonModifiers.Parse(data.DungeonMods, Manager.GameData);
                                else if (!string.IsNullOrEmpty(eff.PredefinedDungeonMods))
                                    opened.Modifiers = db.DungeonModifiers.Parse(db.DungeonModRolls.FromKey(eff.PredefinedDungeonMods), Manager.GameData);
                                var dungeonEvent = DungeonEventBoard.ActiveFor(DungeonName);
                                if (dungeonEvent != null)
                                    opened.Modifiers = db.DungeonModifiers.Parse(ExaltedSanctum.Protocol.DungeonEvents.WithEvent(opened.Modifiers.Text, dungeonEvent), Manager.GameData);
                            }
                            commands.BazaarKick.Opened(entity as Portal, this);
                            Owner.EnterWorld(entity);
                            portalOpened = true;
                            World w = Manager.GetWorld(Owner.Id);

                            Client.SendPacket(new NotificationPacket
                            {
                                Color = new ARGB(0xff00ff00),
                                Text = "Opened by " + Client.Account.Name,
                                ObjectId = Client.Player.Id,
                            });
                            w.BroadcastPacket(new TypedNotificationPacket
                            {
                                Type = NoticeType.PortalOpened,
                                Text = DungeonName,
                                Extra = Client.Account.Name,
                                A = entity.Id
                            }, null);

                        }
                        break;
                    case ActivateEffects.UnlockPortal:

                        Portal portal = this.GetNearestEntity(5, Manager.GameData.IdToObjectType[eff.LockedName]) as Portal;

                        if (portal == null)
                        {
                            SendInfo($"You must be standing on '{eff.LockedName}' to use '{item.ObjectId}'.");
                            return true;
                        }

                        portal.Unlock(eff.DungeonName);

                        BroadcastSync(new ShowEffectPacket
                        {
                            EffectType = EffectType.AreaBlast,
                            Color = new ARGB(0xFFFFFF),
                            PosA = new Position { X = 5 },
                            TargetId = Id
                        });
                        AnnounceUnlock(Owner, eff.DungeonName);

                        break;
                    case ActivateEffects.Dye:
                        if (item.Texture1 != 0)
                        {
                            Texture1 = item.Texture1;
                        }
                        if (item.Texture2 != 0)
                        {
                            Texture2 = item.Texture2;
                        }
                        OwnDye(item);
                        UpdateCount++;
                        break;
                    case ActivateEffects.UnlockForgeBlueprint:
                        if (!LearnBlueprint(eff)) success = false;
                        break;
                    case ActivateEffects.BoostForgeEnergy:
                        if (!BoostForgefire(eff)) success = false;
                        break;
                    case ActivateEffects.IncreaseMaterialCap:
                        if (!RaiseMaterialCap(eff)) success = false;
                        break;
                    case ActivateEffects.Unlock:
                        if (!UnlockStorage(item, data, itemSlot, eff)) success = false;
                        break;
                    case ActivateEffects.Exchange:
                        if (ExchangeFor(item) == null)
                        {
                            SendError("This item cannot be used here yet.");
                            success = false;
                        }
                        break;
                    case ActivateEffects.ChangeObject:
                        if (!ChangeObject(item, eff)) success = false;
                        break;
                    case ActivateEffects.Emote:
                        success = UseEmoteItem(item, data, itemSlot);
                        break;
                    case ActivateEffects.StartAccelerator:
                        success = UseAcceleratorItem(item, data, itemSlot, eff);
                        break;
                    case ActivateEffects.AddDust:
                        if (!UseDustItem(eff)) success = false;
                        break;
                    case ActivateEffects.IncreaseDustCap:
                        if (!RaiseDustCap(eff)) success = false;
                        break;
                    case ActivateEffects.CreatePet:
                        success = HatchEgg(item, itemSlot);
                        break;
                    case ActivateEffects.UnlockPetSkin:
                        success = UnlockPetSkin(item, itemSlot, eff.SkinType);
                        break;
                    case ActivateEffects.UnlockTitle:
                        if (item.ActivateEffects.First(e => e.Effect == ActivateEffects.UnlockTitle) == baseEff) success = UseTitleUnlocker(item, data, itemSlot);
                        break;
                    case ActivateEffects.UnlockGravestone:
                        success = UseGravestoneUnlocker(item, data, itemSlot);
                        break;
                    case ActivateEffects.UnlockEntrance:
                        success = UseEntranceUnlocker(item, data, itemSlot);
                        break;
                    case ActivateEffects.Shader:
                        success = UseStyleItem(item, data, itemSlot);
                        break;
                    case ActivateEffects.PetShader:
                        success = UsePetStyleStone(item, data, itemSlot);
                        break;
                    case ActivateEffects.UnlockSkin:
                        if (Manager.GameData.Skins.ContainsKey((ushort)eff.SkinType))
                        {
                            UnlockSkin(item, data, itemSlot, eff.SkinType);
                        }
                        else
                        {
                            success = false;
                            SendError("Invalid skin type.");
                        }
                        break;
                    case ActivateEffects.ShurikenAbility:
                        ShurikenPress(item, itemSlot, block, baseEff, eff);
                        break;
                    case ActivateEffects.DamageMultAura:
                    case ActivateEffects.DetonateHex:
                    case ActivateEffects.ClearConditionEffectSelf:
                    case ActivateEffects.ClearConditionEffectAura:
                    case ActivateEffects.BoostRange:
                    case ActivateEffects.GenericActivate:
                        ActivateKind(time, item, itemSlot, eff, target);
                        break;
                    case ActivateEffects.RaiseDead:
                    case ActivateEffects.ObjectToss:
                    case ActivateEffects.SpawnCreep:
                        ActivateSummon(time, eff, target);
                        break;
                    case ActivateEffects.Pet:
                        ActivatePet(eff);
                        break;
                    case ActivateEffects.Sneak:
                        ActivateSneak(eff);
                        break;
                    case ActivateEffects.ChannelDash:
                        ActivateChannelDash(time, item, itemSlot, eff, target);
                        break;
                    case ActivateEffects.LevelTwenty:
                        UseLevelTwenty();
                        break;
                    case ActivateEffects.ShowInfoPopup:
                        break;
                    case ActivateEffects.CreateObject:
                        if (item.ActivateEffects.First(e => e.Effect == ActivateEffects.CreateObject) == baseEff) success = UseCreateObject(item);
                        break;
                    case ActivateEffects.SelfTransform:
                        TransformInto(eff.TransformSkin, eff.DurationMS);
                        break;
                    case ActivateEffects.GroupTransform:
                        UseGroupTransform(eff);
                        break;
                    case ActivateEffects.MarkAndTeleport:
                        if (!UseMarkAndTeleport(time, eff)) success = false;
                        break;
                    case ActivateEffects.OpenChest:
                    case ActivateEffects.MysteryDyes:
                        if (!UseChest(item, itemSlot)) success = false;
                        break;
                    case ActivateEffects.LethalStrike:
                        UseLethalStrike(eff);
                        break;
                    case ActivateEffects.SwitchMusic:
                        {
                            Client.SendPacket(new SwitchMusicPacket
                            {
                                Music = eff.Id
                            });
                        }
                        break;
                    case ActivateEffects.HealthBlast:
                        {
                            Enemy start = null;
                            double angle = Math.Atan2(target.Y - Y, target.X - X);
                            double diff = Math.PI / 3;
                            Owner.AOE(target, 6, false, enemy =>
                            {
                                if (!(enemy is Enemy en) || en.Hidden) return;
                                double x = Math.Atan2(enemy.Y - Y, enemy.X - X);
                                if (Math.Abs(angle - x) < diff)
                                {
                                    start = enemy as Enemy;
                                    diff = Math.Abs(angle - x);
                                }
                            });
                            if (start == null)
                                break;

                            int totalDmg = 0;

                            Enemy current = start;
                            var targets = new Enemy[eff.MaxTargets];

                            for (int i = 0; i < targets.Length; i++)
                            {
                                targets[i] = current;
                                var next = current.GetNearestEntity(8, false,
                                    enemy =>
                                        enemy is Enemy &&
                                        Array.IndexOf(targets, enemy) == -1 &&
                                        this.Dist(enemy) <= 6) as Enemy;

                                if (next == null) break;
                                current = next;
                            }

                            var pkts = new List<Packet>();

                            for (int i = 0; i < targets.Length; i++)
                            {
                                if (targets[i] == null) break;
                                Entity prev = i == 0 ? (Entity)this : targets[i - 1];
                                totalDmg += targets[i].Damage(this, time, eff.TotalDamage, true, false, null);
                                if (eff.ConditionEffect != null)
                                    targets[i].ApplyConditionEffect(new ConditionEffect
                                    {
                                        Effect = eff.ConditionEffect.Value,
                                        DurationMS = (int)(eff.EffectDuration * 1000)
                                    });

                                pkts.Add(new ShowEffectPacket
                                {
                                    EffectType = EffectType.Lightning,
                                    TargetId = prev.Id,
                                    Color = new ARGB(0xff000000),
                                    PosA = new Position
                                    {
                                        X = targets[i].X,
                                        Y = targets[i].Y
                                    },
                                    PosB = new Position { X = 350 }
                                });
                            }

                            this.AOE(6, true, player =>
                            {
                                ActivateHealHp(player as Player, this, totalDmg, pkts);
                            });

                            BroadcastSync(pkts, p => this.Dist(p) < 25);
                        }
                        break;
                }
            }
            RunDetonations(time);
            UpdateCount++;
            return success;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
