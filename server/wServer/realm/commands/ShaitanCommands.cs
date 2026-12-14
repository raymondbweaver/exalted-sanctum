using System;
using System.Globalization;
using System.Linq;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ShaitanCommand : Command
    {
        public ShaitanCommand() : base("shaitan", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new Shaitan()));
            return true;
        }
    }

    internal class ShaitanInfoCommand : Command
    {
        public ShaitanInfoCommand() : base("shaitaninfo", 7) { }

        private static readonly ConditionEffectIndex[] Shields = { ConditionEffectIndex.Invincible, ConditionEffectIndex.Invulnerable, ConditionEffectIndex.Armored };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as Shaitan;
            if (w == null)
            {
                player.SendError("Not in the Lair of Shaitan.");
                return false;
            }
            Func<string, Enemy[]> all = id => w.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == id).ToArray();
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                double s;
                if (word.StartsWith("hp=") && double.TryParse(word.Substring(3), NumberStyles.Float, CultureInfo.InvariantCulture, out s))
                    foreach (var e in all(ShaitanFight.Head)) Hit(player, time, e, e.HP - (int) (e.MaxHP * s));
                else if (word == "hands" || word == "left" || word == "right")
                {
                    if (word != "right") foreach (var e in all(ShaitanFight.LeftHand)) Hit(player, time, e, e.HP);
                    if (word != "left") foreach (var e in all(ShaitanFight.RightHand)) Hit(player, time, e, e.HP);
                }
                else if (word == "creeps")
                    foreach (var e in all(ShaitanFight.CreepyHands)) Hit(player, time, e, e.HP);
                else if (word == "heads")
                    foreach (var e in all(ShaitanFight.CreepyHead)) Hit(player, time, e, e.HP);
                else if (word.StartsWith("at=") && word.Contains(':'))
                {
                    var xy = word.Substring(3).Split(':');
                    float ax, ay;
                    if (float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out ax) &&
                        float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ay)) player.ServerTeleport(ax, ay);
                }
            }
            player.SendInfo(w.Info());
            return true;
        }

        private static void Hit(Player player, RealmTime time, Enemy e, int dmg)
        {
            if (dmg <= 0 || e.Owner == null) return;
            var on = Shields.Where(c => e.HasConditionEffect(ConditionEffect.Flag(c))).ToArray();
            foreach (var c in on) e.ForceConditionEffect(c, false);
            e.Damage(player, time, dmg, true, false, null);
            foreach (var c in on) if (e.Owner != null) e.ForceConditionEffect(c, true);
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
