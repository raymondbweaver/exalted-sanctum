using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
        internal static void VolleyShot(SubattackInfo shot, float weaponGap, Vector2 player, float aim, int i, out Vector2 from, out float angle)
        {
            int count = Mathf.Max(1, shot.NumProjectiles);
            float gap = (shot.ArcGap >= 0f ? shot.ArcGap : weaponGap) * Mathf.Deg2Rad;
            angle = aim + shot.DefaultAngle * Mathf.Deg2Rad + gap * (i - (count - 1) / 2f);
            var forward = new Vector2(Mathf.Cos(aim), Mathf.Sin(aim));
            var right = new Vector2(-forward.y, forward.x);
            from = player + right * shot.PosOffsetX + forward * (0.3f + shot.PosOffsetY);
        }

        public void OnEnemyShot(MultiShootPacket p, WorldObject owner)
        {
            ProjectileInfo info = null;
            if (owner != null && owner.Info != null)
            {
                foreach (var pi in owner.Info.Projectiles) if (pi.BulletType == p.BulletType) { info = pi; break; }
                if (info == null && p.BulletType < owner.Info.Projectiles.Count) info = owner.Info.Projectiles[p.BulletType];
            }
            if (info == null) return;
            if (owner != null) owner.SetAttack(p.Angle + p.AngleIncrement * (p.NumShots - 1) / 2f);
            for (int i = 0; i < p.NumShots; i++)
                Spawn(p.OwnerId, (byte)((p.BulletId + i) & 255), info, new Vector2(p.Position.X, p.Position.Y), p.Angle + p.AngleIncrement * i, mine: false, friendly: false)
                    .Damage = p.Damage;
        }

        public void OnAbilityShot(ShootPacket p, WorldObject owner, bool mine)
        {
            ObjectInfo item;
            bool pets = owner != null && owner.Info != null && owner.Info.Class == "Pet";
            if (!(pets ? data.PetShots : data.Objects).TryGetValue(p.ContainerType, out item) || item.Projectiles.Count == 0) return;
            int petOf;
            bool myPets = pets && host.Me != null && owner.Stats.TryGetValue(StatsType.PetOwner, out petOf) && petOf == host.Me.Id;
            if (!mine && !myPets && Options.Bool("noAllyShots", false)) return;
            var start = new Vector2(p.Position.X, p.Position.Y);
            if (mine && Adopt(p.ContainerType, start, p.Angle, p.BulletId, p.Damage, 0.5f)) return;
            var b = Spawn(p.OwnerId, p.BulletId, KindOf(item, p.Kind) ?? item.Projectiles[0], start, p.Angle, mine: mine, friendly: true);
            if (mine) b.Damage = p.Damage;
        }

        private readonly List<PredictedShot> predicted = new List<PredictedShot>();
        private readonly List<KeyValuePair<float, Vector2>> predictedTrails = new List<KeyValuePair<float, Vector2>>();
        private const float PredictionWait = 2f;

        public void PredictAbility(int itemType, ObjectInfo item, Vector2 at)
        {
            predicted.RemoveAll(s => Time.time - s.At > PredictionWait);
            predictedTrails.RemoveAll(t => Time.time - t.Key > PredictionWait);
            if (host.Me == null || item.AbilityNames.Length > 0 || item.Projectiles.Count == 0) return;
            foreach (var act in item.Activates)
            {
                if (act.Attributes.ContainsKey("statModNumShots")) continue;
                if (act.Kind == "BulletNova")
                {
                    int n = Mathf.Min(64, (int)act.Number("numShots") > 0 ? (int)act.Number("numShots") : item.NumProjectiles > 1 ? item.NumProjectiles : 20);
                    float total = item.ArcGapDegrees * n;
                    float step = total >= 350f && total <= 361f ? item.ArcGapDegrees * Mathf.Deg2Rad : Mathf.PI * 2f / n;
                    for (int i = 0; i < n; i++) Predict(itemType, item.Projectiles[0], at, i * step);
                    var me = host.Me;
                    world.Fx.ShowEffect(new ShowEffectPacket { EffectType = TrailEffect, TargetId = me.Id, PosA = new Position(at.x, at.y), A = 0xFF }, me);
                    predictedTrails.Add(new KeyValuePair<float, Vector2>(Time.time, at));
                }
                else if (act.Kind == "Shoot") ShootFrom(itemType, item, at);
            }
        }

        public void PredictShoot(int itemType, ObjectInfo item, Vector2 at)
        {
            predicted.RemoveAll(s => Time.time - s.At > PredictionWait);
            if (host.Me == null || item.AbilityNames.Length > 0 || item.Projectiles.Count == 0) return;
            ShootFrom(itemType, item, at);
        }

        private void ShootFrom(int itemType, ObjectInfo item, Vector2 at)
        {
            int n = Mathf.Max(1, item.NumProjectiles);
            float gap = item.ArcGapDegrees * Mathf.Deg2Rad;
            var from = host.MyPosition;
            float aim = Mathf.Atan2(at.y - from.y, at.x - from.x), first = aim - (n - 1) / 2f * gap;
            for (int i = 0; i < n; i++) Predict(itemType, item.Projectiles[0], from, first + gap * i);
            host.Me.SetAttack(aim);
        }

        private const byte TrailEffect = 7;

        private void Predict(int itemType, ProjectileInfo info, Vector2 start, float angle)
        {
            var b = Spawn(host.Me.Id, 0, info, start, angle, mine: true, friendly: true);
            var shot = new PredictedShot { Item = itemType, Info = info, Start = start, Angle = angle, At = Time.time, Live = b };
            b.Prediction = shot;
            predicted.Add(shot);
        }

        private bool Adopt(int itemType, Vector2 start, float angle, byte bulletId, int damage, float startSlack)
        {
            PredictedShot best = null;
            float bestTurn = 0.15f;
            foreach (var s in predicted)
            {
                if (s.Item != itemType || Time.time - s.At > PredictionWait || Vector2.Distance(s.Start, start) > startSlack) continue;
                float turn = Mathf.Abs(Mathf.DeltaAngle(s.Angle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                if (turn <= bestTurn) { bestTurn = turn; best = s; }
            }
            if (best == null) return false;
            predicted.Remove(best);
            if (best.Live != null) { best.Live.Prediction = null; best.Live.BulletId = bulletId; best.Live.Damage = damage; }
            foreach (var id in best.Hits)
            {
                var e = world.Find(id);
                bool killed = e != null && ShowOwnHit(e, bulletId, damage, best.Info);
                host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = bulletId, TargetId = id, Killed = killed, Damage = 0 });
            }
            return true;
        }

        private bool TrailDrawn(ShowEffectPacket p)
        {
            if (p.EffectType != TrailEffect || host.Me == null || p.TargetId != host.Me.Id) return false;
            predictedTrails.RemoveAll(t => Time.time - t.Key > PredictionWait);
            int i = predictedTrails.FindIndex(t => Vector2.Distance(t.Value, new Vector2(p.PosA.X, p.PosA.Y)) < 0.5f);
            if (i < 0) return false;
            predictedTrails.RemoveAt(i);
            return true;
        }

        public void OnAllyShot(AllyShootPacket p, WorldObject owner, bool mine = false)
        {
            ObjectInfo weapon;
            if (owner == null || !data.Objects.TryGetValue(p.ContainerType, out weapon) || weapon.Projectiles.Count == 0) return;
            if (mine && Adopt(p.ContainerType, p.HasPosition ? new Vector2(p.Position.X, p.Position.Y) : owner.Position, p.Angle, p.BulletId, 0, 4f)) return;
            int dex, fx;
            if (owner.Stats.TryGetValue(StatsType.Dexterity, out dex))
            {
                owner.Stats.TryGetValue(StatsType.Effects, out fx);
                owner.SetAttack(p.Angle, CharAnim.PlayerAttackMs(AttacksPerSecond((fx & (1 << 5)) != 0 ? 0f : dex, fx), weapon.RateOfFire));
            }
            else owner.SetAttack(p.Angle);
            if (!mine && Options.Bool("noAllyShots", false)) return;
            var kind = KindOf(weapon, p.Kind) ?? weapon.Projectiles[0];
            Spawn(p.OwnerId, p.BulletId, kind, p.HasPosition ? new Vector2(p.Position.X, p.Position.Y) : owner.Position, p.Angle, mine: mine, friendly: true, weapon: true);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
