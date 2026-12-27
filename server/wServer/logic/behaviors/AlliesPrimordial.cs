using System;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using static wServer.logic.behaviors.AllyWaits;
using db;

namespace wServer.logic.behaviors
{

    internal class AllySpores : AllyAttack
    {
        private const int CoolMS = 400, TurnDegrees = 40;

        private sealed class Spores : Timer
        {
            public int First;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Spores;
            if (t == null)
                state = t = new Spores { First = creep.Master.Summons.Any(s => s.ObjectDesc?.ObjectId == "Healing Shroom Shiny") ? 3 : 0 };
            t.Next -= time.thisTickTimes;
            if (t.Next > 0) return;
            t.Next += Wait(CoolMS);
            float turn = t.Done++ * TurnDegrees;
            for (int i = 0; i < 3; i++)
            {
                var shot = creep.Projectile(t.First + i);
                if (shot == null) continue;
                int dmg = Random.Next(shot.MinDamage, Math.Max(shot.MinDamage, shot.MaxDamage) + 1) + creep.BonusFor(shot.BulletType);
                creep.Fire(time, shot.BulletType, (turn + i * 120) * (float)Math.PI / 180, dmg);
            }
        }
    }

    internal class AllyPropagation : AllyAttack
    {
        private const int ThrowMS = 1500, CoolMS = 750, Bursts = 5, Bullets = 12, BulletKind = 5, GrownMS = 5000, Heal = 50, HealingMS = 2000;
        private const float Radius = 4, Reach = 1;
        internal const int LifeMS = ThrowMS + CoolMS * Bursts + GrownMS;

        private sealed class Growth : Timer
        {
            public Creep Cnidarian;
        }

        protected override void Act(Creep creep, RealmTime time, ref object state)
        {
            var t = state as Growth;
            if (t == null)
            {
                state = t = new Growth { Next = ThrowMS };
                creep.Expiring = _ => Release(t);
            }
            if (t.Cnidarian == null) Claim(creep, t);
            t.Next -= time.thisTickTimes;
            if (t.Done < Bursts)
            {
                if (t.Next > 0) return;
                t.Next += Wait(CoolMS);
                Burst(creep, time, t.Done++);
                if (t.Done == Bursts && t.Cnidarian?.Owner != null) t.Cnidarian.SetPresentationStyle("SetAlt1", time);
                return;
            }
            var stepper = creep.Owner.PlayersCollision.HitTest(creep.X, creep.Y, Reach)
                .OfType<Player>().FirstOrDefault(p => p.Owner == creep.Owner && p.Dist(creep) < Reach);
            if (stepper == null) return;
            Pop(creep, time);
            stepper.HealFromSummon(creep.Master, Heal);
            stepper.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Healing, DurationMS = HealingMS });
            Release(t);
            creep.Owner.LeaveWorld(creep);
        }

        private static void Claim(Creep creep, Growth t)
        {
            t.Cnidarian = creep.Master.Summons.FirstOrDefault(s => !s.Kept && s.Dist(creep) < 1
                && s.ObjectDesc?.ObjectId.StartsWith("CR Friendly Cnidarian", StringComparison.Ordinal) == true);
            if (t.Cnidarian == null) return;
            t.Cnidarian.Kept = true;
            t.Cnidarian.HP = LifeMS;
        }

        private static void Release(Growth t)
        {
            if (t.Cnidarian?.Owner != null) t.Cnidarian.Owner.LeaveWorld(t.Cnidarian);
        }

        private static void Burst(Creep creep, RealmTime time, int kind)
        {
            var shot = creep.Projectile(kind);
            if (shot == null) return;
            creep.AOE(Radius, false, e =>
            {
                if (Hittable(e)) ((Enemy)e).Damage(creep.Master, time, shot.MaxDamage + creep.BonusFor(kind), shot.ArmorPiercing, false, null);
            });
            creep.Owner.BroadcastNear(Nova(creep, Radius, 0xffa447), creep.X, creep.Y);
        }

        private static void Pop(Creep creep, RealmTime time)
        {
            var shot = creep.Projectile(BulletKind);
            if (shot == null) return;
            for (int i = 0; i < Bullets; i++)
                creep.Fire(time, BulletKind, i * 2 * (float)Math.PI / Bullets, shot.MaxDamage + creep.BonusFor(BulletKind));
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
