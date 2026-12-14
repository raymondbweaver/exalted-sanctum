using System;
using System.Collections.Generic;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{

    internal class PuppetArenaDeath : Behavior
    {
        private static readonly HashSet<string> Helpers = new HashSet<string>
        {
            "HomingFire", "Huntress Trap", "Puppet Clone", "Encore Huntress Statue", "Encore Trickster Statue", "Confuse Puppet Statue",
            "Bleed Puppet Statue", "Encore Huntress", "Encore Trickster", "Confuse Puppet", "Bleed Puppet"
        };

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var world = e.Host.Owner;
                if (world == null) return;
                OryxmaniaRumble.Place(world, "Realm Portal", e.Host.X, e.Host.Y + 2f);
                world.BroadcastPacket(new ShowEffectPacket { EffectType = EffectType.Overlay, Color = new ARGB(50u << 24), Duration = 900 }, null);
                foreach (var en in new List<Entity>(world.Enemies.Values))
                    if (en != e.Host && en.ObjectDesc != null && Helpers.Contains(en.ObjectDesc.ObjectId)) world.LeaveWorld(en);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
        }
    }

    internal class PuppetArenaIndigo : Behavior, IShootsProjectiles
    {
        private const int Id = 1, Count = 3, EveryMs = 800;
        private const double Gap = 55;
        private const float Reach = 1.5f, Radius = 1.5f;

        public IEnumerable<int> ProjectileIds
        {
            get { yield return Id; }
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool = (int)state - time.thisTickTimes;
            if (cool <= 0)
            {
                Entity player = host.GetNearestEntity(20, null);
                if (player != null)
                {
                    double a = Math.Atan2(player.Y - host.Y, player.X - host.X);
                    ShootVolleys.Fire(host, time, p => Math.Atan2(player.Y - p.Y, player.X - p.X), Id, Count, Gap);
                    host.Owner.BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.BlastWave,
                        TargetId = host.Id,
                        Color = new ARGB(0xffffffff),
                        PosA = new Position { X = host.X + Reach * (float)Math.Cos(a), Y = host.Y + Reach * (float)Math.Sin(a) },
                        PosB = new Position { X = Radius, Y = 0 }
                    }, null);
                }
                cool += EveryMs;
            }
            state = cool;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
