using System;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Pet : IPlayer
    {
        private readonly int[] cooldownMs = new int[3];

        private bool luring;
        private int lureMs;
        private Entity savageTarget;
        private int savageMs, savageShownMs;
        private int furyChargeMs, furyMaxMs, furyCooldownMs;
        private bool furyCharging;
        private int furyShownMs;
        private byte nextShot;

        private const float SavageReach = 0.6f, SavageLeftPerTick = 0.4f;
        private const int SavageMaxMs = 1500;
        private const int FuryMinChargeMs = 250;
        private const int FuryShowMs = 400;
        private const uint FuryColour = 0xffe50e0e, DecoyColour = 0xffa200ff;
        private const float DecoyFlashPeriod = 0.15f;
        private const int DecoyPauseMs = 400;

        private const int CombatHealDelayMs = 2000;

        private PetData Data { get { return PetData.Get(Manager.GameData); } }

        private static bool IsHeal(PetData.Behavior b) { return b.Base == "PetHeal" || b.Base == "PetMagicHeal"; }

        public void Damage(int dmg, Entity chr, bool noDef)
        {
        }

        public bool IsVisibleToEnemy() { return luring; }

        private static int Ms(double seconds) { return (int)Math.Round(seconds * 1000); }

        private int stasisMs;
        private int stasisImmuneMs;
        public const int StasisImmuneMs = 6000;

        public bool PetStasis(int ms)
        {
            if (ms <= 0 || HasConditionEffect(ConditionEffects.StasisImmune)) return false;
            stasisMs = ms;
            ConditionEffects |= ConditionEffects.Stasis | ConditionEffects.StasisImmune;
            UpdateCount++;
            return true;
        }

        private void EndStasis()
        {
            stasisMs = 0;
            stasisImmuneMs = StasisImmuneMs;
            if (!HasConditionEffect(ConditionEffects.Stasis)) return;
            ConditionEffects &= ~ConditionEffects.Stasis;
            UpdateCount++;
        }

        private void EndStasisImmune()
        {
            stasisImmuneMs = 0;
            if (!HasConditionEffect(ConditionEffects.StasisImmune)) return;
            ConditionEffects &= ~ConditionEffects.StasisImmune;
            UpdateCount++;
        }

        private void TickAbilities(RealmTime time, bool moved)
        {
            int ms = time.thisTickTimes;
            if (stasisMs > 0 && (stasisMs -= ms) <= 0) EndStasis();
            else if (stasisImmuneMs > 0 && (stasisImmuneMs -= ms) <= 0) EndStasisImmune();
            var p = Following;
            if (p == null || Owner == null || p.Owner != Owner || p.HP <= 0) return;
            if (stasisMs > 0) return;
            TickLure(ms);
            for (int i = 0; i < PetRules.Unlocked(Record.Rarity); i++)
            {
                PetData.Behavior b;
                if (!Data.Behaviors.TryGetValue((ushort)Record.Abilities[i], out b)) continue;
                int level = Math.Max(1, Record.Levels[i]);
                if (b.Base == "PetRisingFury")
                {
                    RisingFury(b, level, ms, moved, time);
                    continue;
                }
                if (b.Base == "PetSavage" && savageTarget != null) continue;
                int late = IsHeal(b) && p.HasConditionEffect(ConditionEffects.InCombat) ? CombatHealDelayMs : 0;
                if ((cooldownMs[i] -= ms) > -late) continue;
                cooldownMs[i] = Math.Max(0, Fire(b, level, time));
            }
        }

        private int Fire(PetData.Behavior b, int level, RealmTime time)
        {
            var p = Following;
            switch (b.Base)
            {
                case "PetHeal":
                case "PetMagicHeal":
                    {
                        int amount = PetRules.Amount(b.Value("MaxHeal", level, 0));
                        if (!p.HealFromPet(this, amount, b.Base == "PetMagicHeal")) return 0;
                        return PetRules.PeriodMs(b.Value("Cooldown", level, 10));
                    }
                case "PetShoot":
                    {
                        var target = NearestEnemy(b.Value("ThreatRange", level, 6));
                        if (target == null) return 0;
                        Shoot(b, target, Math.Max(1, PetRules.Amount(b.Value("Damage", level, 1))));
                        return PetRules.PeriodMs(b.Value("Delay", level, 5));
                    }
                case "PetZap":
                    {
                        var target = NearestEnemy(b.Value("ThreatRange", level, 0.35));
                        if (target == null) return 0;
                        int dmg = Math.Max(1, PetRules.Amount(b.Value("Damage", level, 5)));
                        var paralyse = new ConditionEffect { Effect = ConditionEffectIndex.Paralyzed, DurationMS = Ms(b.Value("Effect.Duration", level, 0.4)) };
                        Show(EffectType.Sparks, Id);
                        Show(EffectType.HitFlash, target.Id);
                        target.Damage(p, time, dmg, false, false, null, paralyse);
                        LastHit = dmg;
                        return PetRules.PeriodMs(b.Value("Delay", level, 1));
                    }
                case "PetSavage":
                    {
                        var target = NearestEnemy(b.Value("Tiles", level, 2.5));
                        if (target == null) return 0;
                        savageTarget = target;
                        savageMs = SavageMaxMs;
                        savageShownMs = PetRules.ExaltTickMs;
                        return PetRules.PeriodMs(b.Value("Frequency", level, 8));
                    }
                case "PetDecoy":
                    {
                        if (luring || p.HasConditionEffect(ConditionEffects.Invisible)) return 0;
                        if (NearestEnemy(b.Value("Radius", level, 3)) == null) return 0;
                        double seconds = b.Value("Duration", level, 3);
                        StartLure(Ms(seconds));
                        Show(EffectType.Flashing, Id, new Position { X = DecoyFlashPeriod, Y = (float)seconds / DecoyFlashPeriod }, DecoyColour);
                        return PetRules.PeriodMs(seconds) + PetRules.PeriodMs(b.Value("Cooldown", level, 10)) + DecoyPauseMs;
                    }
            }
            return 0;
        }

        private void Show(EffectType effect, int target, Position at = default(Position), uint colour = 0xffffffff)
        {
            Following.BroadcastSync(new ShowEffectPacket { EffectType = effect, TargetId = target, PosA = at, Color = new ARGB(colour) }, q => this.Dist(q) < 25);
        }

        private void Shoot(PetData.Behavior b, Enemy target, int dmg)
        {
            var p = Following;
            byte id = nextShot++;
            Following.BroadcastSync(new ShootPacket
            {
                BulletId = id, OwnerId = Id, ContainerType = b.ShotType, Position = new Position { X = X, Y = Y },
                Angle = (float)Math.Atan2(target.Y - Y, target.X - X), Damage = (short)dmg
            }, q => this.Dist(q) < 25);
            LastHit = dmg;
            Owner.Timers.Add(new WorldTimer((int)(this.Dist(target) / Math.Max(0.0001, b.ShotSpeed)), (w, t) =>
            {
                if (target.Owner == w && p.Owner == w) target.Damage(p, t, dmg, false, null, null, new ConditionEffect[0], by: this, bulletId: id);
            }));
        }

        public int LastHit { get; private set; }

        private Enemy NearestEnemy(double range)
        {
            return this.GetNearestEntity(range, false, e => e is Enemy en && !en.CannotBeHurt) as Enemy;
        }

        private bool Charge(int ms)
        {
            if (savageTarget == null) return false;
            savageMs -= ms;
            if (savageMs <= 0 || savageTarget.Owner != Owner)
            {
                savageTarget = null;
                return false;
            }
            float dx = savageTarget.X - X, dy = savageTarget.Y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d <= SavageReach)
            {
                savageTarget = null;
                return false;
            }
            if ((savageShownMs += ms) >= PetRules.ExaltTickMs)
            {
                savageShownMs = 0;
                Show(EffectType.AttackPose, Id);
            }
            float share = 1f - (float)Math.Pow(SavageLeftPerTick, ms / (double)PetRules.ExaltTickMs);
            MoveTo(X + dx * share, Y + dy * share);
            return true;
        }

        private void StartLure(int ms)
        {
            luring = true;
            lureMs = ms;
            Owner.PetsCollision.Remove(this);
            Owner.PlayersCollision.Insert(this);
        }

        private void TickLure(int ms)
        {
            if (!luring) return;
            if ((lureMs -= ms) <= 0) StopLure();
        }

        public void StopLure()
        {
            if (!luring) return;
            luring = false;
            if (Owner == null) return;
            Owner.PlayersCollision.Remove(this);
            Owner.PetsCollision.Insert(this);
        }

        private void MoveTo(float x, float y)
        {
            if (luring) Owner.PlayersCollision.Remove(this);
            Move(x, y);
            if (luring)
            {
                Owner.PetsCollision.Remove(this);
                Owner.PlayersCollision.Insert(this);
            }
            UpdateCount++;
        }

        private void RisingFury(PetData.Behavior b, int level, int ms, bool moved, RealmTime time)
        {
            if (furyCooldownMs > 0)
            {
                furyCooldownMs -= ms;
                return;
            }
            float radius = (float)b.Value("Radius", level, 3);
            if (!moved)
            {
                if (!furyCharging && NearestEnemy(radius * 2) == null) return;
                if (!furyCharging)
                {
                    furyCharging = true;
                    furyChargeMs = 0;
                    furyShownMs = FuryShowMs;
                    furyMaxMs = Ms(b.Value("MaxChargeTime", level, 5));
                }
                if ((furyShownMs += ms) >= FuryShowMs)
                {
                    furyShownMs = 0;
                    Show(EffectType.RisingFury, Id, new Position { X = furyMaxMs / 1000f });
                }
                furyChargeMs = Math.Min(furyMaxMs, furyChargeMs + ms);
                return;
            }
            if (!furyCharging) return;
            furyCharging = false;
            if (furyChargeMs < FuryMinChargeMs) return;
            double share = furyChargeMs / (double)Math.Max(1, furyMaxMs);
            double full = b.Value("MaxDamage", level, 100) * share * share;
            var p = Following;
            Show(EffectType.AreaBlast, Id, new Position { X = radius }, FuryColour);
            foreach (var e in Owner.EnemiesCollision.HitTest(X, Y, radius + 1).OfType<Enemy>().Where(e => e.IsValid() && !e.CannotBeHurt && this.Dist(e) <= radius).ToList())
            {
                int dmg = PetRules.Amount(full * (1 - this.Dist(e) / radius));
                if (dmg <= 0) continue;
                e.Damage(p, time, dmg, false, false, null);
            }
            furyCooldownMs = PetRules.PeriodMs(b.Value("Cooldown", level, 3.6));
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
