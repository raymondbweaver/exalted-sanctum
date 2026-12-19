using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const float MaxAimRange = 12.499f;
        private const int DazeDefaultMS = 2000;

        private Position AimTile(Position target)
        {
            float dx = target.X - X, dy = target.Y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > MaxAimRange) { target.X = X + dx * MaxAimRange / d; target.Y = Y + dy * MaxAimRange / d; }
            return new Position { X = (float)Math.Floor(target.X) + 0.5f, Y = (float)Math.Floor(target.Y) + 0.5f };
        }

        private static readonly HashSet<ActivateEffects> CastRangeKinds = new HashSet<ActivateEffects>
        {
            ActivateEffects.DamageNova, ActivateEffects.BulletNova, ActivateEffects.BulletCreate, ActivateEffects.PoisonGrenade,
            ActivateEffects.VampireBlast, ActivateEffects.Trap, ActivateEffects.StasisBlast, ActivateEffects.EffectBlast,
            ActivateEffects.ObjectToss, ActivateEffects.Lightning, ActivateEffects.RaiseDead
        };

        private Position CastAim(IEnumerable<ActivateEffect> effs, Position target)
        {
            bool ranged = false;
            foreach (var e in effs) if (CastRangeKinds.Contains(e.Effect)) ranged = true;
            float dx = target.X - X, dy = target.Y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (!ranged || d <= MaxAimRange) return target;
            return new Position { X = X + dx * MaxAimRange / d, Y = Y + dy * MaxAimRange / d };
        }

        private static ARGB EffectColor(uint? color)
        {
            uint c = color ?? 0xffffff;
            return new ARGB(0xff000000 | c);
        }

        private void ActivateDamageNova(ActivateEffect eff, Position target)
        {
            Position at = eff.AtPlayer ? new Position { X = X, Y = Y } : AimTile(target);
            int count = Math.Max(1, eff.ActivationCount), step = Math.Max(0, eff.TimeMS);
            var spot = new Placeholder(Manager, (count - 1) * step + 1000);
            spot.Move(at.X, at.Y);
            Owner.EnterWorld(spot);
            for (int k = 0; k < count; k++)
            {
                Owner.Timers.Add(new WorldTimer(1 + k * step,(w, t) =>
                {
                    if (Owner == null) return;
                    w.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.AreaBlast,
                        TargetId = spot.Id,
                        Color = EffectColor(eff.Color),
                        PosA = new Position { X = eff.Radius }
                    }, null);
                    w.AOE(at, eff.Radius, false, e =>
                    {
                        var enemy = e as Enemy;
                        if (enemy != null)
                            enemy.Damage(this, t, procRandom.Next(eff.MinDamage, eff.MaxDamage + 1), eff.IgnoreDef, false, null);
                    });
                }));
            }
        }

        private void HealNovaBurst(RealmTime time, ActivateEffect eff)
        {
            this.AOE(eff.Range, false, e =>
            {
                var enemy = e as Enemy;
                if (enemy != null) enemy.Damage(this, time, eff.Damage, eff.IgnoreDef, false, null);
            });
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = Id,
                Color = EffectColor(eff.Color),
                PosA = new Position { X = eff.Range }
            }, p => this.Dist(p) < 25);
        }

        private void ActivateEffectBlast(ActivateEffect eff, Position target)
        {
            ProcEffect blast = eff.Proc;
            Position at = eff.AtPlayer ? new Position { X = X, Y = Y } : AimTile(target);
            var pkts = new List<Packet>();
            int durationMS = eff.EffectDuration > 0 ? (int)(eff.EffectDuration * 1000) : eff.DurationMS;
            float radius = eff.Radius > 0 ? eff.Radius : eff.Range;
            if (blast.BlastConditions.Length > 0 && durationMS > 0)
                Owner.AOE(at, radius, false, e =>
                {
                    if (!(e is Enemy) || e.HasConditionEffect(ConditionEffects.Invincible)) return;
                    foreach (var c in blast.BlastConditions)
                    {
                        if (c == ConditionEffectIndex.Stasis)
                        {
                            if (e.HasConditionEffect(ConditionEffects.StasisImmune) || e.ObjectDesc.StasisImmune)
                            {
                                pkts.Add(new NotificationPacket { ObjectId = e.Id, Color = new ARGB(0xff00ff00), Text = "Immune" });
                                continue;
                            }
                            Owner.Timers.Add(new WorldTimer(durationMS, (w, t) =>
                                e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.StasisImmune, DurationMS = 3000 })));
                        }
                        e.ApplyConditionEffect(new ConditionEffect { Effect = c, DurationMS = durationMS });
                    }
                });
            pkts.Add(new ShowEffectPacket
            {
                EffectType = blast.CollapseEffect ? EffectType.Concentrate : EffectType.Diffuse,
                TargetId = Id,
                Color = EffectColor(blast.Color),
                PosA = at,
                PosB = new Position { X = at.X + radius, Y = at.Y }
            });
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        private void ActivateDazeBlast(RealmTime time, ActivateEffect eff, Position target)
        {
            Position at = AimTile(target);
            int ms = eff.DurationMS > 0 ? eff.DurationMS : DazeDefaultMS;
            Owner.AOE(at, eff.Radius, false, e =>
            {
                var enemy = e as Enemy;
                if (enemy == null) return;
                if (eff.TotalDamage > 0) enemy.Damage(this, time, eff.TotalDamage, false, false, null);
                enemy.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Dazed, DurationMS = ms });
            });
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Diffuse,
                TargetId = Id,
                Color = EffectColor(null),
                PosA = at,
                PosB = new Position { X = at.X + eff.Radius, Y = at.Y }
            }, p => this.Dist(p) < 25);
        }

        private void ActivateBulletCreate(RealmTime time, Item item, AbilityDesc block, ActivateEffect eff, Position target)
        {
            ProcEffect bc = eff.Proc;
            Item source = item;
            ProjectileDesc desc = null;
            ObjectDesc shot;
            if (bc.Type != 0 && !Manager.GameData.Items.TryGetValue(bc.Type, out source))
            {
                source = item;
                if (!Manager.GameData.ObjectDescs.TryGetValue(bc.Type, out shot)) return;
                desc = Array.Find(item.Projectiles, p => p.ObjectId == shot.ObjectId);
                if (desc == null) return;
            }
            if (source.Projectiles.Length == 0) return;
            int index = source == item && block != null && block.AttackIndex < source.Projectiles.Length ? block.AttackIndex : 0;
            desc = desc ?? source.Projectiles[index];

            float limit = block != null && block.MaxProjSpawnDist > 0 ? block.MaxProjSpawnDist : item.MaxProjSpawnDist;
            float dx = target.X - X, dy = target.Y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (limit <= 0) limit = MaxAimRange;
            double aim = d > 0 ? Math.Atan2(dy, dx) : 0;
            var from = new Position { X = X, Y = Y };
            int shots = Math.Min(32, Math.Max(1, eff.NumShots));

            var batch = new List<Packet>();
            for (int i = 0; i < shots; i++)
            {
                double a;
                Position start = BulletCreateShot(from, aim, Math.Min(d, limit), bc, i, shots, HalfFlight(desc), out a);
                projectileId = (byte)(224 + abilityShotCounter++ % 32);
                Projectile proj = CreateProjectile(desc, source.ObjectType,
                    (int)statsMgr.GetAttackDamage(desc.MinDamage, desc.MaxDamage) + eff.DamageBonus, time.tickTimes, start, (float)a, 1);
                Owner.EnterWorld(proj);
                fames.Shoot(proj);
                batch.Add(new ShootPacket
                {
                    BulletId = proj.ProjectileId,
                    OwnerId = Id,
                    ContainerType = source.ObjectType,
                    Position = start,
                    Angle = proj.Angle,
                    Damage = (short)proj.Damage
                });
            }
            BroadcastSync(batch, p => this.Dist(p) < 25);
        }

        private void ProcNova(ProcEffect eff)
        {
            ActivateEffect a = eff.Activate.ScaledFor(ScalingStatValue(eff.Activate));
            if (eff.Name == "HealNova") HealNovaBurst(Manager.Logic.globalTime, a);
            else ActivateDamageNova(a, procAim ?? new Position { X = X, Y = Y });
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
