using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using db;
using wServer.realm.entities;
using wServer.realm.setpieces;
using System.Linq;

namespace wServer.realm.commands
{
    internal class SpawnCommand : Command
    {
        public SpawnCommand() : base("spawn", 7) { }

        internal static string Refusal(Player player)
        {
            if (player.Owner is worlds.Nexus) return "You cannot spawn in the Nexus.";
            if (player.Owner is worlds.Market) return "You cannot spawn in the Grand Bazaar.";
            return null;
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int index = args.IndexOf(' ');
            int num;
            string name = args;

            if (args.IndexOf(' ') > 0 && int.TryParse(args.Substring(0, args.IndexOf(' ')), out num))
                name = args.Substring(index + 1);
            else
                num = 1;

            num = Math.Min(num, 20);

            ushort objType;
            if (!player.Manager.GameData.IdToObjectType.TryGetValue(name, out objType)
                || !player.Manager.GameData.ObjectDescs.ContainsKey(objType) && !player.Manager.GameData.Portals.ContainsKey(objType))
            {
                player.SendError("Unknown entity!");
                return false;
            }
            string refused = Refusal(player);
            if (refused != null)
            {
                player.SendError(refused);
                return false;
            }

            for (var i = num - 1; i >= 0; i--)
            {
                ObjectDesc desc;
                Entity entity = player.Manager.GameData.ObjectDescs.TryGetValue(objType, out desc) && desc.Class == "Summon"
                    ? new Creep(player, objType, 20000, false) : Entity.Resolve(player.Manager, objType);
                entity.Move(player.X, player.Y);
                var enemy = entity as Enemy;
                if (enemy != null && player.Owner is worlds.GameWorld) enemy.Terrain = player.Owner.Map[(int) player.X, (int) player.Y].Terrain;
                player.Owner.EnterWorld(entity);
            }
            if (num > 1)
                if (!args.ToLower().EndsWith('s'))
                    player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.Substring(index + 1).ToLower() + "s"));
                else
                    player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.Substring(index + 1).ToLower() + "'"));
            else
                player.SendInfo("Sucessfully spawned " + num + " : " + CultureInfo.CurrentCulture.TextInfo.ToTitleCase(args.ToLower()));
            return true;
        }
    }
#if EXALTEDSANCTUM_TEST
    internal class CleanseCommand : Command
    {
        public CleanseCommand() : base("cleanse", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            float range;
            if (!float.TryParse(args, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out range)) range = 10f;
            player.CleansePlayersInRange(range);
            return true;
        }
    }
#endif

    internal class ToggleEffCommand : Command
    {
        public ToggleEffCommand() : base("eff", 0) { }
        public override bool LogsText { get { return true; } }

        private static IEnumerable<string> ConditionLines()
        {
            var line = new StringBuilder("Conditions: ");
            foreach (string name in Enum.GetNames(typeof(ConditionEffectIndex)).Where(n => n != "Nothing"))
            {
                if (line.Length > 150) { yield return line.ToString().TrimEnd(',', ' '); line.Clear(); }
                line.Append(name).Append(", ");
            }
            yield return line.ToString().TrimEnd(',', ' ');
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string who = null;
            int space = (args ?? "").Trim().IndexOf(' ');
            if (space > 0) { who = args.Trim().Substring(space + 1).Trim(); args = args.Trim().Substring(0, space); }
            ConditionEffectIndex effect;
            if (!ConditionEffect.TryParse(args, out effect))
            {
                player.SendHelp(string.IsNullOrWhiteSpace(args) ? "Usage: /eff <condition>: puts the condition on you, or takes it off again." : "No condition named " + args + ".");
                foreach (string line in ConditionLines()) player.SendHelp(line);
                return false;
            }
            if (who != null)
            {
                if (player.Client.Account.Rank < 7) { player.SendError("Only an admin may put a condition on another player"); return false; }
                var target = player.Owner.GetUniqueNamedPlayer(who);
                if (target == null) { player.SendError("Unable to find player: " + who); return false; }
                player = target;
            }
            player.ForceConditions = true;
            try {
            if ((player.ConditionEffects & ConditionEffect.Flag(effect)) != 0)
            {
                player.ApplyConditionEffect(new ConditionEffect
                {
                    Effect = effect,
                    DurationMS = 0
                });
                player.SendInfo("Sucessfully removed effect : " + args);
            }
            else
            {
                player.ApplyConditionEffect(new ConditionEffect
                {
                    Effect = effect,
                    DurationMS = -1
                });
                player.SendInfo("Sucessfully added effect : " + args);
            }
            } finally { player.ForceConditions = false; }
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class EnemyEffCommand : Command
    {
        public EnemyEffCommand() : base("enemyeff", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var parts = (args ?? "").Trim().Split(' ');
            float seconds = 10;
            string name = args.Trim();
            if (parts.Length > 1 && float.TryParse(parts[parts.Length - 1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds))
                name = string.Join(" ", parts.Take(parts.Length - 1));
            else
                seconds = 10;
            ConditionEffectIndex effect;
            if (!ConditionEffect.TryParse(name, out effect))
            {
                player.SendError("Unknown condition: " + name);
                return false;
            }
            int count = 0;
            foreach (var enemy in player.Owner.Enemies.Values.Where(e => e.Dist(player) <= 10).ToArray())
            {
                if (enemy.ImmuneTo(effect)) continue;
                enemy.ApplyConditionEffect(new ConditionEffect { Effect = effect, DurationMS = (int)(seconds * 1000) });
                count++;
            }
            player.SendInfo(effect + " for " + seconds + " s on " + count + " enemies");
            return true;
        }
    }
#endif

    internal class SetpieceCommand : Command
    {
        public SetpieceCommand() : base("setpiece", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var type = typeof(ISetPiece).Assembly.GetType("wServer.realm.setpieces." + args.Trim(), false, true);
            if (type == null || type.IsAbstract || !typeof(ISetPiece).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null)
            {
                player.SendHelp("Usage: /setpiece <the setpiece's class name>");
                return false;
            }
            var piece = (ISetPiece) Activator.CreateInstance(type);
            piece.RenderSetPiece(player.Owner, new IntPoint((int) player.X + 1, (int) player.Y + 1));
            return true;
        }
    }

    internal class DespawnAll : Command
    {
        public DespawnAll() : base("despawnAll", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int count = 0;
            foreach (var i in player.Owner.Enemies.Values.Where(_ => _.ObjectDesc?.ObjectId?.ContainsIgnoreCase(args) == true))
            {
                player.Owner.LeaveWorld(i);
                count++;
            }
            player.SendInfo(string.Format("{0} of object '{1}' despawned!", count, args));
            return true;
        }
    }

    internal class KillAllCommand : Command
    {
        public KillAllCommand() : base("killAll", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int count = 0;
            double radius = double.MaxValue;
            int r;
            if (args != null && args.StartsWith('~') && args.IndexOf(' ') > 1 && int.TryParse(args.Substring(1, args.IndexOf(' ') - 1), out r))
            {
                radius = r;
                args = args.Substring(args.IndexOf(' ') + 1);
            }
            bool exact = args != null && args.StartsWith('=');
            string name = exact ? args.Substring(1) : args;
            bool all = string.IsNullOrEmpty(name);
            var skipped = new System.Collections.Generic.List<string>();
            foreach (var i in player.Owner.Enemies.Values.Where(_ => _.ObjectDesc?.ObjectId != null && _.Dist(player) <= radius && (!all || _.ObjectDesc.Enemy) &&
                (exact ? _.ObjectDesc.ObjectId.Equals(name, StringComparison.OrdinalIgnoreCase) : _.ObjectDesc.ObjectId.ContainsIgnoreCase(name))).ToList())
            {
                if (i.AdminKill(player, time) == 0 && i.Owner != null && !i.ObjectDesc.Invincible && i.ObjectDesc.MaxHP > 0)
                    skipped.Add(i.ObjectDesc.ObjectId + " " + i.Id + (i.Owner == player.Owner ? "" : " (another world)"));
                count++;
            }
            if (skipped.Count > 0)
                log4net.LogManager.GetLogger(typeof(KillAllCommand)).Warn("/killAll " + args + " by " + player.Name + " in " + player.Owner.Name + ": not killed, still in the world: " + string.Join(", ", skipped));
            player.SendInfo(string.Format("{0} of enemy '{1}' killed!", count, args) + (skipped.Count > 0 ? " Not killed: " + string.Join(", ", skipped) : ""));
            return true;
        }
    }

    internal class GetQuestCommand : Command
    {
        public GetQuestCommand() : base("getQuest", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.Quest == null)
            {
                player.SendError("Player does not have a quest!");
                return false;
            }
            player.SendInfo("Quest location: (" + player.Quest.X + ", " + player.Quest.Y + ")");
            return true;
        }
    }

    internal class VanishCommand : Command
    {
        public VanishCommand() : base("vanish", 6)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!player.isNotVisible)
            {
                player.isNotVisible = true;
                player.Owner.PlayersCollision.Remove(player);
                player.SendInfo("You're now hidden from all players!");
                return true;
            }
            player.isNotVisible = false;
            player.Owner.PlayersCollision.Insert(player);
            player.Owner.PlayersVersion++;

            player.SendInfo("You're now visible to all players!");
            return true;
        }
    }
    
    
    class GodCommand : Command
    {
        public GodCommand() : base("god", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.HasConditionEffect(ConditionEffects.Invincible))
            {
                player.ApplyConditionEffect(new ConditionEffect()
                {
                    Effect = ConditionEffectIndex.Invincible,
                    DurationMS = 0,
                });
            	player.SendInfo("Godmode is now disabled");
                return false;
            }
            else
            {
                player.ApplyConditionEffect(new ConditionEffect()
                {
                    Effect = ConditionEffectIndex.Invincible,
                    DurationMS = -1
                });
                player.SendInfo("Godmode is now enabled");
            }
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class SummonHpCommand : Command
    {
        public SummonHpCommand() : base("summonhp", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            int hp;
            if (!int.TryParse((args ?? "").Trim(), out hp) || hp < 1)
            {
                player.SendError("Usage: /summonhp <hp>");
                return false;
            }
            player.SendInfo(player.SetSummonHealth(hp) + " summons set to " + hp + " HP");
            return true;
        }
    }
#endif

#if EXALTEDSANCTUM_TEST
    internal class PstatCommand : Command
    {
        public PstatCommand() : base("pstat", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var data = args.Split(' ');
            if (data.Length != 3)
            {
                player.SendError("Usage: /pstat <player name> <stat> <num>");
                return false;
            }

            int num;
            if (!int.TryParse(data[2], out num) && data[1] != "tag")
            {
                player.SendError("Usage: /pstat <player name> <stat> <num>");
                return false;
            }
            string stat = data[1];
            var recipient = player.Manager.FindPlayer(data[0]);
            if (recipient != null)
            {
                if (stat != "tag" && stat != "gold" && stat != "fame")
                {
                    player.SendError("Currently avaiable: tag, gold, fame");
                    return false;
                }
                var acc = recipient.Client.Account;
                player.DatabaseStep(db =>
                {
                    switch (stat)
                    {
                        case "tag": db.UpdateTag(acc, data[2]); break;
                        case "gold": db.UpdateCredit(acc, num); break;
                        default: db.UpdateFame(acc, num); break;
                    }
                    return true;
                }, (ok, error) =>
                {
                    if (error != null) { player.SendError("The change failed: the database failed."); return; }
                    recipient.UpdateCount++;
                    recipient.SendInfo(player.Name + " changed your " + stat + " to: " + data[2]);
                    player.SendInfo("Success!");
                });
                return true;
            }
            player.SendError("Unable to find player: " + data[0]);
            return false;
        }
    }
#endif

    internal class RealmEventCommand : Command
    {
        public RealmEventCommand() : base("realmevent", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string noGround;
            string where = oryx.SpawnRandomEvent(string.IsNullOrWhiteSpace(args) ? null : args.Trim(), out noGround);
            if (where == null)
            {
                player.SendError(noGround != null ? "No Encounter came: " + noGround + "." :
                    "No Encounter came (an unknown name, one of its kind alive, or its limit reached).");
                return false;
            }
            player.SendInfo("Event spawned: " + where);
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class BiomesCommand : Command
    {
        public BiomesCommand() : base("biomes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as worlds.GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            foreach (string line in oryx.Densities(args.Trim() == "who")) player.SendInfo(line);
            return true;
        }
    }
#endif
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
