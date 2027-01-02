using System;
using wServer.realm.entities;
using wServer.realm.terrain;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class MissionCommand : Command
    {
        public MissionCommand() : base("mission", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var w = (args ?? "").Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int a, b, c, d;
            if (w.Length == 5 && w[0] == "add" && int.TryParse(w[1], out a) && int.TryParse(w[2], out b) && int.TryParse(w[3], out c) && int.TryParse(w[4], out d))
            {
                bool moved = player.AddMissionProgress(a, b, c, d);
                player.SendInfo("Mission " + a + "," + b + ": " + (moved ? "counted" : "nothing counted"));
                return true;
            }
            if (w.Length == 2 && w[0] == "clock" && int.TryParse(w[1], out a))
            {
                MissionClock.Offset = a == 0 ? TimeSpan.Zero : MissionClock.Offset + TimeSpan.FromHours(a);
                player.RefreshMissions();
                player.SendInfo("Mission clock: +" + MissionClock.Offset.TotalHours + " h");
                return true;
            }
            if (w.Length == 3 && w[0] == "season" && int.TryParse(w[1], out a) && (w[2] == "on" || w[2] == "off"))
            {
                if (w[2] == "on") MissionClock.Forced.Add(a); else MissionClock.Forced.Remove(a);
                player.RefreshMissions();
                player.SendInfo("Mission season " + a + ": " + w[2]);
                return true;
            }
            if (w.Length == 2 && w[0] == "table" && System.Text.RegularExpressions.Regex.IsMatch(w[1], "^mission_switches(_[a-z0-9_]+)?$", System.Text.RegularExpressions.RegexOptions.None, TimeSpan.FromSeconds(1)))
            {
                var data = player.Manager.GameData.Missions;
                db.Database.MissionSwitchesTable = w[1];
                player.DatabaseStep(db => { MissionSwitches.Read(db, data); return true; }, (read, error) =>
                {
                    player.RefreshMissions();
                    player.SendInfo(error != null ? "The database failed: " + error.Message : "Mission switches: " + w[1]);
                });
                return true;
            }
            WmapTerrain biome;
            if (w.Length >= 3 && w[0] == "kill" && Enum.TryParse(w[1], out biome))
            {
                var e = Entity.Resolve(player.Manager, string.Join(" ", w, 2, w.Length - 2)) as Enemy;
                if (e == null) { player.SendError("No enemy " + string.Join(" ", w, 2, w.Length - 2)); return false; }
                e.Terrain = biome;
                e.Move(player.X + 2, player.Y);
                player.Owner.EnterWorld(e);
                e.Damage(player, time, e.HP + 1000000, true, false, null);
                player.SendInfo("Mission kill: " + e.ObjectDesc.ObjectId + " in " + biome + (e.HP <= 0 ? ", dead" : ", still at " + e.HP + " HP"));
                return true;
            }
            player.SendError("Usage: /mission add season id cond n | clock hours | season id on|off | table name | kill <WmapTerrain> <enemy>");
            return false;
        }
    }
}
#endif
// Last modified by raymond at 11:20 PM EST January 1st, 2027
