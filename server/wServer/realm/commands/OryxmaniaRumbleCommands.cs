using System;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class OryxmaniaRumbleCommand : Command
    {
        public OryxmaniaRumbleCommand() : base("rumble", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string what = words.Length > 0 ? words[0].ToLowerInvariant() : OryxmaniaRumble.Draw();
            int stage = words.Length > 1 && words[1] == "2" ? 2 : 1;
            if (what == "sanctuary")
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new OryxmaniaSanctuary()));
                return true;
            }
            if (what == "treasure")
            {
                CastleCommand.Go(player, player.Manager.AddWorld(new OryxmaniaTreasureRoom(stage)));
                return true;
            }
            if (what == "key")
                return OryxmaniaRumble.OpenPortal(player, OryxmaniaRumble.Draw() + " Arena Portal", false);
            var arena = OryxmaniaRumble.Arenas.Keys.FirstOrDefault(k => string.Equals(k, what, StringComparison.OrdinalIgnoreCase));
            if (arena == null)
            {
                player.SendError("Usage: /rumble [" + string.Join("|", OryxmaniaRumble.Arenas.Keys.Select(k => k.ToLowerInvariant())) +
                    "] [1|2], /rumble sanctuary, /rumble treasure [1|2], /rumble key");
                return false;
            }
            CastleCommand.Go(player, player.Manager.AddWorld(OryxmaniaRumble.Arenas[arena](stage)));
            return true;
        }
    }

    internal class OryxmaniaRumbleInfoCommand : Command
    {
        public OryxmaniaRumbleInfoCommand() : base("rumbleinfo", 7) { }

        private static readonly string[] Bosses = { "Thessal the Mermaid Goddess", "Puppet Master v2", "Oryx the Mad God 3", "Xolotl the Lightning God",
            "DWD Rad Raver", "CR K.O King" };

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = player.Owner;
            var arena = w as OryxmaniaArenaWorld;
            if (arena == null && !(w is OryxmaniaSanctuary))
            {
                player.SendError("Not in the Oryxmania Rumble.");
                return false;
            }
            var b = new StringBuilder("RUMBLE");
            if (arena != null) b.AppendFormat(" arena={0} stage={1} cleared={2}", arena.Arena, arena.Stage, arena.Cleared ? 1 : 0);
            else b.Append(" arena=Sanctuary stage=3");
            var boss = w.Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && Bosses.Contains(e.ObjectDesc.ObjectId));
            if (boss != null)
                b.AppendFormat(" boss={0}@{1:0.0},{2:0.0} hp={3}/{4} state={5}", boss.ObjectDesc.ObjectId.Replace(" ", ""), boss.X, boss.Y,
                    boss.HP, boss.MaxHP, boss.CurrentState == null ? "-" : boss.CurrentState.Name);
            else b.Append(" boss=none");
            foreach (var e in w.StaticObjects.Values.Concat<Entity>(w.Enemies.Values))
            {
                string id = OryxmaniaRumble.IdOf(e);
                if (id == null || !(id.Contains("Portal") || id.Contains("Appear"))) continue;
                b.AppendFormat(" [{0}@{1:0.0},{2:0.0}]", id.Replace(" ", ""), e.X, e.Y);
            }
            player.SendInfo(b.ToString());
            return true;
        }
    }
}
#endif
// Last modified by raymond at 11:23 AM EST December 11th, 2026
