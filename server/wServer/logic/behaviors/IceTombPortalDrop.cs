using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.logic.behaviors
{
    internal class IceTombPortalDrop : Behavior
    {
        internal const double Chance = 3.0 / 16;

        internal static bool ForceNext;
#pragma warning disable CS0649
        internal static string WinterSetting;
#pragma warning restore CS0649

        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) => Drop(e.Host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }

        internal static bool Winter()
        {
            return WinterSetting == null ? Season.WinterActive : Season.WinterAt(DateTime.UtcNow, WinterSetting);
        }

        internal static bool Drop(Entity host)
        {
            if (host.Owner == null || !Winter()) return false;
            bool forced = ForceNext;
            ForceNext = false;
            if (!forced && Random.NextDouble() >= Chance) return false;
            var portal = Entity.Resolve(host.Manager, "Ice Tomb Portal") as Portal;
            if (portal == null) return false;
            portal.Move(host.X, host.Y);
            SpawnOnDeath.OpenDropped(portal);
            host.Owner.EnterWorld(portal);
            IceTomb.Log("an Ice Tomb Portal drops at " + host.X + "," + host.Y);
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
