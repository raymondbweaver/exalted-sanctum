using System;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class RaverSkulls : Behavior
    {
        private const int CycleMs = 1000, SecondMs = 400;

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int before = (int)state, now = before + time.thisTickTimes;
            state = now;
            if (before == 0 || before % CycleMs > now % CycleMs || (before % CycleMs < SecondMs && now % CycleMs >= SecondMs))
                Fire(host, time);
        }

        private static void Fire(Entity host, RealmTime time)
        {
            ProjectileDesc desc = host.ObjectDesc.ProjectileById(11);
            if (desc == null || host.Owner == null) return;
            int dmg = Enemy.ScaleShot(host, Random.Next(desc.MinDamage, desc.MaxDamage));
            double first = Random.NextDouble() * Math.PI / 2, gap = Math.PI / 2;
            ShotStart.Fire(host, desc, pos => DazedVolley.Send(host, desc, dmg, time, pos, first, gap, 4));
        }
    }

    internal class RaverDeath : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var host = e.Host;
                if (host.Owner is OryxmaniaArenaWorld) OryxmaniaRumble.Place(host.Owner, "Realm Portal", host.X, host.Y);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
