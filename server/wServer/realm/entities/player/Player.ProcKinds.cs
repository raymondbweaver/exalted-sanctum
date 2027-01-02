using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const int TossLifeMS = 5000;
        private const uint DefaultColor = 0xffffff;

        private float damageTakenMult = 1f;
        private long damageMultUntil;

        internal float DamageTakenMult
        {
            get { return Environment.TickCount64 - damageMultUntil < 0 ? damageTakenMult : 1f; }
        }

        private void RunKindProc(RealmTime time, Item item, ProcEffect eff, Position origin, float angle, Entity target)
        {
            switch (eff.Name)
            {
                case "ObjectToss":
                    if (eff.HasPos && target != null) Toss(eff, origin, angle, false, new Position { X = target.X + eff.PosX, Y = target.Y + eff.PosY });
                    else Toss(eff, origin, angle, false);
                    break;
                case "EffectBlast":
                    ProcEffectBlast(eff);
                    break;
                case "DamageMultAura":
                    ProcDamageMult(eff);
                    break;
                case "StatBoostAura":
                    this.AOE(eff.Range, true, e =>
                    {
                        var plr = e as Player;
                        if (plr == null) return;
                        plr.ProcStatBoost(item, eff);
                    });
                    Blast(Id, eff.Range, eff.Color ?? DefaultColor);
                    break;
                case "Lightning":
                    ProcLightning(time, eff, angle);
                    break;
                case "RaiseDead":
                    RaiseDead(eff, procAim != null ? AimTile(procAim.Value) : new Position { X = X, Y = Y }, ProcSummonBonus(eff), eff.ScaleProjs);
                    break;
            }
        }

        private void Blast(int targetId, float radius, uint color)
        {
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.AreaBlast,
                TargetId = targetId,
                Color = new ARGB(0xff000000 | color),
                PosA = new Position { X = radius }
            }, p => this.Dist(p) < 25);
        }

        private Position TossSpot(ProcEffect eff, Position origin, float angle, bool ability)
        {
            if (!eff.TargetMouse && !(ability && !eff.TargetMouseOff)) return PointAt(origin, angle, eff.MaxDistance);
            float limit = eff.TargetMouseRange > 0 ? eff.TargetMouseRange : eff.MaxDistance;
            if (ability && limit <= 0) limit = MaxAimRange;
            if (procAim == null) return PointAt(origin, angle, limit);
            float dx = procAim.Value.X - origin.X, dy = procAim.Value.Y - origin.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            return limit > 0 && dist > limit ? PointAt(origin, angle, limit) : procAim.Value;
        }

        private void Toss(ProcEffect eff, Position origin, float angle, bool ability, Position? at = null)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(eff.ObjectId, out type))
            {
                Missing("ObjectToss object", eff.ObjectId);
                return;
            }
            Position spot = at ?? TossSpot(eff, origin, angle, ability);
            bool atFeet = spot.X.CompareTo(origin.X) == 0 && spot.Y.CompareTo(origin.Y) == 0;
            if (eff.CenterObject && !atFeet) spot = new Position { X = (float)Math.Floor(spot.X) + 0.5f, Y = (float)Math.Floor(spot.Y) + 0.5f };
            if (spot.X < 0 || spot.Y < 0 || spot.X >= Owner.Map.Width || spot.Y >= Owner.Map.Height) spot = new Position { X = X, Y = Y };
            int life = eff.LifetimeMS > 0 ? eff.LifetimeMS : eff.DurationMS > 0 ? eff.DurationMS : ExistTime(type);
            if (eff.ThrowTimeMS <= 0)
            {
                Land(type, spot, life);
                return;
            }
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = EffectType.Throw,
                Color = new ARGB(0xff000000 | (eff.Color ?? DefaultColor)),
                TargetId = Id, PosB = new Position { X = X, Y = Y },
                PosA = spot,
                Duration = eff.ThrowTimeMS / 1000f
            }, p => this.Dist(p) < 25);
            var world = Owner;
            world.Timers.Add(new WorldTimer(eff.ThrowTimeMS, (w, t) =>
            {
                if (Owner == world) Land(type, spot, life);
            }));
        }

        private void Land(ushort type, Position spot, int life)
        {
            Enlist(new Follower(this, type, life > 0 ? life : TossLifeMS) { LifeGiven = life > 0 }, spot, 0);
        }

        private void ProcEffectBlast(ProcEffect eff)
        {
            this.AOE(eff.Radius, false, e =>
            {
                if (!(e is Enemy en) || en.Hidden || e.HasConditionEffect(ConditionEffects.Invincible)) return;
                foreach (var c in eff.BlastConditions)
                    e.ApplyConditionEffect(new ConditionEffect { Effect = c, DurationMS = eff.DurationMS });
            });
            Blast(Id, eff.Radius, eff.Color ?? 0xffa500);
        }

        private void ProcDamageMult(ProcEffect eff)
        {
            ApplyDamageMult(eff.Mult, eff.DurationMS, eff.Range, eff.AuraSelf, eff.Color);
        }

        private const float GearLightningReach = 10;

        private void ProcLightning(RealmTime time, ProcEffect eff, float angle)
        {
            if (eff.TargetMouse && procAim != null)
            {
                float dx = procAim.Value.X - X, dy = procAim.Value.Y - Y;
                if (dx * dx + dy * dy > 0.0001f) angle = (float)Math.Atan2(dy, dx);
            }
            double half = eff.ArcDegrees / 2 * Math.PI / 180;
            Func<Entity, bool> strikable = e => e is Enemy && !e.ObjectDesc.Invincible && !e.HasConditionEffect(ConditionEffects.Invincible);
            Enemy first = null;
            double best = double.MaxValue;
            this.AOE(GearLightningReach, false, e =>
            {
                if (!strikable(e)) return;
                double off = Math.Abs(Math.IEEERemainder(Math.Atan2(e.Y - Y, e.X - X) - angle, Math.PI * 2));
                double dist = this.DistSqr(e);
                if (off <= half + 1e-6 && dist < best) { best = dist; first = (Enemy)e; }
            });
            ActivateEffect a = eff.Activate.ScaledFor(ScalingStatValue(eff.Activate)).WisFor(ProcStatValue((int)StatsType.Wisdom));
            if (first == null)
            {
                uint missed = 0xff000000 | (a.Color ?? 0xff0088);
                var bolts = new List<Packet>();
                foreach (double off in new[] { 0, half, -half })
                    bolts.Add(new ShowEffectPacket
                    {
                        EffectType = EffectType.Lightning,
                        TargetId = Id,
                        Color = new ARGB(missed),
                        PosA = new Position { X = X + GearLightningReach * (float)Math.Cos(angle + off), Y = Y + GearLightningReach * (float)Math.Sin(angle + off) },
                        PosB = new Position { X = 100 }
                    });
                BroadcastSync(bolts, p => this.Dist(p) < 25);
                return;
            }
            var struck = new List<Enemy>();
            for (Enemy cur = first; cur != null && struck.Count < Math.Min(MaxChain, a.MaxTargets + a.MaxTargetsBonus);)
            {
                struck.Add(cur);
                cur = cur.GetNearestEntity(GearLightningReach, false, e => strikable(e) && !struck.Contains(e)) as Enemy;
            }
            LightningStrike(time, a, struck, 0xff0088, 400);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
