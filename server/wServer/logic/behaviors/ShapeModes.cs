using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal class ShapeModes : Behavior, IShootsProjectiles
    {
        public struct Mode
        {
            public readonly ShootVolleys.Volley[] Shapes;
            public readonly int Interval, Volleys;

            public Mode(int interval, int volleys, params ShootVolleys.Volley[] shapes)
            {
                Interval = interval;
                Volleys = volleys;
                Shapes = shapes;
            }
        }

        private sealed class ModeState
        {
            public int Mode, Index, Cool;
        }

        private readonly double radius;
        private readonly Mode[] modes;

        public ShapeModes(double radius, params Mode[] modes)
        {
            this.radius = radius;
            this.modes = modes;
        }

        public IEnumerable<int> ProjectileIds { get { return modes.SelectMany(m => m.Shapes.Select(v => v.Projectile)); } }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new ModeState();
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var st = state as ModeState ?? (ModeState)(state = new ModeState());
            st.Cool -= time.thisTickTimes;
            if (st.Cool > 0) return;
            Entity player = host.GetNearestEntity(radius, null);
            if (host.HasConditionEffect(ConditionEffects.Stunned) || player == null)
            {
                st.Cool = 0;
                return;
            }
            Mode m = modes[st.Mode];
            ShootVolleys.Volley v = m.Shapes[st.Index % m.Shapes.Length];
            double offset = v.AngleOffset * Math.PI / 180;
            ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X) + offset, v.Projectile, v.Count, v.Gap);
            if (++st.Index >= m.Volleys)
            {
                st.Index = 0;
                st.Mode = (st.Mode + 1) % modes.Length;
            }
            st.Cool += modes[st.Mode].Interval;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
