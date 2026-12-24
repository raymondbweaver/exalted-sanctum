using System;
using System.Collections.Generic;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class ShootSwing : CycleBehavior, IShootsProjectiles
    {
        private readonly double radius;
        private readonly int count;
        private readonly double shootAngle;
        private readonly int projectileIndex;
        private readonly double offset;
        private readonly double swing;
        private readonly bool opposite;
        private readonly int coolDownOffset;
        private readonly Cooldown coolDown;

        private sealed class SwingState
        {
            public int Cool, Volleys;
            public bool Locked;
            public float X, Y;
        }

        public ShootSwing(double radius, int count = 1, double? shootAngle = null, int projectileIndex = 0, double offset = 0,
            double swing = 0, bool opposite = false, int coolDownOffset = 0, Cooldown coolDown = new Cooldown())
        {
            this.radius = radius;
            this.count = count;
            this.shootAngle = count == 1 ? 0 : (shootAngle ?? 360.0 / count) * Math.PI / 180;
            this.projectileIndex = projectileIndex;
            this.offset = offset * Math.PI / 180;
            this.swing = swing * Math.PI / 180;
            this.opposite = opposite;
            this.coolDownOffset = coolDownOffset;
            this.coolDown = coolDown.Normalize();
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new SwingState { Cool = Cooldown.OnEntry(coolDownOffset, time) };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var s = state as SwingState;
            if (s == null) return;
            Status = CycleStatus.InProgress;
            if (!Cooldown.Elapse(ref s.Cool, time))
                return;
            Entity player = host.GetNearestEntity(radius, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || !s.Locked && player == null)
            {
                s.Cool = 200;
                return;
            }
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
            if (desc == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            if (!s.Locked)
            {
                s.Locked = true;
                s.X = player.X;
                s.Y = player.Y;
            }
            double turn = offset + (s.Volleys % 2 == 1 ? swing : 0);
            ShotStart.Fire(host, desc, pos =>
            {
                double angle = Math.Atan2(s.Y - pos.Y, s.X - pos.X) + turn;
                DazedVolley.Send(host, desc, dmg, time, pos, angle - shootAngle * (count - 1) / 2, shootAngle, count, false);
                if (opposite)
                    DazedVolley.Send(host, desc, dmg, time, pos, angle + Math.PI - shootAngle * (count - 1) / 2, shootAngle, count, false);
            });
            s.Volleys++;
            s.Cool = Cooldown.Rearm(s.Cool, coolDown.Next(Random), time);
            Status = CycleStatus.Completed;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
