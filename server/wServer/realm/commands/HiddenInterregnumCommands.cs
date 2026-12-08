using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class HiddenInterregnumCommand : Command
    {
        public HiddenInterregnumCommand() : base("interregnum", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new HiddenInterregnum()));
            return true;
        }
    }

    internal class HiddenInterregnumInfoCommand : Command
    {
        public HiddenInterregnumInfoCommand() : base("interregnuminfo", 7) { }

        private static readonly string[] Cast =
        {
            "INT Merc D", "INT Merc A", "INT Merc B", "INT Merc C", "MOTMG Wanderer Boss Hard", "INT Merc Spawner A", "INT Merc Spawner B",
            "INT Merc Spawner C", "INT Merc Spawner D", "INT Finale Portal Outer", "INT Lightning Beam 2", "INT Lightning Beam Strike 2",
            "INT Left Anchor", "INT Right Anchor", "Motmg Wanderer Portal", "Motmg Wanderer Shadow Portal", "Motmg Wanderer Shadow",
            "Motmg Wanderer Sword", "Motmg Finale Wanderer Portal 1", "Motmg Finale Wanderer Portal 2", "Motmg Finale Wanderer Portal 3",
            "Motmg Finale Wanderer Portal 4"
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as HiddenInterregnum;
            if (w == null)
            {
                player.SendError("Not in a Hidden Interregnum.");
                return false;
            }
            var b = new StringBuilder("INTERREGNUM");
            b.AppendFormat(" stage={0} centre={1},{2} izelDown={3} nefretDown={4} finaleDown={5}", w.Fight, HiddenInterregnum.CentreX,
                HiddenInterregnum.CentreY, w.IzelDown ? 1 : 0, w.NefretDown ? 1 : 0, w.FinaleDown.Count);
            foreach (var name in Cast)
            {
                var all = w.Enemies.Values.Concat<Entity>(w.StaticObjects.Values).Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList();
                if (all.Count == 0) continue;
                b.AppendFormat(" {0}={1}", name.Replace(" ", ""), all.Count);
                var one = all[0] as Enemy;
                if (all.Count == 1 && one != null && (name.StartsWith("INT Merc") || name.StartsWith("MOTMG")))
                {
                    b.AppendFormat("@{0:0.0},{1:0.0}:{2}:{3}/{4}:{5}", one.X - HiddenInterregnum.CentreX, one.Y - HiddenInterregnum.CentreY,
                        one.CurrentState == null ? "-" : one.CurrentState.Name, one.HP, one.MaxHP,
                        one.HasConditionEffect(ConditionEffects.Invulnerable) ? "inv" : one.HasConditionEffect(ConditionEffects.Armored) ? "arm" : "open");
                }
            }
            var portal = w.StaticObjects.Values.Concat<Entity>(w.Enemies.Values).FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == "Realm Portal");
            if (portal != null) b.AppendFormat(" portal={0:0.0},{1:0.0}", portal.X - HiddenInterregnum.CentreX, portal.Y - HiddenInterregnum.CentreY);
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
