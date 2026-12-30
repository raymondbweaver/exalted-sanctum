using System;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public void Damage(int dmg, Entity chr, bool noDef)
        {
            Damage(dmg, chr, noDef, null);
        }

        public void Damage(int dmg, Entity chr, bool noDef, ProjectileDesc shot)
        {
            if (Paused || HasConditionEffect(ConditionEffects.Stasis) || HasConditionEffect(ConditionEffects.Invincible)) return;
            if (exitAccepted) return;
            if (chr != this && DashUnhittable) return;

            float taken = statsMgr.GetPlayerDamage(dmg, noDef);
            dmg = taken > 0 ? Math.Max(1, (int)taken) : 0;
            float curShare = (shot != null ? shot.CurrentHealthDamage : 0f) + DungeonCurrentHealthShare(chr), maxShare = shot != null ? shot.MaxHealthDamage : 0f;
            if (dmg > 0 && (curShare > 0 || maxShare > 0))
                dmg += (int)((ShotRoll.Taken(dmg, HP, Stats[0] + Boost[0], curShare, maxShare, 1f) - dmg) * DamageTakenMult);
            if (!HasConditionEffect(ConditionEffects.Invulnerable))
            {
                HP -= dmg;
                EnterCombat(dmg);
                LeachedBy(chr as Enemy, dmg);
            }
            UpdateCount++;
            Owner.BroadcastPacket(new DamagePacket
            {
                TargetId = Id,
                Effects = 0,
                Damage = (ushort)dmg,
                Killed = HP <= 0,
                ArmorPierce = StatsManager.Pierces(this, noDef),
                BulletId = 0,
                ObjectId = chr != null ? chr.Id : -1
            }, null);
            if (HP > 0 && dmg > 0)
                RunHitProcs(dmg, chr);

            string killerName = chr is Player
                ? chr.Name
                : chr != null ? (chr.ObjectDesc.DisplayId ?? chr.ObjectDesc.ObjectId) : "Unknown";

            if (HP <= 0) Death(killerName);
        }

        private void LeachedBy(Enemy enemy, int dmg)
        {
            if (enemy == null || dmg <= 0 || enemy.ObjectDesc == null || !enemy.ObjectDesc.LeachHealth || enemy.Owner == null || enemy.HP <= 0) return;
            int hp = Math.Min(enemy.MaxHP, enemy.HP + dmg);
            if (hp == enemy.HP) return;
            enemy.HP = hp;
            enemy.UpdateCount++;
            enemy.Owner.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Potion, TargetId = enemy.Id, Color = new ARGB(0xffffffff) }, null);
        }

        internal void Leech(int amount)
        {
            amount = DungeonHeal(amount);
            int newHp = Math.Min(Stats[0] + Boost[0], HP + amount);
            if (amount <= 0 || newHp <= HP || HP <= 0 || Owner == null || !CanBeHealed) return;
            Owner.BroadcastPacket(new NotificationPacket { Color = new ARGB(0xff00ff00), ObjectId = Id, Text = "+" + (newHp - HP) }, null);
            Healed(newHp - HP);
            HP = newHp;
            UpdateCount++;
        }

        private void EnterCombat(int dmg)
        {
            if (dmg < CombatTrigger()) return;
            ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.InCombat, DurationMS = InCombatMS() });
        }

        public int CombatTrigger()
        {
            int def = statsMgr.GetStats(3);
            float t = Math.Min(def, 15)
                + 0.75f * Math.Max(0, Math.Min(def, 35) - 15)
                + 0.5f * Math.Max(0, Math.Min(def, 65) - 35)
                + 0.25f * Math.Max(0, Math.Min(def, 125) - 65);
            return Math.Max(1, (int)t);
        }

        public int InCombatMS()
        {
            return Math.Max(1000, 7000 - 40 * statsMgr.GetStats(5)) - ExaltationInCombatMs;
        }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            return false;
        }

        public void Hit(Projectile proj)
        {
            if (exitAccepted) return;
            int dmg = (int)statsMgr.GetPlayerDamage(proj.Damage, proj.Descriptor.ArmorPiercing);
            if (!HasConditionEffect(ConditionEffects.Invulnerable))
                HP -= dmg;
            ApplyConditionEffect(proj.Descriptor.Effects);
            UpdateCount++;
            Owner.BroadcastPacket(new DamagePacket
            {
                TargetId = Id,
                Effects = HasConditionEffect(ConditionEffects.Invincible) ? 0 : proj.ConditionEffects,
                Damage = (ushort)dmg,
                Killed = HP <= 0,
                ArmorPierce = StatsManager.Pierces(this, proj.Descriptor.ArmorPiercing),
                BulletId = proj.ProjectileId,
                ObjectId = proj.ProjectileOwner.Self.Id
            }, this);

            string killerName = proj.ProjectileOwner is Player
                ? proj.ProjectileOwner.Self.Name
                : (proj.ProjectileOwner.Self.ObjectDesc.DisplayId ?? proj.ProjectileOwner.Self.ObjectDesc.ObjectId);

            if (HP <= 0)
                Death(killerName);

            if (HP <= 0 && !isDead)
                Death(killerName);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
