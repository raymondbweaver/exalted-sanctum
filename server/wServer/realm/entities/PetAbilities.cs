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
        private int savageMs;
        private int furyChargeMs, furyMaxMs, furyCooldownMs;
        private bool furyCharging;

        private const uint AttackColour = 0xffffffff;
        private const float SavageSpeed = 15f, SavageReach = 0.6f;
        private const int SavageMaxMs = 1500;
        private const int FuryMinChargeMs = 250;
        private const float FuryEdgeShare = 0.5f;
        private const float MinZapDelay = 0.2f;

        private const int CombatHealDelayMs = 2000;

        private PetData Data { get { return PetData.Get(Manager.GameData); } }

        private static bool IsHeal(PetData.Behavior b) { return b.Base == "PetHeal" || b.Base == "PetMagicHeal"; }

        public void Damage(int dmg, Entity chr, bool noDef, bool toSelf = false, float pvpReduction = 0.20f)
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
                        int amount = (int)Math.Round(b.Value("MaxHeal", level, 0));
                        if (!p.HealFromPet(this, amount, b.Base == "PetMagicHeal")) return 0;
                        return Ms(b.Value("Cooldown", level, 10));
                    }
                case "PetShoot":
                    {
                        var target = NearestEnemy(b.Value("ThreatRange", level, 6));
                        if (target == null) return 0;
                        int dmg = Math.Max(1, (int)Math.Round(b.Value("Damage", level, 1)));
                        p.BroadcastSync(new ShowEffectPacket
                        {
                            EffectType = EffectType.Trail, TargetId = Id, PosA = new Position { X = target.X, Y = target.Y }, Color = new ARGB(AttackColour)
                        }, q => this.Dist(q) < 25);
                        target.Damage(p, time, dmg, false, false, null);
                        LastHit = dmg;
                        return Ms(b.Value("Delay", level, 5));
                    }
                case "PetZap":
                    {
                        float range = (float)b.Value("ThreatRange", level, 0.35);
                        var hit = Owner.EnemiesCollision.HitTest(X, Y, range + 1).OfType<Enemy>().Where(e => e.IsValid() && !e.CannotBeHurt && this.Dist(e) <= range).ToList();
                        if (hit.Count == 0) return 0;
                        double dmg = b.Value("Damage", level, 5), spread = b.Value("DamageRange", level, 0);
                        double chance = b.Value("Effect.Probability", level, 0);
                        int paralyseMs = Ms(b.Value("Effect.Duration", level, 0.4));
                        uint colour = 0xff000000 | (uint)Utils.FromString(b.Text("Color") ?? "0xffffff");
                        foreach (var e in hit)
                        {
                            int roll = Math.Max(1, (int)Math.Round(dmg + (rand.NextDouble() - 0.5) * spread));
                            var effs = rand.NextDouble() < chance
                                ? new[] { new ConditionEffect { Effect = ConditionEffectIndex.Paralyzed, DurationMS = paralyseMs } }
                                : new ConditionEffect[0];
                            p.BroadcastSync(new ShowEffectPacket
                            {
                                EffectType = EffectType.Lightning, TargetId = Id, PosA = new Position { X = e.X, Y = e.Y }, PosB = new Position { X = 16 }, Color = new ARGB(colour)
                            }, q => this.Dist(q) < 25);
                            e.Damage(p, time, roll, false, false, null, effs);
                            LastHit = roll;
                        }
                        return Ms(Math.Max(MinZapDelay, b.Value("Delay", level, 1)));
                    }
                case "PetSavage":
                    {
                        var target = NearestEnemy(b.Value("Tiles", level, 2.5));
                        if (target == null) return 0;
                        savageTarget = target;
                        savageMs = SavageMaxMs;
                        return Ms(b.Value("Frequency", level, 8));
                    }
                case "PetDecoy":
                    {
                        if (luring || p.HasConditionEffect(ConditionEffects.Invisible)) return 0;
                        if (NearestEnemy(b.Value("Radius", level, 3)) == null) return 0;
                        int duration = Ms(b.Value("Duration", level, 3));
                        StartLure(duration);
                        return duration + Ms(b.Value("Cooldown", level, 10));
                    }
            }
            return 0;
        }

        public int LastHit { get; private set; }

        private Enemy NearestEnemy(double range)
        {
            return this.GetNearestEntity(range, false, e => e is Enemy en && !en.CannotBeHurt) as Enemy;
        }

        private bool Charge(float dt, int ms)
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
            float step = Math.Min(d - SavageReach * 0.5f, SavageSpeed * dt);
            MoveTo(X + dx / d * step, Y + dy / d * step);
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
                    furyMaxMs = Ms(b.Value("MaxChargeTime", level, 5));
                    Following.BroadcastSync(new ShowEffectPacket
                    {
                        EffectType = EffectType.RisingFury, TargetId = Id, PosA = new Position { X = furyMaxMs / 1000f }
                    }, q => this.Dist(q) < 25);
                }
                furyChargeMs = Math.Min(furyMaxMs, furyChargeMs + ms);
                return;
            }
            if (!furyCharging) return;
            furyCharging = false;
            if (furyChargeMs < FuryMinChargeMs) return;
            float share = furyChargeMs / (float)Math.Max(1, furyMaxMs);
            double full = b.Value("MaxDamage", level, 100) * share;
            var p = Following;
            p.BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast, TargetId = Id, PosA = new Position { X = radius }, Color = new ARGB(0xffff8000)
            }, q => this.Dist(q) < 25);
            foreach (var e in Owner.EnemiesCollision.HitTest(X, Y, radius + 1).OfType<Enemy>().Where(e => e.IsValid() && !e.CannotBeHurt && this.Dist(e) <= radius).ToList())
            {
                int dmg = Math.Max(1, (int)Math.Round(full * (1 - (1 - FuryEdgeShare) * this.Dist(e) / radius)));
                e.Damage(p, time, dmg, false, false, null);
                LastHit = dmg;
            }
            furyCooldownMs = Ms(b.Value("Cooldown", level, 3.6));
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
