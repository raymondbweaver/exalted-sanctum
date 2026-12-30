using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        private bool WallBetween(Bullet b, Vector2 from, Vector2 to, out Vector2 at)
        {
            at = to;
            if (float.IsNaN(to.x) || float.IsNaN(to.y)) { at = from; return true; }
            float radius = 0.5f * b.Info.CollisionMult, step = Mathf.Clamp(radius, 0.05f, 0.25f);
            Vector2 d = to - from;
            int steps = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / step));
            for (int i = 1; i <= steps; i++)
            {
                Vector2 p = from + d * ((float)i / steps);
                if (world.StopsShot(p.x, p.y, radius, b.Mine, b.Info.PassesCover, b.Info)) { at = p; return true; }
            }
            return false;
        }

        private void Trail(Bullet b)
        {
            if (Options.Bool("noParticles", false)) return;
            if (!b.Mine && b.Info.TrailIntensity < 0f) return;
            b.TrailDue = Mathf.Min(b.TrailDue + Time.deltaTime * 180f, 12f);
            for (; b.TrailDue >= 1f; b.TrailDue -= 1f)
                world.Fx.Spark(b.Position, 100f, b.Info.TrailLifetimeMS / 1000f, b.Info.TrailColor, 0.5f, 3f);
        }

        private const int FxStasis = 1 << 21, FxInvincible = 1 << 23, FxInvulnerable = 1 << 24;

        public static float HitHalf(WorldObject o) { return 0.5f * (o != null && o.Info != null ? o.Info.HitboxScale : 1f); }

        internal static float HitHalf(WorldObject o, ProjectileInfo shot) { return HitHalf(o) * (shot != null ? shot.CollisionMult : 1f); }

        internal static bool OutOfHitList(WorldObject e)
        {
            int fx;
            e.Stats.TryGetValue(StatsType.Effects, out fx);
            bool unseen = e.Info != null && e.Info.Invincible &&
                WorldView.SizePercent(e) <= 0f;
            return (e.Info != null && e.Info.Immune) || unseen || (fx & (FxInvincible | FxStasis)) != 0;
        }

        internal WorldObject FindHit(Vector2 at, ProjectileInfo shot, HashSet<int> skip)
        {
            WorldObject best = null;
            float bestD = float.MaxValue;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || !e.Info.IsEnemy || e.Dead || (skip != null && skip.Contains(e.Id)) || OutOfHitList(e)) continue;
                int hpNow;
                bool hasHp = e.Stats.TryGetValue(StatsType.HP, out hpNow);
                if (hasHp && hpNow <= 0) continue;
                float dx = e.Position.x - at.x, dy = e.Position.y - at.y;
                float half = e.Info.Class == "Wall" ? 0.5f : HitHalf(e, shot);
                if (Mathf.Abs(dx) > half || Mathf.Abs(dy) > half) continue;
                float d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        internal static bool InLaser(Vector2 start, float angle, ProjectileInfo shot, Vector2 p)
        {
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float along = Vector2.Dot(p - start, dir);
            if (along < 0f || along > shot.LaserDistance) return false;
            float half = shot.SizePercent / 100f * 0.5f;
            return (p - (start + dir * along)).sqrMagnitude <= half * half;
        }

        private WorldObject FindLaserHit(Bullet b)
        {
            WorldObject best = null;
            float bestD = float.MaxValue;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || !e.Info.IsEnemy || e.Dead || b.Hit.Contains(e.Id) || OutOfHitList(e)) continue;
                int hpNow;
                if (e.Stats.TryGetValue(StatsType.HP, out hpNow) && hpNow <= 0) continue;
                if (!InLaser(b.Start, b.Angle, b.Info, e.Position)) continue;
                float d = (e.Position - b.Start).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        private bool HitEnemies(Bullet b)
        {
            var best = b.Info.LaserDistance > 0f ? IndexedLaserHit(b) : IndexedHit(b.Position, b.Info, b.Hit);
            if (best == null) return false;
            {
                var e = best;
                b.Hit.Add(e.Id);
                int fx; e.Stats.TryGetValue(StatsType.Effects, out fx);
                var report = HitReportFor(fx, e.Info != null && e.Info.Immune);
                if (report == HitReport.Silent) return true;
                if (report == HitReport.NoDamage)
                {
                    if (b.Prediction == null)
                        host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = b.BulletId, TargetId = e.Id, Killed = false, Damage = 0 });
                    return true;
                }

                SessionStats.Hits++;
                if (b.Prediction != null) { b.Prediction.Hits.Add(e.Id); HitShows(e, b); return true; }
                bool killed = ShowOwnHit(e, b.BulletId, b.Damage, b.Info);
                host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = b.BulletId, TargetId = e.Id, Killed = killed, Damage = 0 });
                if (!killed) HitShows(e, b);
                return true;
            }
        }
        internal enum HitReport { Normal, NoDamage, Silent }

        internal static HitReport HitReportFor(int effects, bool immuneHazard)
        {
            if (immuneHazard || (effects & FxInvincible) != 0) return HitReport.Silent;
            if ((effects & (FxInvulnerable | FxStasis)) != 0) return HitReport.NoDamage;
            return HitReport.Normal;
        }

        private void HitShows(WorldObject e, Bullet b)
        {
            DamageEffect(e, false, true, b.Angle, b.Info.Speed);
            AudioManager.Play(e.Info.HitSound);
        }

        public System.Action PetStasisHit;

        internal static bool CarriesPetStasis(ProjectileInfo p)
        {
            if (p == null) return false;
            foreach (var e in p.Effects) if (e.Key == "Stasis") return true;
            return false;
        }

        private bool HitMe(Bullet b)
        {
            if (host.Me == null || b.Hit.Contains(host.Me.Id)) return false;
            if (host.DashUnhittable) return false;
            float half = HitHalf(host.Me, b.Info);
            if (b.Info.LaserDistance > 0f) { if (!InLaser(b.Start, b.Angle, b.Info, host.MyPosition)) return false; }
            else if (Mathf.Abs(host.MyPosition.x - b.Position.x) >= half || Mathf.Abs(host.MyPosition.y - b.Position.y) >= half) return false;
            if (!ShotCover.SeenHits(b.Info.SeenOver != null, world.ShotSeen(b.Info, b.Position.x, b.Position.y), world.ShotSeen(b.Info, host.MyPosition.x, host.MyPosition.y))) return false;
            b.Hit.Add(host.Me.Id);
            if (host.Me.Info != null && (host.Stat(StatsType.Effects) & (FxInvulnerable | FxInvincible)) == 0)
            {
                AudioManager.Play(host.Me.Info.HitSound); LastHitMe = Time.time;
                DamageEffect(host.Me, false, true, b.Angle, b.Info.Speed);
            }
            host.Send(new PlayerHitPacket { BulletId = b.BulletId, ObjectId = b.OwnerId });
            if (PetStasisHit != null && CarriesPetStasis(b.Info)) PetStasisHit();
            ShowHitOnMe(b);
            return true;
        }

        private struct HitOnMe { public int OwnerId; public FloatingText Text; public int TextSerial; public int Amount; public bool Pierced; public float At; }
        private readonly List<HitOnMe> hitsOnMe = new List<HitOnMe>();

        private void ShowHitOnMe(Bullet b)
        {
            int fx = host.Stat(StatsType.Effects), fx2 = host.Stat(StatsType.Effects2);
            if (host.Me == null || b.Damage <= 0 || (fx & (FxStasis | FxInvincible | FxInvulnerable)) != 0) return;
            bool broken = (fx & (1 << 26)) != 0, pierced = b.Info.ArmorPiercing || broken;
            int amount = b.Info.ArmorPiercing ? b.Damage : ShotRoll.AfterDefense(b.Damage, host.Stat(StatsType.Defense), broken, (fx & (1 << 25)) != 0,
                (fx2 & Fx2Exposed) != 0, (fx2 & Fx2Petrified) != 0, (fx2 & Fx2Curse) != 0, 0f, 0f);
            amount = Mathf.Max(1, amount);
            int hp = host.Stat(StatsType.HP) - DamageShown - UnansweredOnMe();
            hitsOnMe.RemoveAll(h => Time.time - h.At > HitOnMeWait);
            var text = AddText(host.Me.Position, DamageText(amount, hp - amount), DamageColor(pierced), TextKind.Negative, host.Me);
            hitsOnMe.Add(new HitOnMe { OwnerId = b.OwnerId, Text = text, TextSerial = text != null ? text.Serial : 0, Amount = amount, Pierced = pierced, At = Time.time });
        }
        private const float HitOnMeWait = 1.5f;

        private int UnansweredOnMe()
        {
            int n = 0;
            foreach (var h in hitsOnMe) if (Time.time - h.At <= HitOnMeWait) n += h.Amount;
            return n;
        }

        private bool AnswerHitOnMe(DamagePacket d)
        {
            int i = -1;
            for (int j = 0; j < hitsOnMe.Count; j++) if (hitsOnMe[j].OwnerId == d.ObjectId && Time.time - hitsOnMe[j].At <= HitOnMeWait) { i = j; break; }
            if (i < 0) return false;
            var h = hitsOnMe[i];
            hitsOnMe.RemoveAt(i);
            if (h.Text != null && h.Text.Serial == h.TextSerial && (h.Amount != d.Damage || h.Pierced != d.ArmorPierce))
            {
                h.Text.Text = DamageText(d.Damage, host.Stat(StatsType.HP) - DamageShown);
                var c = DamageColor(d.ArmorPierce); c.a = h.Text.Color.a;
                h.Text.Color = c;
            }
            return true;
        }

        internal void OnShotsEnded(ShotsEndedPacket p)
        {
            var ended = new HashSet<KeyValuePair<int, byte>>(p.Shots);
            for (int i = bullets.Count - 1; i >= 0; i--)
                if (!bullets[i].Mine && !bullets[i].Friendly && ended.Contains(new KeyValuePair<int, byte>(bullets[i].OwnerId, bullets[i].BulletId))) Kill(i);
        }

        private void Kill(int index)
        {
            if (!deferPlace) FinishPlacing();
            var b = bullets[index];
            if (b.Prediction != null) { b.Prediction.Live = null; b.Prediction = null; }
            Hide(b);
            pool.Push(b);
            bullets.RemoveAt(index);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
