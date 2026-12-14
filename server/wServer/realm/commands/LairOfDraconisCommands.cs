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
    internal class LodCommand : Command
    {
        public LodCommand() : base("lod", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new LairOfDraconis(args ?? "")));
            return true;
        }
    }

    internal class LodInfoCommand : Command
    {
        public LodInfoCommand() : base("lodinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as LairOfDraconis;
            if (w == null)
            {
                player.SendError("Not in the Lair of Draconis.");
                return false;
            }
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                double s;
                if (word.StartsWith("hit="))
                {
                    var d = LairOfDraconis.Dragons.FirstOrDefault(x => x.Short.Equals(word.Substring(4), StringComparison.OrdinalIgnoreCase));
                    var st = d != null ? w.Statue(d.Kind) as Enemy : null;
                    if (st != null) Hit(player, time, st, st.HP);
                }
                else if (word == "use")
                {
                    var portal = w.TeleporterNow != null && w.TeleporterNow.Owner == w ? w.TeleporterNow : w.DeathStatueNow;
                    float x, y;
                    if (portal != null && portal.Owner == w && w.Teleport(portal, out x, out y))
                    {
                        player.Move(portal.X, portal.Y);
                        player.ServerTeleport(x, y);
                        w.Arrived(player, portal);
                    }
                }
                else if (word == "wake" && w.CurrentDragon is Enemy)
                {
                    var e = (Enemy)w.CurrentDragon;
                    Hit(player, time, e, e.HP - (int)(e.MaxHP * 0.90));
                }
                else if (word == "kill" && w.CurrentDragon is Enemy)
                {
                    var e = (Enemy)w.CurrentDragon;
                    Hit(player, time, e, e.HP);
                }
                else if (word.StartsWith("wyvern=") && double.TryParse(word.Substring(7), NumberStyles.Float, CultureInfo.InvariantCulture, out s) && w.Wyvern is Enemy)
                {
                    var e = (Enemy)w.Wyvern;
                    Hit(player, time, e, e.HP - (int)(e.MaxHP * s));
                }
                else if (word.StartsWith("at=") && word.Contains(':'))
                {
                    var xy = word.Substring(3).Split(':');
                    float ax, ay;
                    if (float.TryParse(xy[0], NumberStyles.Float, CultureInfo.InvariantCulture, out ax) &&
                        float.TryParse(xy[1], NumberStyles.Float, CultureInfo.InvariantCulture, out ay)) player.ServerTeleport(ax, ay);
                }
                else if (word == "guards")
                {
                    foreach (var g in w.IvoryGuards.OfType<Enemy>().ToArray())
                        Hit(player, time, g, g.HP - (int)(g.MaxHP * 0.3));
                }
                else if (word == "wkill" && w.Wyvern is Enemy)
                {
                    var e = (Enemy)w.Wyvern;
                    Hit(player, time, e, e.HP);
                }
            }
            string phase = "";
            object o;
            var fighter = w.CurrentDragon ?? w.Wyvern;
            if (fighter != null && fighter.Owner == w && fighter.StateStorage.TryGetValue(LodFight.PhaseKey, out o)) phase = " phase=" + o;
            player.SendInfo(w.Info() + phase);
            return true;
        }

        private static void Hit(Player player, RealmTime time, Enemy e, int dmg)
        {
            if (dmg <= 0 || e.Owner == null) return;
            foreach (var c in new[] { ConditionEffectIndex.Invincible, ConditionEffectIndex.Invulnerable, ConditionEffectIndex.Armored })
                e.ForceConditionEffect(c, false);
            e.Damage(player, time, dmg, true, false, null);
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
