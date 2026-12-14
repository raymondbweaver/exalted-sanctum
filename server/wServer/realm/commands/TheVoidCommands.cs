using System.Linq;
using System.Text;
using wServer.logic.behaviors;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class TheVoidCommand : Command
    {
        public TheVoidCommand() : base("void", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new TheVoid()));
            return true;
        }
    }

    internal class TheVoidInfoCommand : Command
    {
        public TheVoidInfoCommand() : base("voidinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var v = player.Owner as TheVoid;
            if (v == null)
            {
                player.SendError("Not in the Void.");
                return false;
            }
            var b = new StringBuilder("VOID");
            b.AppendFormat(" mid={0},{1} shrinks={2} split1={3} split2={4} orbit={5:0.0} down={6}", TheVoid.MidX, TheVoid.MidY, v.Shrinks,
                v.Split1 ? 1 : 0, v.Split2 ? 1 : 0, v.Orbit, v.Fight.Down);
            b.AppendFormat(" entered={0}", v.EnteredWith.Count == 0 ? "-" : string.Join("+", v.EnteredWith).Replace(" ", ""));
            var boss = v.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "LH Void Entity");
            if (boss == null) b.Append(" boss=none");
            else
            {
                var f = VoidEntityFight.Of(boss);
                b.AppendFormat(" boss={0:0.00},{1:0.00} hp={2}/{3} style={4} cond={5}", boss.X, boss.Y, boss.HP, boss.MaxHP,
                    string.IsNullOrEmpty(boss.PresentationStyle) ? "-" : boss.PresentationStyle, Conditions(boss));
                if (f != null) b.AppendFormat(" phase={0} stage={1} pattern={2} ms={3} end={4:0}", f.Phase, f.Stage, f.Pattern, f.Ms, f.EndAngle * 180 / System.Math.PI);
            }
            foreach (var name in new[] { "LH Void Entity N", "LH Void Entity E", "LH Void Entity S", "LH Void Entity W" })
            {
                var c = v.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name);
                if (c != null) b.AppendFormat(" {0}={1:0.0},{2:0.0}:{3}/{4}:{5}", name.Substring(name.Length - 1), c.X, c.Y, c.HP, c.MaxHP, Conditions(c));
            }
            foreach (var name in new[] { "LH Void Fragment", "LH Void Shade", "LH Greater Void Shade", "LH Pent 1", "shtrs The Cursed Crown", "Realm Portal" })
            {
                int n = v.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name)
                    + v.StaticObjects.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name);
                if (n > 0) b.AppendFormat(" {0}={1}", name.Replace(" ", ""), n);
            }
            b.AppendFormat(" g_mid={0} g_vline={1} g_vbank={2} g_hbank={3} g_edge={4}", Ground(v, TheVoid.Mid, TheVoid.Mid), Ground(v, TheVoid.Mid, TheVoid.Mid - 8),
                Ground(v, TheVoid.Mid + 1, TheVoid.Mid - 8), Ground(v, TheVoid.Mid - 8, TheVoid.Mid + 1), Ground(v, TheVoid.Mid + 8, TheVoid.Mid - 15));
            player.SendInfo(b.ToString());
            return true;
        }

        private static string Ground(World w, int x, int y)
        {
            string id;
            return w.Manager.GameData.TileTypeToId.TryGetValue(w.Map[x, y].TileId, out id) ? id.Replace(" ", "") : "?";
        }

        private static string Conditions(Entity e)
        {
            var on = new[] { ConditionEffects.Invincible, ConditionEffects.Invulnerable, ConditionEffects.Armored }.Where(e.HasConditionEffect);
            string s = string.Join("+", on.Select(c => c.ToString()));
            return s.Length == 0 ? "none" : s;
        }
    }

}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
