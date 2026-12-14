using System.Collections.Generic;
using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class CultistCommand : Command
    {
        public CultistCommand() : base("cultist", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int seed;
            var hideout = int.TryParse((args ?? "").Trim(), out seed) ? new CultistHideout(seed) : new CultistHideout();
            CastleCommand.Go(player, player.Manager.AddWorld(hideout));
            return true;
        }
    }

    internal class CultistInfoCommand : Command
    {
        public CultistInfoCommand() : base("cultistinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var hideout = player.Owner as CultistHideout;
            if (hideout == null || hideout.Layout == null)
            {
                player.SendError("Not in a Cultist Hideout.");
                return false;
            }
            var s = hideout.Layout;
            var b = new StringBuilder("CULTIST");
            b.AppendFormat(" legs={0} forks={1} lore={2} spawn={3},{4} boss={5},{6} groups={7} beams={8}",
                string.Join(" ", s.Legs.Select((l, i) => s.Turns[i] + "" + l)),
                string.Join(";", s.Forks.Select(f => f.MouthX + "," + f.MouthY + f.Side + (f.MouthBeam ? "+beam" : "-nobeam") + (f.WayOnBeam ? "+wayon" : ""))),
                s.Lore ? s.LoreX + "," + s.LoreY : "none", s.SpawnX, s.SpawnY, s.BossX, s.BossY, s.GroupSpots.Count, s.Beams);
            if (s.GroupSpots.Count > 0) b.AppendFormat(" group1={0},{1}", s.GroupSpots[0][0], s.GroupSpots[0][1]);
            var alive = new SortedDictionary<string, int>();
            foreach (var e in hideout.Enemies.Values)
            {
                if (e.ObjectDesc == null) continue;
                int n;
                alive.TryGetValue(e.ObjectDesc.ObjectId, out n);
                alive[e.ObjectDesc.ObjectId] = n + 1;
            }
            b.AppendFormat(" alive={0} ({1})", hideout.EnemiesAlive(), string.Join(", ", alive.Select(kv => kv.Value + " " + kv.Key)));
            player.SendInfo(b.ToString());

            var fight = Cult.FightIn(hideout);
            if (fight == null) return true;
            var f = new StringBuilder("CULTFIGHT");
            f.AppendFormat(" stage={0} round={1} cut={2:0.00} waves={3}", fight.Stage, fight.Round, fight.Threshold, fight.Waves);
            foreach (string name in Cult.Five)
            {
                CultistBoss.Cultist c;
                if (!fight.Bosses.TryGetValue(name, out c)) continue;
                var e = c.Host as Enemy;
                f.AppendFormat(" | {0} {1} hp={2:0.0}% {3}{4} style={5} at={6:0.0},{7:0.0}", name.Substring(3), c.Mode,
                    e != null && e.MaxHP > 0 ? 100.0 * e.HP / e.MaxHP : 0, c.Done ? "done " : "",
                    c.Host.HasConditionEffect(ConditionEffects.Invincible) ? "inv" : "open", c.Host.PresentationStyle ?? "-",
                    c.Host.X - fight.CX, c.Host.Y - fight.CY);
            }
            foreach (string name in new[] { Cult.Molek, Cult.Balaam, "LH Balaam 1", "LH Balaam 2", "LH Balaam 3", Cult.Malus2 })
                foreach (var e in Cult.Named(hideout, name).OfType<Enemy>())
                    f.AppendFormat(" | {0} hp={1:0.0}% {2}{3} style={4} at={5:0.0},{6:0.0}", name.Substring(3), 100.0 * e.HP / e.MaxHP,
                        e.HasConditionEffect(ConditionEffects.Invincible) ? "inv" : "open",
                        e.HasConditionEffect(ConditionEffects.Invulnerable) ? "+invul" : "", e.PresentationStyle ?? "-", e.X - fight.CX, e.Y - fight.CY);
            int flames = Cult.Named(hideout, Cult.Flame).Count();
            if (flames > 0) f.AppendFormat(" | flames={0}", flames);
            int circles = Cult.Named(hideout, Cult.Circle).Count(c => string.IsNullOrEmpty(c.PresentationStyle));
            f.AppendFormat(" | circles shown={0}", circles);
            player.SendInfo(f.ToString());
            return true;
        }
    }
}

#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
