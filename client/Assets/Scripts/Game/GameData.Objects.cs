using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameData
    {
        private void AddObject(XElement o)
        {
            int type;
            if (!TryHex((string)o.Attribute("type"), out type)) return;
            var cls = (string)o.Element("Class") ?? "";
            var info = new ObjectInfo
            {
                Type = type,
                Id = (string)o.Attribute("id") ?? "",
                Class = cls,
                Family = (string)o.Element("Family"),
                Rarity = (string)o.Element("Rarity"),
                DefaultSkin = (string)o.Element("DefaultSkin"),
                Group = (string)o.Element("Group"),
                PetObtain = o.Element("NoHatchOrFuse") != null ? 2 : o.Element("BasicPet") != null ? 0 : 1,
                Texture = ReadTexture(o),
                Scale = ReadFloat(o.Element("Size"), 100f) / 100f,
                Static = o.Element("Static") != null,
                BlocksMove = o.Element("OccupySquare") != null || o.Element("FullOccupy") != null,
                FullOccupy = o.Element("FullOccupy") != null,
                OccupySquare = o.Element("OccupySquare") != null,
                EnemyOccupySquare = o.Element("EnemyOccupySquare") != null,
                NoCover = o.Element("NoCover") != null,
                BlockProjectiles = o.Element("BlockProjectiles") != null,
                AlwaysPositiveHealth = o.Element("AlwaysPositiveHealth") != null,
                IsEnemy = o.Element("Enemy") != null,
                InRealm = o.Element("Terrain") != null,
                Model = (string)o.Element("Model") ?? "",
                Effect = ((string)o.Element("Effect") ?? "").Trim(),
                EffectColor = o.Element("Effect") != null && o.Element("Effect").Attribute("color") != null
                    ? Convert.ToInt32((string)o.Element("Effect").Attribute("color"), 16) : -1,
                EffectArgs = o.Element("Effect") != null ? ReadEffect(o.Element("Effect")) : null,
                DrawOnGround = o.Element("DrawOnGround") != null,
                DrawUnder = o.Element("DrawUnder") != null,
                MinSize = ReadFloat(o.Element("MinSize"), 0f),
                MaxSize = ReadFloat(o.Element("MaxSize"), 0f),
                SizeStep = ReadFloat(o.Element("SizeStep"), 5f),
                ShadowSize = ReadFloat(o.Element("ShadowSize"), 100f),
                Z = ReadFloat(o.Element("Z"), 0f),
                ShadowColor = o.Element("ShadowColor") != null ? Convert.ToInt32(((string)o.Element("ShadowColor")).Trim(), 16) : 0,
                Defense = (int)ReadFloat(o.Element("Defense"), 0f),
                SlotType = (int)ReadFloat(o.Element("SlotType"), -1f),
                RateOfFire = ReadFloat(o.Element("RateOfFire"), 1f),
                NumProjectiles = (int)ReadFloat(o.Element("NumProjectiles"), 1f),
                ArcGapDegrees = ReadFloat(o.Element("ArcGap"), 11.25f),
                AngleCorrection = ReadFloat(o.Element("AngleCorrection"), 0f),
                Rotation = ReadFloat(o.Element("Rotation"), 0f)
            };
            ReadPictures(o, info);
            ReadSkin(o, info);
            ReadBody(o, info);
            ReadLabels(o, info);
            ReadShots(o, info);
            ReadClass(o, info);
            ReadSounds(o, info);
            ReadStyles(o, info);
            ReadUse(o, info);
            ReadAbilityBlocks(o, info);
            ReadItem(o, info);
            ReadProcs(o, info);
            ReadActivates(o, info);
            ReadAnimations(o, info);
            Objects[type] = info;
            if (!string.IsNullOrEmpty(info.Id)) ObjectsById[info.Id] = info;
            XElement card;
            if (HelperDialogs.TryGetValue(info.Id, out card)) ApplyHelper(info, card);
        }

        private static void ReadAnimations(XElement o, ObjectInfo info)
        {
            foreach (var ae in o.Elements("Animation"))
            {
                var ad = new AnimDef
                {
                    Id = (string)ae.Attribute("id"),
                    Prob = ae.Attribute("prob") != null ? ReadFloatAttr(ae, "prob", 1f) : 1f,
                    PeriodMs = (int)(ReadFloatAttr(ae, "period", 0f) * 1000f),
                    JitterMs = (int)(ReadFloatAttr(ae, "periodJitter", 0f) * 1000f),
                    Sync = (string)ae.Attribute("sync") == "true"
                };
                foreach (var fe in ae.Elements("Frame"))
                {
                    var fd = new AnimFrameDef { TimeMs = (int)(ReadFloatAttr(fe, "time", 0f) * 1000f) };
                    var random = fe.Element("RandomTexture");
                    foreach (var te in random != null ? random.Elements("Texture") : fe.Elements("Texture"))
                    {
                        int ti;
                        if (!TryHex((string)te.Element("Index"), out ti)) ti = 0;
                        fd.Textures.Add(new TextureRef { Sheet = (string)te.Element("File"), Index = ti });
                    }
                    if (random == null && fd.Textures.Count == 0)
                        foreach (var te in fe.Elements("AnimatedTexture"))
                        {
                            int ti;
                            if (!TryHex((string)te.Element("Index"), out ti)) ti = 0;
                            fd.Textures.Add(new TextureRef { Sheet = (string)te.Element("File"), Index = ti, Animated = true });
                        }
                    if (fd.Textures.Count > 0) ad.Frames.Add(fd);
                }
                if (ad.Frames.Count == 0) continue;
                ad.Once = ad.Id == null && ad.PeriodMs == 0 && info.Texture.Sheet == "invisible"
                    && ad.Frames[ad.Frames.Count - 1].Textures.All(t => t.Sheet != "invisible");
                if (ad.Id == null) info.Animations.Add(ad);
                else
                {
                    if (info.NamedAnimations == null) info.NamedAnimations = new Dictionary<string, AnimDef>();
                    info.NamedAnimations[ad.Id] = ad;
                }
            }
        }

        private void ReadActivates(XElement o, ObjectInfo info)
        {
            foreach (var ae in o.Elements("Activate"))
            {
                var act = new ActivateInfo { Kind = ae.Value.Trim() };
                foreach (var at in ae.Attributes()) act.Attributes[at.Name.LocalName] = at.Value;
                info.Activates.Add(act);
            }
            var dashEl = o.Element("StartUse")?.Elements("Activate").FirstOrDefault(a => a.Value.Trim() == "Dash");
            if (dashEl != null)
            {
                info.Dash = new ActivateInfo { Kind = "Dash" };
                foreach (var at in dashEl.Attributes()) info.Dash.Attributes[at.Name.LocalName] = at.Value;
            }
            foreach (var tip in o.Elements("ExtraTooltipData").Elements("EffectInfo"))
                info.ExtraTips.Add(new KeyValuePair<string, string>((string)tip.Attribute("name") ?? "", (string)tip.Attribute("description") ?? ""));
            foreach (var eq in o.Elements("ActivateOnEquip"))
            {
                string kind = eq.Value.Trim();
                int stat = StatId((string)eq.Attribute("stat")), relativeTo = StatId((string)eq.Attribute("statRelativeTo"));
                if (kind == "IncrementStat" && stat >= 0 && eq.Attribute("amount") != null)
                    info.EquipBonuses.Add(new KeyValuePair<int, int>(stat, (int)ReadFloatAttr(eq, "amount", 0f)));
                else if ((kind == "IncrementStatRelative" || kind == "BonusStatRelative") && stat >= 0 && relativeTo >= 0 && eq.Attribute("amount") != null)
                    info.RelativeBoosts.Add(new RelativeBoostInfo { Stat = stat, RelativeTo = relativeTo, Amount = ReadFloatAttr(eq, "amount", 0f), OfBonus = kind == "BonusStatRelative" });
                else if (kind == "AbilityUseDiscount" && eq.Attribute("multiplier") != null)
                    info.AbilityDiscount *= ReadFloatAttr(eq, "multiplier", 1f);
                else
                    info.EquipEffects.Add(kind);
            }
        }

        private static void ReadProcs(XElement o, ObjectInfo info)
        {
            foreach (var te in o.Elements())
            {
                string tag = te.Name.LocalName;
                bool meterRuns = o.Element("Meter") != null && (tag == "OnPlayerKill" && te.Value.Trim() == "FillMeter" || tag == "OnMeterFull" && te.Value.Trim() == "SwapItem");
                if (!tag.StartsWith("On") || !(tag.EndsWith("Activate") || tag == "OnPlayerKill" || tag == "OnMeterFull")) continue;
                var proc = ProcInfo.Read(te);
                info.Procs.Add(proc);
                if (!proc.Runs && !meterRuns) info.InertEffects.Add(tag + " " + te.Value.Trim());
            }
            var meter = o.Element("Meter");
            if (meter != null)
            {
                info.MeterMax = (int)ReadFloatAttr(meter, "maxValue", 0f);
                info.MeterCharge = (string)meter.Attribute("chargeString") ?? "";
                foreach (var bc in meter.Elements("BarColor"))
                {
                    int rgb;
                    if (TryHex(bc.Value.Trim(), out rgb))
                        info.MeterColors.Add(new KeyValuePair<float, Color>(ReadFloatAttr(bc, "maxValue", 1f), new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f)));
                }
                var swap = o.Element("OnMeterFull");
                if (swap != null && swap.Value.Trim() == "SwapItem") info.MeterFullItem = (string)swap.Attribute("newItem");
            }
        }

        private void ReadItem(XElement o, ObjectInfo info)
        {
            info.LevelReq = (int)ReadFloat(o.Element("LevelReq"), 0f);
            info.IsItem = o.Element("Item") != null;
            info.Usable = o.Element("Usable") != null;
            info.InvUse = o.Element("InvUse") != null;
            info.Soulbound = o.Element("Soulbound") != null;
            info.TakesNormal = o.Element("CanPutNormalObjects") != null;
            info.TakesSoulbound = o.Element("CanPutSoulboundObjects") != null;
            info.AdminOnly = o.Element("AdminOnly") != null;
            info.Resurrects = o.Element("Resurrects") != null;
            info.Doses = (int)ReadFloat(o.Element("Doses"), 0f);
            info.FameBonus = (int)ReadFloat(o.Element("FameBonus"), 0f);
            info.MpEndCost = (int)ReadFloat(o.Element("MpEndCost"), 0f);
            info.XpBoost = (int)ReadFloat(o.Element("XpBoost") ?? o.Element("XPBonus"), 0f);
            info.PowerLevel = ReadFloat(o.Element("PowerLevel"), 0f);
            var labels = (string)o.Element("Labels");
            if (!string.IsNullOrEmpty(labels)) info.Labels = labels.Split(',');
            info.InventoryAnimation = o.Element("InventoryAnimation") != null;
            info.SecretEmote = o.Element("SecretEmote") != null;
            var emoteAnim = o.Element("EmoteAnimation");
            if (emoteAnim != null)
                foreach (var f in emoteAnim.Elements("Frame"))
                    if (f.Element("Texture") != null) info.EmoteFrames.Add(new KeyValuePair<float, TextureRef>(ReadFloatAttr(f, "time", 0.1f), ReadRef(f.Element("Texture"))));
        }

        private static void ReadAbilityBlocks(XElement o, ObjectInfo info)
        {
            var blocks = o.Elements("Ability").ToArray();
            info.AbilityNames = blocks.Select(b => (string)b.Attribute("name") ?? "").ToArray();
            info.AbilitySwitchTimes = blocks.Select(b => ReadFloat(b.Element("SwitchTime"), 0f)).ToArray();
            foreach (var b in blocks)
            {
                var blk = new AbilityBlockInfo { Name = (string)b.Attribute("name") ?? "", MpCost = (int)ReadFloat(b.Element("MpCost"), 0f), MpEndCost = (int)ReadFloat(b.Element("MpEndCost"), 0f),
                    AbilityTime = ReadFloat(b.Element("AbilityTime"), 0f), NoChange = b.Element("NoChange") != null, FullChange = b.Element("FullChange") != null };
                foreach (var ae in b.Elements("Activate"))
                {
                    var act = new ActivateInfo { Kind = ae.Value.Trim() };
                    foreach (var at in ae.Attributes()) act.Attributes[at.Name.LocalName] = at.Value;
                    blk.Activates.Add(act);
                }
                foreach (var tip in b.Elements("ExtraTooltipData").Elements("EffectInfo"))
                    blk.Tips.Add(new KeyValuePair<string, string>((string)tip.Attribute("name") ?? "", (string)tip.Attribute("description") ?? ""));
                info.AbilityBlocks.Add(blk);
            }
            if (blocks.Length > 0 && o.Element("MpCost") == null)
                info.MpCost = blocks.Min(b => (int)ReadFloat(b.Element("MpCost"), 0f));
        }

        private static void ReadUse(XElement o, ObjectInfo info)
        {
            info.Loot = o.Element("Loot") != null;
            info.NexusPortal = o.Element("NexusPortal") != null;
            info.DungeonPortal = o.Element("DungeonPortal") != null;
            info.TeleportingPortal = o.Element("TeleportingPortal") != null;
            info.Cooldown = ReadFloat(o.Element("Cooldown"), 0.5f);
            info.KeyDifficulty = ReadFloat(o.Element("DungeonDifficulty"), 0f);
            info.Consumable = o.Element("Consumable") != null;
            info.Potion = o.Element("Potion") != null;
            info.PetFood = o.Element("PetFood") != null;
            var quick = o.Element("QuickslotAllowed");
            info.QuickslotMax = quick == null ? 0 : (int)ReadFloatAttr(quick, "maxstack", 1f);
            info.ForbidMaxHp = o.Element("ForbidUseOnMaxHP") != null;
            info.ForbidMaxMp = o.Element("ForbidUseOnMaxMP") != null;
            info.Locked = o.Element("LockedPortal") != null;
            info.DisplayId = (string)o.Element("DisplayId") ?? "";
            info.Description = ((string)o.Element("Description") ?? "").Replace("\\n", "\n");
            info.DungeonName = (string)o.Element("DungeonName") ?? "";
            var common = o.Elements("CommonDungeon").ToArray();
            info.CommonDungeons = common.Select(c => ((string)c ?? "").Trim()).ToArray();
            info.CommonDungeonDiffs = common.Select(c => (string)c.Attribute("diff") ?? "").ToArray();
            info.Tier = o.Element("Tier") != null ? (int)ReadFloat(o.Element("Tier"), -1f) : -1;
            info.MpCost = (int)ReadFloat(o.Element("MpCost"), 0f);
            info.Quantity = (int)ReadFloat(o.Element("Quantity"), 0f);
            info.ItemTier = (int)ReadFloat(o.Element("ItemTier"), 0f);
        }

        private void ReadStyles(XElement o, ObjectInfo info)
        {
            foreach (var alt in o.Elements("AltTexture"))
            {
                int altId = (int)ReadFloatAttr(alt, "id", 0f);
                var altPicture = ReadTexture(alt);
                if (altPicture.IsValid)
                {
                    if (info.AltTextures == null) info.AltTextures = new Dictionary<int, TextureRef>();
                    info.AltTextures[altId] = altPicture;
                }
                var ae = alt.Element("Effect");
                if (ae == null) continue;
                if (info.AltEffects == null) info.AltEffects = new Dictionary<int, EffectParams>();
                var p = ReadEffect(ae);
                p.Name = ae.Value.Trim();
                p.Color = ae.Attribute("color") != null ? Convert.ToInt32((string)ae.Attribute("color"), 16) : -1;
                info.AltEffects[altId] = p;
            }
            foreach (var style in o.Elements("Presentation").Elements("Style"))
            {
                var sd = new StyleDef { Id = (string)style.Attribute("id") ?? "" };
                foreach (var step in style.Elements("StyleStep"))
                    sd.Steps.Add(new StyleStep
                    {
                        Action = step.Value.Trim(),
                        AltTextureId = (int)ReadFloatAttr(step, "altTextureId", -1f),
                        AnimId = (string)step.Attribute("id"),
                        Plays = (int)ReadFloatAttr(step, "loop", 0f),
                        PeriodMs = (int)(ReadFloatAttr(step, "period", 0f) * 1000f),
                        TimeMs = (int)(ReadFloatAttr(step, "time", 0f) * 1000f),
                        Visible = (string)step.Attribute("visible") != "false"
                    });
                if (info.Styles == null) info.Styles = new Dictionary<int, StyleDef>();
                info.Styles[StyleHash(sd.Id)] = sd;
            }
            info.ArcaneStyle = (string)o.Element("SetArcaneStyle");
            foreach (var a in o.Elements("ArcaneStyle"))
            {
                if (info.ArcaneStyleIds == null) info.ArcaneStyleIds = new Dictionary<string, string>();
                info.ArcaneStyleIds[(string)a.Attribute("id") ?? ""] = a.Value.Trim();
            }
        }

        private static void ReadSounds(XElement o, ObjectInfo info)
        {
            info.HitSound = (string)o.Element("HitSound") ?? info.HitSound;
            info.DeathSound = (string)o.Element("DeathSound") ?? info.DeathSound;
            if (info.Class != "Character" && info.Class != "Player") info.HitSound = info.DeathSound = null;
            info.OldSound = (string)o.Element("OldSound");
            foreach (var se in o.Elements("Sound")) info.Sounds[(int)ReadFloatAttr(se, "id", 0f)] = se.Value.Trim();
        }

        private static void ReadClass(XElement o, ObjectInfo info)
        {
            var slotTypes = (string)o.Element("SlotTypes");
            if (!string.IsNullOrEmpty(slotTypes))
            {
                var parts = slotTypes.Split(',');
                info.SlotTypes = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++) { int st; TryHex(parts[i].Trim(), out st); info.SlotTypes[i] = st == 0 ? 10 : st; }
            }
            var equipment = (string)o.Element("Equipment");
            if (!string.IsNullOrEmpty(equipment))
            {
                var parts = equipment.Split(',');
                info.Equipment = new int[parts.Length];
                for (int i = 0; i < parts.Length; i++) { int et; info.Equipment[i] = TryHex(parts[i].Trim(), out et) ? et : -1; }
            }
            if (o.Element("Player") != null)
            {
                string[] statTags = { "MaxHitPoints", "MaxMagicPoints", "Attack", "Defense", "Speed", "Dexterity", "HpRegen", "MpRegen" };
                info.StartStats = new int[statTags.Length]; info.MaxStats = new int[statTags.Length];
                for (int i = 0; i < statTags.Length; i++)
                {
                    var se = o.Element(statTags[i]);
                    if (se == null) continue;
                    info.StartStats[i] = (int)ReadFloat(se, 0f);
                    var ma = se.Attribute("max");
                    float mv; info.MaxStats[i] = ma != null && float.TryParse(ma.Value, out mv) ? (int)mv : 0;
                }
            }
        }

        private void ReadShots(XElement o, ObjectInfo info)
        {
            int seq = 0;
            foreach (var pe in o.Elements("Projectile")) info.Projectiles.Add(ReadProjectile(pe, seq++));
            foreach (var p in info.Projectiles) if (p.DrawSize == NoDrawSize) p.DrawSize = ShooterDrawSize(o.Element("Size"));
            info.BurstCount = (int)ReadFloat(o.Element("BurstCount"), 0f);
            info.BurstDelay = ReadFloat(o.Element("BurstDelay"), 1f);
            info.BurstMinDelay = ReadFloat(o.Element("BurstMinDelay"), 0.6f);
            foreach (var se in o.Elements("Subattack"))
            {
                var sub = new SubattackInfo
                {
                    Index = (int)ReadFloatAttr(se, "index", 0f), ProjectileId = (int)ReadFloatAttr(se, "projectileId", 0f),
                    NumProjectiles = (int)ReadFloat(se.Element("NumProjectiles"), ReadFloat(o.Element("NumProjectiles"), 1f)),
                    RateOfFire = ReadFloat(se.Element("RateOfFire"), ReadFloat(o.Element("RateOfFire"), 1f)),
                    ArcGap = ReadFloat(se.Element("ArcGap"), -1f),
                    DefaultAngle = ReadFloat(se.Element("DefaultAngle") ?? se.Element("defaultAngle"), ReadFloat(o.Element("DefaultAngle"), 0f)),
                    BurstCount = (int)ReadFloat(se.Element("BurstCount"), info.BurstCount),
                    BurstDelay = ReadFloat(se.Element("BurstDelay"), info.BurstDelay),
                    BurstMinDelay = ReadFloat(se.Element("BurstMinDelay"), info.BurstMinDelay)
                };
                var incr = se.Element("DefaultAngleIncr");
                if (incr != null)
                {
                    sub.AngleIncr = ReadFloat(incr, 0f);
                    sub.AngleIncrMin = ReadFloatAttr(incr, "minAngle", 0f); sub.AngleIncrMax = ReadFloatAttr(incr, "maxAngle", 0f);
                }
                ReadOffset(se.Element("PosOffset") != null ? se : o, out sub.PosOffsetX, out sub.PosOffsetY);
                foreach (var pe in se.Elements("ProjectilePattern"))
                {
                    var pat = new SubattackInfo
                    {
                        ProjectileId = (int)ReadFloatAttr(pe, "projectileId", sub.ProjectileId),
                        NumProjectiles = (int)ReadFloat(pe.Element("NumProjectiles"), sub.NumProjectiles),
                        ArcGap = ReadFloat(pe.Element("ArcGap"), sub.ArcGap),
                        DefaultAngle = sub.DefaultAngle + ReadFloat(pe.Element("DefaultAngle") ?? pe.Element("defaultAngle"), 0f)
                    };
                    ReadOffset(pe, out pat.PosOffsetX, out pat.PosOffsetY);
                    pat.PosOffsetX += sub.PosOffsetX; pat.PosOffsetY += sub.PosOffsetY;
                    sub.Patterns.Add(pat);
                }
                info.Subattacks.Add(sub);
                var kind = info.Projectiles.Find(p => p.BulletType == sub.ProjectileId) ?? (sub.ProjectileId < info.Projectiles.Count ? info.Projectiles[sub.ProjectileId] : null);
                if (kind == null) continue;
                kind.Shots = sub.NumProjectiles;
                if (sub.ArcGap >= 0f) kind.ArcGapDegrees = sub.ArcGap;
            }
            var firstSub = info.Subattacks.Find(s => s.ProjectileId == 0) ?? (info.Subattacks.Count > 0 ? info.Subattacks[0] : null);
            if (firstSub != null)
            {
                if (o.Element("RateOfFire") == null) info.RateOfFire = firstSub.RateOfFire;
                if (o.Element("NumProjectiles") == null) info.NumProjectiles = firstSub.NumProjectiles;
                if (o.Element("ArcGap") == null && firstSub.ArcGap >= 0f) info.ArcGapDegrees = firstSub.ArcGap;
            }
        }

        private void ReadLabels(XElement o, ObjectInfo info)
        {
            var infoBox = o.Element("InteractInfo");
            if (infoBox != null)
            {
                info.InfoDistance = ReadFloatAttr(infoBox, "distance", 1f);
                info.InfoTitle = ((string)infoBox.Attribute("title") ?? "").Trim();
                info.InfoText = ((string)infoBox.Attribute("text") ?? "").Trim();
                info.InfoImage = ((string)infoBox.Attribute("image") ?? "").Trim();
            }
            var helper = o.Element("HelperDialog");
            if (helper != null) ApplyHelper(info, helper);
            var miniIcon = o.Element("MinimapIcon");
            if (miniIcon != null)
            {
                info.MiniIcon = ((string)miniIcon.Attribute("piece") ?? "").Trim();
                int iconColor;
                if (TryColor((string)miniIcon.Attribute("color"), out iconColor)) { info.HasMiniIconColor = true; info.MiniIconColor = Rgb(iconColor); }
            }
            info.Encounter = o.Element("Encounter") != null;
            int mapColor;
            if (TryColor((string)o.Element("Color"), out mapColor)) { info.HasMapColor = true; info.MapColor = Rgb(mapColor); }
        }

        private static void ReadBody(XElement o, ObjectInfo info)
        {
            info.Connects = o.Element("Connects") != null;
            info.Flying = o.Element("Flying") != null;
            if (o.Element("CustomHitbox") != null) info.HitboxScale = ReadFloatAttr(o.Element("CustomHitbox"), "scale", 1f);
            info.HealthBar = (int)ReadFloat(o.Element("HealthBar"), 0f);
            var boss = o.Element("HealthBarBoss");
            if (boss != null)
            {
                info.BossRadius = (int)ReadFloatAttr(boss, "radius", 30f);
                info.BossX = ReadFloatAttr(boss, "xOffset", 0f);
                info.BossY = ReadFloatAttr(boss, "yOffset", 0f);
            }
            var moving = o.Element("WhileMoving");
            if (moving != null)
            {
                info.HasWhileMoving = true;
                info.MovingZ = ReadFloat(moving.Element("Z"), 0f);
                info.MovingFlying = moving.Element("Flying") != null;
            }
            var ground = o.Element("DrawOnGround");
            if (ground != null) info.DrawOnGroundOrder = (int)ReadFloatAttr(ground, "order", 0f);
            info.RenderPriority = o.Element("RenderOrder") != null ? (int)ReadFloatAttr(o.Element("RenderOrder"), "priority", 0f) : 0;
            info.NoGlow = o.Element("NoGlow") != null;
            info.NoOutline = o.Element("NoOutline") != null;
            info.ShowName = o.Element("ShowName") != null;
            info.ProtectFromSink = o.Element("ProtectFromSink") != null;
            info.DontFaceAttacks = o.Element("DontFaceAttacks") != null;
            info.DontFaceMovement = o.Element("DontFaceMovement") != null;
            info.WallTextureRepeat = o.Element("NoWallTextureRepeat") == null;
            if (o.Element("BaseIndent") != null) info.BaseHalf = 0.5f - ReadFloat(o.Element("BaseIndent"), 0f);
            if (o.Element("TopIndent") != null) info.TopHalf = 0.5f - ReadFloat(o.Element("TopIndent"), 0f);
            info.WallTall = ReadFloat(o.Element("Height"), 1f);
            info.BloodProb = ReadFloat(o.Element("BloodProb"), 0f);
            int blood;
            if (TryHex((string)o.Element("BloodColor"), out blood)) info.BloodColor = Rgb(blood);
            info.NoMiniMap = o.Element("NoMiniMap") != null;
            info.BgObject = o.Element("BgObject") != null;
            info.Invincible = o.Element("Invincible") != null;
            info.StasisImmune = o.Element("StasisImmune") != null; info.StunImmune = o.Element("StunImmune") != null;
            info.DazedImmune = o.Element("DazedImmune") != null; info.ParalyzeImmune = o.Element("ParalyzeImmune") != null;
            info.SlowImmune = o.Element("SlowImmune") != null;
            info.FollowMouse = o.Element("FollowMouse") != null;
        }

        private void ReadSkin(XElement o, ObjectInfo info)
        {
            int wearer;
            if (TryHex((string)o.Element("PlayerClassType"), out wearer)) info.PlayerClass = wearer == 0xffff ? wearer : OurClass(wearer);
            info.SetSkin = ((string)o.Element("UnlockSpecial") ?? "").Trim() == "Set Skin";
            if (info.Class == "Skin")
            {
                info.UnlockSpecial = ((string)o.Element("UnlockSpecial") ?? "").Trim();
                int level;
                if (o.Element("UnlockLevel") != null && o.Element("UnlockLevel").Attribute("level") == null && int.TryParse(o.Element("UnlockLevel").Value.Trim(), out level)) info.SkinUnlockLevel = level;
                info.NoSkinSelect = o.Element("NoSkinSelect") != null;
                if (!Objects.ContainsKey(info.Type)) SkinOrder.Add(info.Type);
            }
            foreach (var unlock in o.Elements("UnlockLevel"))
                if (unlock.Attribute("level") != null) info.Unlocks.Add(new UnlockRule { ClassId = unlock.Value.Trim(), Level = (int)unlock.Attribute("level") });
            int dye;
            if (TryHex((string)o.Element("Tex1"), out dye)) { info.Tex1 = dye; info.HasTex1 = true; }
            if (TryHex((string)o.Element("Tex2"), out dye)) { info.Tex2 = dye; info.HasTex2 = true; }
            var moves = o.Element("AnimatedDye");
            if (moves != null)
            {
                var m = new Dye.Motion { Type = (int?)moves.Attribute("type") ?? 0, Speed = (int?)moves.Attribute("speed") ?? 0, PivotX = (float?)moves.Attribute("pivotX") ?? 0f, PivotY = (float?)moves.Attribute("pivotY") ?? 0f };
                if (info.HasTex1) DyeMotions[info.Tex1] = m;
                if (info.HasTex2) DyeMotions[info.Tex2] = m;
            }
        }

        private void ReadPictures(XElement o, ObjectInfo info)
        {
            foreach (var te in RandomTextures(o)) info.Textures.Add(te);
            if (o.Element("Top") != null)
            {
                info.TopTextures.AddRange(RandomTextures(o.Element("Top")));
                var one = ReadTexture(o.Element("Top"));
                if (info.TopTextures.Count == 0 && one.IsValid) info.TopTextures.Add(one);
            }
            string[] shapeTags = { "DotTexture", "ShortLineTexture", "LTexture", "LineTexture", "TTexture", "CrossTexture" };
            for (int i = 0; i < shapeTags.Length; i++) if (o.Element(shapeTags[i]) != null) info.ShapeTops[i] = ReadRef(o.Element(shapeTags[i]));
            if (o.Element("Mask") != null) info.Mask = ReadRef(o.Element("Mask"));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
