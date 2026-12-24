using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class MoonlightVillageCommand : Command
    {
        public MoonlightVillageCommand() : base("moonlight", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string at = (args ?? "").Trim();
            if (!at.Contains(";")) at = at.ToLowerInvariant();
            if (!at.Contains(";") && at != "" && at != "dance" && at != "miko" && at != "kaguya" && at != "genji" && at != "end" && at != "fish")
            {
                player.SendError("Usage: /moonlight [dance|miko|kaguya|genji|end|fish|order;phase,phase...]");
                return false;
            }
            CastleCommand.Go(player, player.Manager.AddWorld(new MoonlightVillage(at)));
            return true;
        }
    }

    internal class MoonlightVillageInfoCommand : Command
    {
        public MoonlightVillageInfoCommand() : base("moonlightinfo", 7) { }

        private static readonly string[] Dancers = { "MV Dancer Miko", "MV Drummer Kaguya", "MV Sage Genji" };

        private static readonly string[] Cast =
        {
            "MV Kitsune Umi", "MV Tutorial Lantern", "MV Tutorial Helper", "MV Lantern System", "MV Pattern Helper 1", "MV Pattern Helper 2",
            "MV Pattern Helper 3", "MV Pattern Helper 4", "MV Pattern Helper A", "MV Pattern Helper B", "MV Pattern Helper C", "MV Pattern Helper D", "MV Total Counter",
            "MV Telegraph 1", "MV Arena Boundary", "MV Festival Wisp", "Realm Portal"
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as MoonlightVillage;
            if (w == null)
            {
                player.SendError("Not in a Moonlight Village.");
                return false;
            }
            var b = new StringBuilder("MOONLIGHT");
            b.AppendFormat(" part={0} tutorial={1} street={2} stairs={3} stage={4} dancer={5} order={6} bar={7}:{8}/{9} spirits={10} tier={11}",
                w.TutorialPart, w.TutorialDone ? "done" : "on", w.StreetOpen ? "open" : "shut", w.StairsOpen ? "open" : "shut",
                w.Stage.Replace(' ', '_'), w.Dancer.Replace(' ', '_'), string.Join(",", w.Order).Replace(' ', '_'),
                (w.BarTitle ?? "-").Replace(' ', '_'), w.BarValue, w.BarMax, w.Spirits, w.LootTier);
            b.AppendFormat(" floor={0} gates={1}", w.FloorState, w.Gates());
            foreach (var id in Dancers)
            {
                var e = w.Find(id);
                if (e == null) continue;
                b.AppendFormat(" {0}={1:0.0},{2:0.0}:{3}/{4}{5}", id.Split(' ')[2].ToLowerInvariant(), e.X, e.Y, e.HP, e.MaxHP,
                    e.HasConditionEffect(ConditionEffects.Invulnerable) ? ":guarded" : "");
            }
            foreach (var name in Cast)
            {
                var all = w.Enemies.Values.Cast<Entity>().Concat(w.StaticObjects.Values.Cast<Entity>())
                    .Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList();
                if (all.Count == 0) continue;
                b.AppendFormat(" {0}={1}", name.Replace("MV ", "").Replace(" ", ""), all.Count);
                if (all.Count == 1) b.AppendFormat("@{0:0.0},{1:0.0}", all[0].X, all[0].Y);
            }
            if (w.LanternStyle != "") b.AppendFormat(" lantern={0}", w.LanternStyle);
            if (w.HelperSet != "") b.AppendFormat(" kset={0}", w.HelperSet);
            if (w.SupportKind > 0) b.AppendFormat(" support=p{0}", w.SupportKind);
            if (w.LootOpened != "") b.AppendFormat(" loot={0}", w.LootOpened.Replace(' ', '_'));
            if (w.Fishing.Stage != "")
            {
                var f = w.Fishing;
                b.AppendFormat(" fishing={0}:{1} score={2}/{3} ripples={4} catches={5} splashes={6} misses={7} cleared={8} dry={9} help={10} grade={11}",
                    f.Stage, f.T, f.Score, f.Spawner == null ? 0 : f.Spawner.MaxHP, f.Ripples.Count, f.Catches, f.Splashes, f.Misses, f.Cleared, f.Skipped, f.Helping ? 1 : 0, f.Grade);
            }
            if (w.PhasesDone.Count > 0) b.AppendFormat(" done={0}", string.Join(",", w.PhasesDone).Replace(' ', '_'));
            player.SendInfo(b.ToString());
            return true;
        }
    }

}
#endif
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
