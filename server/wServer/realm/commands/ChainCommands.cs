using System.Globalization;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class ChainCutCommand : Command
    {
        private static readonly string[] Keys = { KswSerpentChain.LeaderKey, IcPollyChain.AheadKey };

        public ChainCutCommand() : base("chaincut", 7) { }

        private static Entity Link(Entity e, out string key)
        {
            foreach (var k in Keys)
            {
                if (e.StateStorage.ContainsKey(k + "Chain"))
                {
                    key = k;
                    return ChainLink.Ahead(e, k);
                }
            }
            key = null;
            return null;
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner;
            if (w == null) return false;
            args = args ?? "";
            if (args.StartsWith("check="))
            {
                var ids = args.Substring(6).Split(',');
                int b, a;
                if (ids.Length != 2 || !int.TryParse(ids[0], out b) || !int.TryParse(ids[1], out a)) return false;
                Enemy eb, ea;
                w.Enemies.TryGetValue(b, out eb);
                w.Enemies.TryGetValue(a, out ea);
                if (eb == null || ea == null)
                {
                    player.SendInfo("CHAINGAP d=-1 link=-1");
                    return true;
                }
                string k;
                var now = Link(eb, out k);
                player.SendInfo("CHAINGAP d=" + eb.Dist(ea).ToString("0.00", CultureInfo.InvariantCulture) + " link=" + (now?.Id ?? -1));
                return true;
            }
            var pieces = w.Enemies.Values.Where(e => e.Owner == w && e.Dist(player) <= 20).ToList();
            foreach (var p in pieces.OrderBy(e => e.Dist(player)))
            {
                string key;
                var ahead = Link(p, out key);
                string k2;
                if (ahead == null || Link(ahead, out k2) == null) continue;
                var behind = pieces.FirstOrDefault(e => { string k3; return Link(e, out k3) == p; });
                if (behind == null) continue;
                object g;
                double gap = behind.StateStorage.TryGetValue(IcPollyChain.AheadKey + "Gap", out g) ? (double)g : KswSerpentChain.Spacing;
                p.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                p.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                p.Damage(player, time, p.HP + 100000, true, false, null);
                player.SendInfo("CHAINCUT dead=" + p.Id + " ahead=" + ahead.Id + " behind=" + behind.Id + " gap=" + gap.ToString("0.00", CultureInfo.InvariantCulture));
                return true;
            }
            player.SendInfo("CHAINCUT none");
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
