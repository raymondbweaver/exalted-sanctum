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
    internal class CnidarianReefCommand : Command
    {
        public CnidarianReefCommand() : base("reef", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new CnidarianReef()));
            return true;
        }
    }

    internal class CnidarianReefInfoCommand : Command
    {
        public CnidarianReefInfoCommand() : base("reefinfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var reef = player.Owner as CnidarianReef;
            if (reef == null)
            {
                player.SendError("Not in a Cnidarian Reef.");
                return false;
            }
            var boss = reef.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Reef.Boss);
            var arg = (args ?? "").Trim().Split(' ');
            double pct;
            if (arg[0] == "hit" && boss != null && arg.Length > 1 && double.TryParse(arg[1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out pct))
                boss.Damage(player, time, (int)(boss.MaxHP * pct / 100), true, false, null);
            if (arg[0] == "golds")
                foreach (var g in reef.Enemies.Values.Where(Reef.IsGold).ToList())
                    g.Damage(player, time, g.HP, true, false, null);

            var b = new StringBuilder("REEF");
            if (boss == null)
                b.Append(" boss=none");
            else
            {
                var chain = new List<string>();
                for (var s = boss.CurrentState; s != null && s.Parent != null; s = s.Parent) chain.Insert(0, s.Name);
                b.AppendFormat(" boss={0}:{1}/{2}:{3}:inv{4}", string.Join(">", chain), boss.HP, boss.MaxHP,
                    (100.0 * boss.HP / System.Math.Max(1, boss.MaxHP)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                    boss.HasConditionEffect(ConditionEffects.Invulnerable) ? 1 : 0);
                b.AppendFormat(" at={0:0.0},{1:0.0}", boss.X, boss.Y);
            }
            b.AppendFormat(" hold={0}", reef.MinionState);
            foreach (var name in Reef.Colours.Concat(new[] { Reef.Gold }))
            {
                var all = reef.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == name).ToList();
                b.AppendFormat(" {0}={1}/{2}", name.Split(' ')[1].ToLowerInvariant(), all.Count,
                    all.Count(e => e.HasConditionEffect(ConditionEffects.Invulnerable)));
            }
            b.AppendFormat(" lasers={0}", reef.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Reef.Lasers));
            b.AppendFormat(" vents={0} breath={1} dead={2} walls={3}", reef.Vents, player.OxygenBar, reef.BossDead ? 1 : 0,
                Walls(reef));
            ushort realmPortal;
            reef.Manager.GameData.IdToObjectType.TryGetValue("Realm Portal", out realmPortal);
            var portal = reef.StaticObjects.Values.Concat<Entity>(reef.Enemies.Values).FirstOrDefault(e => e.ObjectType == realmPortal);
            if (portal != null) b.AppendFormat(" portal={0:0.0},{1:0.0}", portal.X, portal.Y);
            player.SendInfo(b.ToString());
            return true;
        }

        private static int Walls(World w)
        {
            ushort wall;
            if (!w.Manager.GameData.IdToObjectType.TryGetValue("CR Wall", out wall)) return -1;
            int n = 0;
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                    if (w.Map[x, y].ObjType == wall) n++;
            return n;
        }
    }
}
#endif
// Last modified by raymond at 1:10 AM EST December 14th, 2026
