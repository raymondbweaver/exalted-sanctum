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
    internal class LodArenaCommand : Command
    {
        public LodArenaCommand() : base("lodarena", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as LairOfDraconis;
            if (w == null)
            {
                player.SendError("Not in the Lair of Draconis.");
                return false;
            }
            var e = w.CurrentDragon as Enemy;
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                double s;
                if (word.StartsWith("hp=") && e != null && double.TryParse(word.Substring(3), NumberStyles.Float, CultureInfo.InvariantCulture, out s))
                    Hit(player, time, e, e.HP - (int)(e.MaxHP * s));
                else if (word == "shards")
                {
                    var shards = new[] { "LOD Obsidian Soul Shard", "LOD Crimson Soul Shard", "LOD Viridian Soul Shard" }.Select(w.Type).ToList();
                    foreach (var en in w.Enemies.Values.Where(x => shards.Contains(x.ObjectType)).ToList()) Hit(player, time, en, en.HP);
                }
            }
            if (e == null || e.Owner != w)
            {
                player.SendInfo("LODARENA dragon=-");
                return true;
            }
            object o;
            string phase = e.StateStorage.TryGetValue(LodFight.PhaseKey, out o) ? o as string : "";
            ushort egg = w.Type("LOD Blue Egg");
            var eggs = w.Enemies.Values.Where(x => x.ObjectType == egg).Select(x => string.Format(CultureInfo.InvariantCulture, "{0:0.0}_{1:0.0}", x.X, x.Y)).ToList();
            player.SendInfo(string.Format(CultureInfo.InvariantCulture, "LODARENA dragon={0} phase={1} x={2:0.0} y={3:0.0} size={4} style={5} hp={6}/{7} eggs={8}",
                e.ObjectDesc.ObjectId.Replace(' ', '_'), phase, e.X, e.Y, e.Size, string.IsNullOrEmpty(e.PresentationStyle) ? "-" : e.PresentationStyle, e.HP, e.MaxHP,
                eggs.Count == 0 ? "-" : string.Join(";", eggs)));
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
