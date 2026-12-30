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
        private bool Activate(RealmTime time, Item item, ItemData data, int itemSlot, Position target)
        {
            if (item.AddsQuickslot) return UseQuickslotBelt();
            if (item.SaddlebagSlots > 0) return UseSaddlebagExtender(item);
            if (BelowStars(item)) return false;
            if (item.ObjectId == worlds.OryxmaniaRumble.KeyId) return worlds.OryxmaniaRumble.UseKey(this);
            if (RefusedItem(item) || RefusedHere(item)) return false;
            var block = itemSlot == 1 ? CurrentAbility(item) : null;
            int mpCost = AbilityMpCost(item, block);
            if (RefusedByCondition(item, itemSlot, block)) return false;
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
                RunActivate(time, item, data, itemSlot, target, block, baseEff, eff, ref success, ref portalOpened);
            }
            RunDetonations(time);
            UpdateCount++;
            return success;
        }

        private bool BelowStars(Item item)
        {
            int needStars = KeyStars.Needed(item);
            if (needStars > 0 && !HasStars(needStars))
            {
                SendError(KeyStars.Sentence(item, needStars));
                return true;
            }
            return false;
        }

        private bool RefusedItem(Item item)
        {
            if (item.SeasonalOnly && !Seasonal && item.ActivateEffects.Any(a => a.Effect == ActivateEffects.IncrementStat || a.Effect == ActivateEffects.Exchange))
            {
                SendError("Only Seasonal Character");
                return true;
            }
            string maxedStat = MaxedIncrementStat(item);
            if (maxedStat != null)
            {
                SendError((item.DisplayId ?? item.ObjectId) + " not consumed. Already at Max.");
                return true;
            }
            if (item.Consumable && !CanBeHealed && item.ActivateEffects.Any(a => a.Effect == ActivateEffects.Heal || a.Effect == ActivateEffects.HealNova) &&
                !item.ActivateEffects.Any(a => a.Effect == ActivateEffects.RemoveNegativeConditions || a.Effect == ActivateEffects.RemoveNegativeConditionsSelf))
                return true;
            if ((item.Consumable && item.ActivateEffects.Length > 0 && item.ActivateEffects.All(a => a.Effect == ActivateEffects.Unknown)) ||
                (item.SlotType == 10 && item.ActivateEffects.Length == 0 && item.BackpackSlots == 0 && item.XpBoost == null && item.BoostTimer == 0 && item.SuccessorId == null))
            {
                System.Xml.Linq.XElement food;
                bool petFood = Manager.GameData.ObjectTypeToElement.TryGetValue(item.ObjectType, out food) && food.Element("PetFood") != null;
                SendError(petFood ? "Used to feed your pet in the pet yard" : "This item cannot be used here yet.");
                return true;
            }
            return false;
        }

        private bool RefusedHere(Item item)
        {
            if (item.ActivateEffects.Any(a => a.OnlyIn == "vault") && !(Owner is worlds.Vault))
            {
                SendError("Only usable in the Vault.");
                return true;
            }
            if (item.ObjectId.StartsWith("City Cat Bell ", StringComparison.Ordinal) && !(Owner is worlds.GameWorld))
                return true;
            if (item.ActivateEffects.Any(a => a.OnlyIn == "realm") && !(Owner is worlds.GameWorld))
            {
                SendError("Only usable in the Realm.");
                return true;
            }
            var areaKey = item.ActivateEffects.FirstOrDefault(a => a.Effect == ActivateEffects.Create && !string.IsNullOrEmpty(a.OnlyInArea));
            if (areaKey != null)
            {
                var areas = areaKey.OnlyInArea.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(a => a.Trim()).ToArray();
                if (!areas.Contains(Owner.Name))
                {
                    SendError("This item can only be used in " + string.Join(" or ", areas) + ".");
                    return true;
                }
            }
            return false;
        }

        private bool RefusedByCondition(Item item, int itemSlot, AbilityDesc block)
        {
            if (!item.Consumable && (itemSlot == 1 || item.MpCost > 0) && HasConditionEffect(ConditionEffects.Silenced))
                return true;
            if (itemSlot == 1 && (HasConditionEffect(ConditionEffects.Paralyzed) || HasConditionEffect(ConditionEffects.Petrified)) &&
                (block != null ? block.ActivateEffects : item.ActivateEffects).Any(a => a.Name == "ChannelDash"))
                return true;
            if (item.Consumable && HasConditionEffect(ConditionEffects.Drought))
            {
                SendNotice(NoticeType.System, "Consumables cannot be used while inflicted with Drought.");
                return true;
            }
            return false;
        }

        private void RunActivate(RealmTime time, Item item, ItemData data, int itemSlot, Position target, AbilityDesc block, ActivateEffect baseEff,
            ActivateEffect eff, ref bool success, ref bool portalOpened)
        {
            switch (eff.Effect)
            {
                case ActivateEffects.BulletNova:
                    ActivateBulletNova(time, item, eff, target);
                    break;
                case ActivateEffects.Shoot:
                    ActivateShoot(time, item, target, eff.DamageBonus, block != null ? block.AttackIndex : 0);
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
                    BoostStatSelf(item, eff);
                    break;
                case ActivateEffects.StatBoostAura:
                    BoostStatAround(item, eff);
                    break;
                case ActivateEffects.ConditionEffectSelf:
                    PutConditionOnSelf(eff);
                    break;
                case ActivateEffects.ConditionEffectAura:
                    PutConditionAround(eff);
                    break;
                case ActivateEffects.Heal:
                    HealSelf(eff);
                    break;
                case ActivateEffects.HealNova:
                    HealAround(time, eff);
                    break;
                case ActivateEffects.Magic:
                    RestoreMpSelf(eff);
                    break;
                case ActivateEffects.MagicNova:
                    RestoreMpAround(eff);
                    break;
                case ActivateEffects.Teleport:
                    ActivateTeleport(target);
                    break;
                case ActivateEffects.VampireBlast:
                    ActivateVampireBlast(time, eff, target);
                    break;
                case ActivateEffects.Trap:
                    ThrowTrap(eff, target);
                    break;
                case ActivateEffects.StasisBlast:
                    ActivateStasisBlast(eff, target);
                    break;
                case ActivateEffects.Decoy:
                    SpawnDecoy(eff.ObjectId, eff.DurationMS, eff.DecoySpeed, item, eff.NumShots, eff.DecoyDistance, eff.AngleOffset);
                    break;
                case ActivateEffects.Lightning:
                    AbilityLightning(time, eff, target);
                    break;
                case ActivateEffects.PoisonGrenade:
                    ThrowPoison(eff, target);
                    break;
                case ActivateEffects.RemoveNegativeConditions:
                    CleansePlayersInRange(eff.Range);
                    BroadcastSync(new ShowEffectPacket
                    {
                        EffectType = EffectType.AreaBlast,
                        TargetId = Id,
                        Color = new ARGB(0xffffffff),
                        PosA = new Position { X = eff.Range }
                    }, p => this.Dist(p) < 25);
                    break;
                case ActivateEffects.RemoveNegativeConditionsSelf:
                    ApplyConditionEffect(NegativeEffs);
                    BroadcastSync(new ShowEffectPacket
                    {
                        EffectType = EffectType.AreaBlast,
                        TargetId = Id,
                        Color = new ARGB(0xffffffff),
                        PosA = new Position { X = 1 }
                    }, p => this.Dist(p) < 25);
                    break;
                case ActivateEffects.IncrementStat:
                    RaiseStat(eff);
                    break;
                case ActivateEffects.Create:
                    if (success) success = UseCreate(item, data, eff, ref portalOpened);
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
                case ActivateEffects.ExpandSeasonalVault:
                    if (!UnlockVaultChest(item, data, itemSlot)) success = false;
                    break;
                case ActivateEffects.ExpandSeasonalPotion:
                    if (!ExpandPotionRack(item, data, itemSlot)) success = false;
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
                case ActivateEffects.DamageMultSelf:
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
                    ActivateSummon(eff, target);
                    break;
                case ActivateEffects.Pet:
                    ActivatePet(eff);
                    break;
                case ActivateEffects.Sneak:
                    ActivateSneak(eff);
                    break;
                case ActivateEffects.ChannelDash:
                    ActivateChannelDash(item, eff);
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
            }
        }

        private void HealSelf(ActivateEffect eff)
        {
            var pkts = new List<Packet>();
            ActivateHealHp(this, eff.Amount, pkts);
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void RestoreMpSelf(ActivateEffect eff)
        {
            var pkts = new List<Packet>();
            ActivateHealMp(this, eff.Amount, pkts);
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void ActivateBulletNova(RealmTime time, Item item, ActivateEffect eff, Position target)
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
                Position from = eff.PosOffset > 0 ? PointAt(target, i * novaStep + Math.PI, eff.PosOffset) : target;
                Projectile proj = CreateProjectile(prjDesc, item.ObjectType,
                    (int)statsMgr.GetAttackDamage(prjDesc.MinDamage, prjDesc.MaxDamage) + eff.DamageBonus,
                    time.tickTimes, from, (float)(i * novaStep));
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                batch[i] = new ShootPacket
                {
                    BulletId = proj.ProjectileId,
                    OwnerId = Id,
                    ContainerType = item.ObjectType,
                    Position = from,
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

        private void BoostStatSelf(Item item, ActivateEffect eff)
        {
            int idx = BoostIndex(eff.Stats);
            AddTimedBoost(item.ObjectType, eff.Channel, idx, eff.Amount, eff.DurationMS);
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Potion,
                TargetId = Id,
                Color = new ARGB(0xffffffff)
            }, null);
        }

        private void BoostStatAround(Item item, ActivateEffect eff)
        {
            int idx = BoostIndex(eff.Stats);
            int s = eff.Amount;
            this.AOE(eff.Range, true, player =>
            {
                var plr = (player as Player);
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

        private void PutConditionOnSelf(ActivateEffect eff)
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

        private void PutConditionAround(ActivateEffect eff)
        {
            this.AOE(eff.Range, true, player =>
            {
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

        private void HealAround(RealmTime time, ActivateEffect eff)
        {
            if (eff.Damage > 0) { HealNovaBurst(time, eff); return; }
            var pkts = new List<Packet>();
            this.AOE(eff.Range, true,
                player => { ActivateHealHp(player as Player, eff.Amount, pkts); });
            pkts.Add(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = Id,
                Color = new ARGB(0xe91e63),
                PosA = new Position { X = eff.Range }
            });
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void RestoreMpAround(ActivateEffect eff)
        {
            var pkts = new List<Packet>();
            this.AOE(eff.Range, true,
                player => { ActivateHealMp(player as Player, eff.Amount, pkts); });
            pkts.Add(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = Id,
                Color = new ARGB(0xe91e63),
                PosA = new Position { X = eff.Range }
            });
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void ActivateTeleport(Position target)
        {
            if (!Owner.AllowAbilityTeleport)
            {
                SendError("Teleporting is disabled.");
                return;
            }
            ServerTeleport(target.X, target.Y);
            foreach (Player i in Owner.Players.Values)
                if (this.Dist(i) < 25)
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

        private void ActivateStasisBlast(ActivateEffect eff, Position target)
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
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void RaiseStat(ActivateEffect eff)
        {
            int idx = BoostIndex(eff.Stats);
            if (eff.Stats == (int)StatsType.Experience) { UseExperience(eff.Amount); return; }
            if (idx < 0) return;
            Stats[idx] += eff.Amount;

            client.Player.SendInfo("Potion of " + PotionStatNames[idx] + "++");

            int limit =
                int.Parse(
                    Manager.GameData.ObjectTypeToElement[ObjectType].Element(
                        StatsManager.StatsIndexToName(idx)).Attribute("max").Value);
            if (Stats[idx] > limit)
                Stats[idx] = limit;
            if (idx == 0 && BloodRitualLevel != 0) CalculateBoost();
            UpdateCount++;
        }

        private bool UseCreate(Item item, ItemData data, ActivateEffect eff, ref bool portalOpened)
        {
            if (wServer.logic.behaviors.JackFrost.IsPart(eff.Id))
            {
                string noSnowman = wServer.logic.behaviors.JackFrost.Use(this, eff.Id);
                if (noSnowman != null) SendError(noSnowman);
                return noSnowman == null;
            }
            ushort objType;
            bool known = Manager.GameData.IdToObjectType.TryGetValue(eff.Id, out objType);
            if (known && Manager.GameData.Items.ContainsKey(objType))
            {
                return GiveItems(item, new List<Item> { Manager.GameData.Items[objType] });
            }
            if (known && !Manager.GameData.Portals.ContainsKey(objType))
            {
                OpenQuestChest(objType);
                return true;
            }
            if (!known && portalOpened)
            {
                Missing("Create", eff.Id);
                return true;
            }
            string refusal = PortalRefusal(eff, known, objType);
            if (refusal != null)
            {
                SendError(refusal);
                return false;
            }
            OpenKeyPortal(data, eff, objType);
            portalOpened = true;
            return true;
        }

        private string PortalRefusal(ActivateEffect eff, bool known, ushort objType)
        {
            if (!known || !(wServer.networking.handlers.UsePortalPacketHandler.Opens.Contains(objType) || FolderWorlds.PluginPortal(Manager, objType)))
            {
                string dungeon = known ? Manager.GameData.Portals[objType].DungeonName : null;
                if (string.IsNullOrEmpty(dungeon)) dungeon = eff.Id.EndsWith(" Portal") ? eff.Id.Substring(0, eff.Id.Length - 7) : eff.Id;
                return wServer.networking.handlers.UsePortalPacketHandler.NotInGame(dungeon);
            }
            string offSeason = wServer.networking.handlers.UsePortalPacketHandler.SeasonRefusal(objType, Manager) ?? plugins.PluginDungeons.KeyRefusal(this, objType);
            if (offSeason != null) return offSeason;
            return wServer.networking.handlers.UsePortalPacketHandler.KeyRefusal(this);
        }

        private void OpenKeyPortal(ItemData data, ActivateEffect eff, ushort objType)
        {
            Entity entity = Resolve(Manager, objType);
            entity.Move(X, Y);
            int timeout = Manager.GameData.Portals[objType].TimeoutTime;
            string dungeon = Manager.GameData.Portals[objType].DungeonName;

            if (entity is Portal opened)
            {
                opened.Open(timeout * 1000);
                AddKeyModifiers(opened, data, eff, dungeon);
            }
            commands.BazaarKick.Opened(entity as Portal, this);
            Owner.EnterWorld(entity);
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
                Text = dungeon,
                Extra = Client.Account.Name,
                A = entity.Id
            }, null);
        }

        private void AddKeyModifiers(Portal opened, ItemData data, ActivateEffect eff, string dungeon)
        {
            if (data != null && !string.IsNullOrEmpty(data.DungeonMods))
                opened.Modifiers = db.DungeonModifiers.Parse(data.DungeonMods, Manager.GameData);
            else if (!string.IsNullOrEmpty(eff.PredefinedDungeonMods))
                opened.Modifiers = db.DungeonModifiers.Parse(db.DungeonModRolls.FromKey(eff.PredefinedDungeonMods), Manager.GameData);
            var dungeonEvent = DungeonEventBoard.ActiveFor(dungeon);
            if (dungeonEvent != null)
                opened.Modifiers = db.DungeonModifiers.Parse(ExaltedSanctum.Protocol.DungeonEvents.WithEvent(opened.Modifiers.Text, dungeonEvent), Manager.GameData);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
