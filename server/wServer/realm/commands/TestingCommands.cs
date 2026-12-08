using System.Collections.Generic;
using System.Linq;
using System;
using db;
using wServer.realm.entities;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class UnlockClassesCommand : Command
    {
        public UnlockClassesCommand() : base("unlockclasses", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            bool off = args.Trim().ToLower() == "off";
            int accId = player.AccountId;
            var classes = player.Manager.GameData.ObjectsOfClass("Player").Select(kv => kv.Value).ToList();
            player.DatabaseStep(db =>
            {
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = "DELETE FROM unlockedclasses WHERE accId=@id";
                    cmd.Parameters.AddWithValue("@id", accId);
                    cmd.ExecuteNonQuery();
                }
                foreach (var cls in classes)
                {
                    if ((string)cls.Element("Class") != "Player") continue;
                    string id = (string)cls.Attribute("id");
                    using (var cmd = db.CreateQuery())
                    {
                        cmd.CommandText = "INSERT INTO unlockedclasses(accId, class, available) VALUES(@id, @class, @a)";
                        cmd.Parameters.AddWithValue("@id", accId);
                        cmd.Parameters.AddWithValue("@class", id);
                        cmd.Parameters.AddWithValue("@a", !off || id == "Wizard" ? "unrestricted" : "restricted");
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }, (ok, error) =>
            {
                if (error != null) { player.SendError("The classes could not be changed: the database failed."); return; }
                player.SendInfo(off ? "Classes locked again: the normal unlock rule applies." : "Every class is unlocked. Go back to the character screen. /unlockclasses off undoes it.");
            });
            return true;
        }
    }

    internal class GuildFameCommand : Command
    {
        public GuildFameCommand() : base("guildfame", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            args = args.Trim();
            int space = args.LastIndexOf(' ');
            int amount;
            if (space < 1 || !int.TryParse(args.Substring(space + 1), out amount) || amount < 0)
            {
                player.SendHelp("Usage: /guildfame <guild name> <amount>");
                return false;
            }
            string name = args.Substring(0, space).Trim();
            player.DatabaseStep(db =>
            {
                using (var cmd = db.CreateQuery())
                {
                    cmd.CommandText = "UPDATE guilds SET guildFame=@a, totalGuildFame=GREATEST(totalGuildFame, @a) WHERE name=@n";
                    cmd.Parameters.AddWithValue("@a", amount);
                    cmd.Parameters.AddWithValue("@n", name);
                    return cmd.ExecuteNonQuery() >= 1;
                }
            }, (found, error) =>
            {
                if (error != null) player.SendError("The guild fame could not be set: the database failed.");
                else if (!found) player.SendError("No guild called " + name + ".");
                else player.SendInfo(name + " now has " + amount + " guild fame.");
            });
            return true;
        }
    }

}
#endif
// Last modified by raymond at 11:41 AM EST December 8th, 2026
