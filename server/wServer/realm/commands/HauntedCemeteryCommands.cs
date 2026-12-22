using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class HauntedCemeteryCommand : Command
    {
        public HauntedCemeteryCommand() : base("cemetery", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            CastleCommand.Go(player, player.Manager.AddWorld(new HauntedCemetery()));
            return true;
        }
    }

    internal class HauntedCemeteryInfoCommand : Command
    {
        public HauntedCemeteryInfoCommand() : base("cemeteryinfo", 7) { }

        private static readonly string[] Watched =
        {
            "Haunted Cemetery Boss Bride", "Haunted Cemetery Boss Bride Statue Right", "Haunted Cemetery Boss Bride Statue Left",
            "Haunted Cemetery Boss Pumpkin", "Haunted Cemetery Boss Pumpkin Minion", "Haunted Cemetery Boss Troll",
            "Haunted Cemetery Boss Troll Minion Spawn", "Haunted Cemetery Boss Troll Minion", "Haunted Cemetery Boss Caretaker",
            "Haunted Cemetery Boss Caretaker Point", "Haunted Cemetery Boss Caretaker Soul Spiral", HauntedCemetery.Skuld,
            "Haunted Cemetery Boss Skuld Large Zombie", "Haunted Cemetery Boss Skuld Zombie", "Haunted Cemetery Boss Skuld Large Skull",
            "Haunted Cemetery Gates Teleporter", "Haunted Cemetery Graves Teleporter", "Realm Portal"
        };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var c = player.Owner as HauntedCemetery;
            if (c == null)
            {
                player.SendError("Not in a Haunted Cemetery.");
                return false;
            }
            var b = new StringBuilder("CEMETERY");
            b.AppendFormat(" stage={0} wave={1} wavems={2} mausoleum={3} skuld={4} boss={5}", c.Stage == null ? "-" : c.Stage.Name, c.Wave, c.WaveMs,
                c.InMausoleum ? 1 : 0, c.SkuldDone ? "done" : c.SkuldEntity == null ? "none" : "alive", c.Boss == null ? "-" : c.Boss.Short);
            int enemies = c.Enemies.Values.Count(e => e.ObjectDesc != null && e.ObjectDesc.Enemy && !Watched.Contains(e.ObjectDesc.ObjectId));
            b.AppendFormat(" others={0}", enemies);
            var all = c.StaticObjects.Values.Concat<Entity>(c.Enemies.Values).Where(e => e.ObjectDesc != null).ToList();
            foreach (var name in Watched)
            {
                var these = all.Where(e => e.ObjectDesc.ObjectId == name).ToList();
                if (these.Count == 0) continue;
                b.AppendFormat(" {0}={1}", name.Replace("Haunted Cemetery ", "").Replace(" ", ""), these.Count);
                var one = these[0];
                b.AppendFormat("@{0:0.0},{1:0.0}", one.X, one.Y);
                var enemy = one as Enemy;
                if (enemy != null && these.Count == 1)
                    b.AppendFormat(":{0}/{1}:{2}", enemy.HP, enemy.MaxHP, enemy.CurrentState == null ? "-" : enemy.CurrentState.Name);
            }
            player.SendInfo(b.ToString());
            return true;
        }
    }

    internal class HauntedCemeteryBossCommand : Command
    {
        public HauntedCemeteryBossCommand() : base("cemeteryboss", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var c = player.Owner as HauntedCemetery;
            if (c == null)
            {
                player.SendError("Not in a Haunted Cemetery.");
                return false;
            }
            string name = (args ?? "").Trim().ToLowerInvariant();
            if (name == "odds")
            {
                var random = wServer.logic.Behavior.Random;
                var b = new StringBuilder("CEMETERYODDS");
                foreach (var arena in new[] { HauntedCemetery.Gates, HauntedCemetery.Graves })
                {
                    var counts = arena.Bosses.ToDictionary(x => x.Short, x => 0);
                    for (int i = 0; i < 2000; i++) counts[HauntedCemetery.Draw(arena, random).Short]++;
                    foreach (var kv in counts) b.AppendFormat(" {0}={1}", kv.Key, kv.Value);
                }
                player.SendInfo(b.ToString());
                return true;
            }
            HauntedCemetery.Arena stage;
            var boss = HauntedCemetery.FindBoss(name, out stage);
            if (boss == null)
            {
                player.SendError("Usage: /cemeteryboss bride|troll|pumpkin|caretaker|odds");
                return false;
            }
            c.Force(stage, boss);
            player.SendInfo("CEMETERYBOSS the " + stage.Name + " will draw " + boss.Short);
            return true;
        }
    }
}
#endif
// Last modified by raymond at 3:30 PM EST December 21st, 2026
