using System.Collections.Generic;
using wServer.realm.entities;

namespace wServer.realm
{
    internal partial class Oryx
    {
        private static readonly HashSet<string> HeroHelperKinds = new HashSet<string>
        {
            "New Cube God",
            "Actual Ent Ancient",
            "Ghost King",
            "Actual Ghost King",
            "Actual Lich",
            "New Grand Sphinx",
            "New Garnet Statue",
            "New Jade Statue",
            "New Temple Encounter",
            "New Pentaract",
            "New Turkey God",
            "New LOD Rock Dragon Head",
            "New Hermit God",
            "New Ghost Ship",
            "Oasis Giant",
            "Phoenix Lord",
        };

        private const int HeroHelperMs = 12400;

        private void LayHeroHelper(Enemy enemy)
        {
            if (enemy.ObjectDesc == null || !HeroHelperKinds.Contains(enemy.ObjectDesc.ObjectId) || world == null) return;
            Entity helper = Entity.Resolve(world.Manager, "Hero Helper Object");
            helper.Move(enemy.X, enemy.Y);
            world.EnterWorld(helper);
            world.Timers.Add(new WorldTimer(HeroHelperMs, (w, t) => { if (helper.Owner != null) w.LeaveWorld(helper); }));
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
