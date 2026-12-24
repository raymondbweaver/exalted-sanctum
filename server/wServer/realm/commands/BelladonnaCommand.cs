using System;
using System.Globalization;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class BelladonnaCommand : Command
    {
        public BelladonnaCommand() : base("belladonna", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner as BelladonnaGarden;
            if (w == null)
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new BelladonnaGarden()));
                return true;
            }
            var boss = w.Bella as Enemy;
            foreach (var word in (args ?? "").Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (boss == null || boss.Owner != w) break;
                var kv = word.Split('=');
                double v = kv.Length > 1 && double.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var d) ? d : 0;
                if (kv[0] == "hit") boss.Damage(player, time, (int) v, true, false, null);
                else if (kv[0] == "hp") { boss.HP = Math.Max(1, (int) (boss.MaxHP * v)); boss.UpdateCount++; }
                else if (kv[0] == "kill")
                {
                    boss.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                    boss.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                    boss.Damage(player, time, boss.HP + 100000, true, false, null);
                }
            }
            player.SendInfo(w.Info());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
