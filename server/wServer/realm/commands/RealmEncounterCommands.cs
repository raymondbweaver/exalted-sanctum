using System;
using System.Linq;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class BiomeScoreCommand : Command
    {
        public BiomeScoreCommand() : base("biomescore", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            var words = (args ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList();
            bool sure = words.Count > 0 && words[words.Count - 1].Equals("sure", StringComparison.OrdinalIgnoreCase);
            if (sure) words.RemoveAt(words.Count - 1);
            int points = 0;
            bool add = words.Count > 1 && int.TryParse(words[words.Count - 1], out points);
            if (add) words.RemoveAt(words.Count - 1);
            if (words.Count == 0)
            {
                foreach (WmapTerrain t in Enum.GetValues(typeof(WmapTerrain)))
                    if (t >= WmapTerrain.RealmHauntedHallows)
                        player.SendInfo(oryx.RecipeLine(t));
                return true;
            }
            WmapTerrain biome;
            if (!Enum.TryParse("Realm" + string.Concat(words), true, out biome))
            {
                player.SendError("Usage: /biomescore [Biome Name [points [sure]]], e.g. /biomescore Dead Church 2000");
                return false;
            }
            if (!add)
            {
                player.SendInfo(oryx.RecipeLine(biome));
                return true;
            }
            string came = oryx.AddBiomeScore(biome, points, sure);
            player.SendInfo(string.Format("{0}: {1} (mark {2}): {3}", biome.ToString().Substring(5), oryx.BiomeScore(biome), Oryx.MarkOf(biome),
                came ?? "nothing (no step passed)"));
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
