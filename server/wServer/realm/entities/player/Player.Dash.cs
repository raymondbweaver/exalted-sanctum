using System;
using System.Collections.Generic;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const float DashLagSlack = 2f;
        private const int DashTimeSlackMS = 250;

        private Item dashItem;
        private int dashCharges;
        private long dashFrom, dashUntil, dashNextAt;
        private int dashAmount, dashEndIndex;
        private Position? dashEnd;
        private long dashEndBy, unhittableUntil;
        private bool dashEnded;
        private float dashAngle;
        private readonly List<long> dashStacks = new List<long>();
        private ActivateEffect dashStackEff;
        private int dashStackBoost;

        internal bool DashUnhittable { get { return Environment.TickCount64 - unhittableUntil < 0; } }

        private void ActivateChannelDash(Item item, ActivateEffect eff)
        {
            long now = Environment.TickCount64;
            dashItem = item;
            dashCharges = Math.Max(1, eff.Amount);
            dashAmount = dashCharges;
            dashFrom = now + eff.ChannelTimeMS;
            dashUntil = dashFrom + eff.DurationMS;
            dashNextAt = dashFrom;
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = (EffectType)37,
                TargetId = Id,
                Color = new ARGB(0xffffffff),
                Duration = eff.ChannelTimeMS / 1000f
            }, p => this.Dist(p) < 25);
        }

        public void DashStart(RealmTime time, Position start, Position end)
        {
            long now = Environment.TickCount64;
            Item item = Inventory[1];
            ActivateEffect dash = item != null ? item.StartUseEffects.FirstOrDefault(a => a.Effect == ActivateEffects.Dash) : null;
            string why = null;
            if (dash == null || dashItem != item) why = "no dash open";
            else if (dashCharges <= 0 || now - dashUntil >= 0) why = "no dash left";
            else if (now - dashFrom < -DashTimeSlackMS || now - dashNextAt < -DashTimeSlackMS) why = "too soon";
            else if (Paused || HasConditionEffect(ConditionEffects.Stasis)
                || HasConditionEffect(ConditionEffects.Paralyzed) || HasConditionEffect(ConditionEffects.Petrified))
                why = "cannot move";
            float sx = start.X - X, sy = start.Y - Y, dx = end.X - start.X, dy = end.Y - start.Y;
            float len = (float)Math.Sqrt(dx * dx + dy * dy);
            if (why == null && (float.IsNaN(len) || sx * sx + sy * sy > DashLagSlack * DashLagSlack)) why = "starts away from the player";
            else if (why == null && len > dash.MaxDistance + 0.05f) why = string.Format("{0:0.00} tiles, at most {1:0.00}", len, dash.MaxDistance);
            if (why == null)
            {
                var map = new WorldMoveMap(Owner);
                float nx, ny;
                PlayerMove.Move(map.Walkable, map.FullOccupy, start.X, start.Y, end.X, end.Y, out nx, out ny);
                if (Math.Abs(nx - end.X) > 0.05f || Math.Abs(ny - end.Y) > 0.05f) why = "through a wall";
            }
            if (why != null)
            {
                log.InfoFormat("Dash refused: {0} in {1}: {2}", Name, Owner.Name, why);
                return;
            }

            dashCharges--;
            int index = dashAmount - dashCharges;
            if (dashCharges <= 0) dashItem = null;
            float speed = Math.Max(0.001f, dash.DashSpeed / 1000f);
            int flightMS = (int)(len / speed);
            unhittableUntil = now + flightMS + dash.PostCondDurationMS + DashTimeSlackMS;
            walk.AllowDash(start.X, start.Y, end.X, end.Y, walkClock.ElapsedMilliseconds + flightMS + 3000);
            BroadcastSync(new ShowEffectPacket
            {
                EffectType = (EffectType)36,
                TargetId = Id,
                PosA = start,
                PosB = end,
                Color = EffectColor(dash.Color),
                Duration = dash.DashSpeed
            }, p => p != this && this.Dist(p) < 25);
            DashHits(time, item, dash, start, end);
            if (dashEnd != null) RunEndUse(time, item, dashEnd.Value, dashEndIndex);
            RunDashProcs(time, item, item.DashStartProcs, start, (float)Math.Atan2(dy, dx), end, index);
            dashEnd = end;
            dashEndIndex = index;
            dashEnded = false;
            dashEndBy = now + flightMS + 400 + 1000;
            dashAngle = len > 0.01f ? (float)Math.Atan2(dy, dx) : 0f;
            dashNextAt = now + flightMS + dash.CooldownMS;
        }

        public void DashEnd(RealmTime time)
        {
            if (dashEnd == null) return;
            dashEndBy = Math.Min(dashEndBy, Environment.TickCount64 + 400);
            dashEnded = true;
        }

        private void DashHits(RealmTime time, Item item, ActivateEffect dash, Position a, Position b)
        {
            float lx = b.X - a.X, ly = b.Y - a.Y, len2 = Math.Max(1e-6f, lx * lx + ly * ly), reach = dash.Width / 2f + 0.5f;
            var hit = new List<Enemy>();
            Owner.AOE(new Position { X = (a.X + b.X) / 2, Y = (a.Y + b.Y) / 2 }, (float)Math.Sqrt(len2) / 2 + reach, false, e =>
            {
                var enemy = e as Enemy;
                if (enemy == null) return;
                float t = Math.Max(0, Math.Min(1, ((e.X - a.X) * lx + (e.Y - a.Y) * ly) / len2));
                float px = a.X + lx * t - e.X, py = a.Y + ly * t - e.Y;
                if (px * px + py * py <= reach * reach) hit.Add(enemy);
            });
            foreach (var enemy in hit)
            {
                if (dash.Damage > 0) enemy.Damage(this, time, dash.Damage, false, null, null, new ConditionEffect[0]);
                if (dash.ConditionEffect != null && dash.EffectDuration > 0)
                    enemy.ApplyConditionEffect(new ConditionEffect { Effect = dash.ConditionEffect.Value, DurationMS = (int)(dash.EffectDuration * 1000) });
                AddDashStack(item, dash);
            }
        }

        private void AddDashStack(Item item, ActivateEffect dash)
        {
            if (!dash.Multiplied || dash.AmountPerEnemy.Length == 0 || dash.EffectDurationMS <= 0 || BoostIndex(dash.Stats) < 0) return;
            if (dashStacks.Count >= dash.AmountPerEnemy.Length) dashStacks.RemoveAt(0);
            dashStacks.Add(Environment.TickCount64 + dash.EffectDurationMS);
            dashStackEff = dash;
            ApplyDashStacks(item.ObjectType);
        }

        private void ApplyDashStacks(ushort itemType)
        {
            var dash = dashStackEff;
            if (dash == null) return;
            int idx = BoostIndex(dash.Stats), count = dashStacks.Count;
            long now = Environment.TickCount64;
            float pct = count > 0 ? dash.AmountPerEnemy[Math.Min(count, dash.AmountPerEnemy.Length) - 1] : 0;
            int without = Stats[idx] + Boost[idx] - dashStackBoost;
            dashStackBoost = (int)(without * pct / 100f);
            AddTimedBoost(itemType, "noStackItm", idx, dashStackBoost, count > 0 ? (int)Math.Max(1, dashStacks.Max() - now) : 1);
        }

        private void DashTick(RealmTime time)
        {
            long now = Environment.TickCount64;
            if (dashEnd != null)
            {
                var end = dashEnd.Value;
                bool there = (end.X - X) * (end.X - X) + (end.Y - Y) * (end.Y - Y) < 0.25f;
                if (dashEnded && there || now - dashEndBy >= 0)
                {
                    dashEnd = null;
                    dashEnded = false;
                    RunEndUse(time, Inventory[1], end, dashEndIndex);
                }
            }
            if (dashStacks.Count > 0 && DropDashStacks(now) > 0 && Inventory[1] != null)
                ApplyDashStacks(Inventory[1].ObjectType);
        }

        private int DropDashStacks(long now) { return dashStacks.RemoveAll(e => now - e >= 0); }

        private void RunEndUse(RealmTime time, Item item, Position end, int index)
        {
            if (item == null) return;
            var aim = new Position { X = end.X + (float)Math.Cos(dashAngle), Y = end.Y + (float)Math.Sin(dashAngle) };
            RunDashProcs(time, item, item.DashEndProcs, end, dashAngle, aim, index);
            foreach (var baseEff in item.EndUseEffects)
            {
                ActivateEffect eff = baseEff.ScaledFor(ScalingStatValue(baseEff));
                switch (eff.Effect)
                {
                    case ActivateEffects.HealNova:
                        if (eff.Damage > 0) HealNovaBurst(time, eff);
                        break;
                    case ActivateEffects.BulletCreate:
                        ActivateBulletCreate(time, item, null, eff, aim);
                        break;
                    case ActivateEffects.BoostRange:
                        ActivateKind(time, item, 1, eff, aim);
                        break;
                    case ActivateEffects.Shoot:
                        if (item.Projectiles.Length > 0) ActivateShoot(time, item, aim, eff.DamageBonus, 0, end);
                        break;
                }
            }
        }

        private void RunDashProcs(RealmTime time, Item item, ProcEffect[] procs, Position at, float angle, Position aim, int index)
        {
            if (procs == null || procs.Length == 0) return;
            Position? before = procAim;
            procAim = aim;
            try
            {
                foreach (var eff in procs)
                    if (eff.Family == "OnPlayerAbilityActivate" && (eff.OnDashIndex == 0 || eff.OnDashIndex == index))
                        TryProc(time, item, 1, eff, at, angle, null);
            }
            finally { procAim = before; }
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
