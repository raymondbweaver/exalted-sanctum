using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class CrawlingDepthsCommand : Command
    {
        public CrawlingDepthsCommand() : base("crawling", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = new CrawlingDepths();
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, System.StringSplitOptions.RemoveEmptyEntries))
            {
                if (word == "walk") w.Walk = true;
                else if (word.StartsWith("seed=") && int.TryParse(word.Substring(5), out var s)) w.Seed = s;
                else if (word.StartsWith("treasure=") && int.TryParse(word.Substring(9), out var t) && t >= 0 && t <= 2) w.Treasures = t;
                else if (word == "sacs=swapped" || word == "sacs=walk") w.SacsSwapped = word == "sacs=swapped";
            }
            CastleCommand.Go(player, player.Manager.AddWorld(w));
            return true;
        }
    }

    internal class CrawlingDepthsInfoCommand : Command
    {
        public CrawlingDepthsInfoCommand() : base("crawlinginfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as CrawlingDepths;
            if (w == null)
            {
                player.SendError("Not in The Crawling Depths.");
                return false;
            }
            var boss = w.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == CrawlingDepths.Boss);
            var arg = (args ?? "").Trim().Split(' ');
            double pct = 0;
            bool hasPct = arg.Length > 1 && double.TryParse(arg[1], NumberStyles.Float, CultureInfo.InvariantCulture, out pct);
            if (arg[0] == "hit" && boss != null && hasPct)
                boss.Damage(player, time, (int)(boss.MaxHP * pct / 100), true, false, null);
            if (arg[0] == "sac" && hasPct)
                foreach (var s in Arachna.Sacs(w).ToList())
                    s.Damage(player, time, (int)(s.MaxHP * pct / 100) + 1, true, false, null);
            if (arg[0] == "webbed" && arg.Length > 1)
            {
                var named = CrawlingDepths.Sacs.FirstOrDefault(n => n.StartsWith(arg[1] + " ", System.StringComparison.OrdinalIgnoreCase));
                if (named != null) w.Webbed = named;
            }
            if (arg[0] == "gate")
                foreach (var g in w.StaticObjects.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Spider Web Wall").ToList())
                {
                    g.HP = 0;
                    w.LeaveWorld(g);
                }
            if (arg[0] == "egg")
            {
                var egg = w.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Crawling Depths Egg Sac")
                    .OrderBy(e => e.DistSqr(player)).FirstOrDefault();
                if (egg != null)
                {
                    player.SendInfo(string.Format(CultureInfo.InvariantCulture, "CRAWLEGG {0} at={1:0.0},{2:0.0}", egg.PresentationStyle ?? "blue", egg.X, egg.Y));
                    egg.Damage(player, time, egg.HP + 1, true, false, null);
                }
            }

            var b = new StringBuilder("CRAWL");
            b.Append(w.Generated == null ? " layout=walk" : " layout=gen " + w.Generated.Line());
            b.AppendFormat(CultureInfo.InvariantCulture, " arrive={0:0.0},{1:0.0} bossspot={2:0.0},{3:0.0}", w.ArriveX, w.ArriveY, w.BossX, w.BossY);
            b.AppendFormat(" glowingalive={0}", CrawlingDepthsMapGenerator.Glowing.Sum(n => Count(w, n)));
            if (boss == null)
                b.Append(" boss=none");
            else
            {
                var chain = new List<string>();
                for (var s = boss.CurrentState; s != null && s.Parent != null; s = s.Parent) chain.Insert(0, s.Name);
                b.AppendFormat(" boss={0}:{1}/{2}:{3}:inv{4}", string.Join(">", chain), boss.HP, boss.MaxHP,
                    (100.0 * boss.HP / System.Math.Max(1, boss.MaxHP)).ToString("0.0", CultureInfo.InvariantCulture),
                    boss.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0);
                b.AppendFormat(" buffs={0}{1}{2}", boss.HasConditionEffect(ConditionEffects.Speedy) ? "S" : "-",
                    boss.HasConditionEffect(ConditionEffects.Damaging) ? "D" : "-", boss.HasConditionEffect(ConditionEffects.Armored) ? "A" : "-");
                b.AppendFormat(CultureInfo.InvariantCulture, " at={0:0.0},{1:0.0}", boss.X, boss.Y);
            }
            var sacs = Arachna.Sacs(w).ToList();
            b.Append(" sacs=");
            foreach (var name in CrawlingDepths.Sacs)
            {
                var s = sacs.FirstOrDefault(e => e.ObjectDesc.ObjectId == name);
                b.Append(s == null ? '0' : s.HasConditionEffect(ConditionEffects.Invulnerable) ? '2' : '1');
            }
            b.AppendFormat(" webbed={0}", w.Webbed.Substring(0, w.Webbed.IndexOf(' ')));
            b.Append(" sacspots=");
            foreach (var name in CrawlingDepths.Sacs)
            {
                var s = sacs.FirstOrDefault(e => e.ObjectDesc.ObjectId == name);
                b.Append(s == null ? "x;" : string.Format(CultureInfo.InvariantCulture, "{0:+0;-0},{1:+0;-0};", s.X - w.BossX, s.Y - w.BossY));
            }
            b.AppendFormat(" spokes={0} mode={1}", w.Enemies.Values.Count(CrawlingDepths.IsSpoke), w.SpokeMode);
            b.AppendFormat(" eggs={0}", Count(w, "Crawling Depths Egg Sac"));
            b.AppendFormat(" goliaths={0} stalkers={1} creepers={2}", Count(w, "Crawling Goliath Spider"), Count(w, "Crawling Stalker Spider"),
                Count(w, "Crawling Creeper Spider"));
            b.AppendFormat(" gate={0}", w.StaticObjects.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Spider Web Wall"));
            int floor;
            b.AppendFormat(" path={0} floor={1}", Reaches(w, player, out floor, out var rooms) ? 1 : 0, floor);
            if (w.Generated != null) b.AppendFormat(" roomsreached={0}/{1}", rooms, w.Generated.Chain.Count);
            b.AppendFormat(" dead={0}", w.BossDead ? 1 : 0);
            ushort realmPortal;
            w.Manager.GameData.IdToObjectType.TryGetValue("Realm Portal", out realmPortal);
            var portal = w.StaticObjects.Values.Concat<Entity>(w.Enemies.Values).FirstOrDefault(e => e.ObjectType == realmPortal);
            if (portal != null) b.AppendFormat(CultureInfo.InvariantCulture, " portal={0:0.0},{1:0.0}", portal.X, portal.Y);
            player.SendInfo(b.ToString());
            return true;
        }

        private static readonly int[] Steps = { 1, 0, -1, 0, 0, 1, 0, -1 };

        private static bool Reaches(CrawlingDepths w, Player player, out int floor, out int rooms)
        {
            var seen = new HashSet<int>();
            var todo = new Queue<int>();
            int sx = (int)w.ArriveX, sy = (int)w.ArriveY;
            todo.Enqueue(sx << 16 | sy);
            seen.Add(sx << 16 | sy);
            while (todo.Count > 0)
            {
                int k = todo.Dequeue(), x = k >> 16, y = k & 0xffff;
                for (int d = 0; d < 8; d += 2)
                {
                    int nx = x + Steps[d], ny = y + Steps[d + 1];
                    if (nx < 0 || ny < 0 || nx >= w.Map.Width || ny >= w.Map.Height || seen.Contains(nx << 16 | ny)) continue;
                    if (!w.IsPassable(nx, ny, false)) continue;
                    seen.Add(nx << 16 | ny);
                    todo.Enqueue(nx << 16 | ny);
                }
            }
            floor = seen.Count;
            rooms = w.Generated == null ? 0 : w.Generated.Chain.Count(c =>
            {
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (seen.Contains((c.X + dx) << 16 | (c.Y + dy))) return true;
                return false;
            });
            return seen.Contains((int)w.BossX << 16 | (int)w.BossY);
        }

        private static int Count(World w, string name)
        {
            return w.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name);
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
