using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class RealmDecorCommand : Command
    {
        public RealmDecorCommand() : base("realmdecor", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var t = RealmMap.TallyOf(player.Owner);
            if (t == null)
            {
                player.SendError("Only in a Realm opened from realm.jm.");
                return false;
            }
            var names = player.Manager.GameData.ObjectTypeToId;
            string only = (args ?? "").Trim();
            if (only.Length > 0)
            {
                int bi = System.Array.FindIndex(t.Biomes, n => string.Equals(n, only, System.StringComparison.OrdinalIgnoreCase));
                if (bi < 0)
                {
                    player.SendError("No biome called " + only + ": " + string.Join(", ", t.Biomes));
                    return false;
                }
                player.SendInfo(string.Format("Realm decor {0}: {1} tiles, {2} strewn", t.Biomes[bi], t.Tiles[bi], t.Strewn[bi].Values.Sum()));
                foreach (var kv in t.Strewn[bi].OrderByDescending(kv => kv.Value))
                    player.SendInfo(string.Format("  {0} {1} ({2:0.00} per 100)", names[kv.Key], kv.Value, 100.0 * kv.Value / t.Tiles[bi]));
                return true;
            }
            player.SendInfo(string.Format("Realm decor seed {0}: {1} strewn", t.Seed, t.Strewn.Sum(s => s.Values.Sum())));
            for (int i = 0; i < t.Biomes.Length; i++)
            {
                if (t.Tiles[i] == 0) continue;
                var kinds = RealmMap.KindNames.ToDictionary(k => k, k => 0);
                foreach (var kv in t.Strewn[i]) kinds[RealmMap.KindOf(names[kv.Key])] += kv.Value;
                int all = kinds.Values.Sum();
                player.SendInfo(string.Format("Realm decor {0}: {1} tiles, {2} strewn, {3}", t.Biomes[i], t.Tiles[i], all,
                    string.Join(", ", RealmMap.KindNames.Select(k => k + " " + kinds[k]))));
            }
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
