using System.Globalization;
using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class WetlandsBossCommand : Command
    {
        public WetlandsBossCommand() : base("wetlandsboss", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner;
            if (w == null) return false;
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("WBOSS");
            foreach (var kv in new[] { new[] { "heart", "SulfW Boss" }, new[] { "ent", "SulfW Warped Ent" }, new[] { "fruit", "SulfwGoldFruit" } })
            {
                var e = w.Enemies.Values.FirstOrDefault(x => x.ObjectDesc != null && x.ObjectDesc.ObjectId == kv[1]);
                if (e == null) { b.Append(' ').Append(kv[0]).Append("=none"); continue; }
                string fight = kv[0] == "heart" ? HeartOfTheWetlands.Describe(e) : kv[0] == "ent" ? WarpedEntFight.Describe(e) : "-";
                b.AppendFormat(c, " {0}={1}/{2} at={3:0.0},{4:0.0} inv={5}{6}{7}{8} [{9}]", kv[0], e.HP, e.MaxHP, e.X, e.Y,
                    e.HasConditionEffect(ConditionEffects.Invincible) ? "I" : "", e.HasConditionEffect(ConditionEffects.Invulnerable) ? "U" : "",
                    e.HasConditionEffect(ConditionEffects.Armored) ? "A" : "", "", fight.Replace(' ', ';'));
            }
            b.Append(" cowardice=").Append(w.StaticObjects.Values.Count(o => (o as Portal)?.Descriptor.ObjectId == "Portal of Cowardice"));
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:31 PM EST December 19th, 2026
