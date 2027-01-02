using System.Linq;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.realm.commands
{
    internal class CloseRealmCommand : ConsoleCommand
    {
        public CloseRealmCommand() : base("closerealm", 7) { }
        public override string Usage { get { return "<realm> [seconds]"; } }
        public override string About { get { return "Oryx closes that Realm; its players go to his castle after the countdown"; } }
        public override string Confirmation(string args) { return CommandName; }
        public override bool OneServer { get { return true; } }

        protected override bool Run(CommandCaller by, RealmTime time, string args)
        {
            args = (args ?? "").Trim();
            var realm = by.World as GameWorld;
            if (by.World == null)
            {
                var words = args.Split(new[] { ' ' }, 2);
                realm = by.Manager.Monitor.OpenRealms().FirstOrDefault(w => w.Name.Equals(words[0], System.StringComparison.OrdinalIgnoreCase)) as GameWorld;
                if (realm == null) { by.SendError("No open Realm is named " + words[0] + " (/realms lists them)."); return false; }
                args = words.Length > 1 ? words[1] : "";
            }
            var oryx = realm?.Overseer;
            if (oryx == null)
            {
                by.SendError("Only in a Realm.");
                return false;
            }
            int seconds = Oryx.CloseCountdownMs / 1000;
            if (!string.IsNullOrWhiteSpace(args) && (!int.TryParse(args.Trim(), out seconds) || seconds < 0 || seconds > 3600))
            {
                by.SendError("Usage: /closerealm [seconds until the castle, 0 to 3600]");
                return false;
            }
            if (!oryx.Close(seconds * 1000))
            {
                by.SendError("This realm is already closed.");
                return false;
            }
            by.SendInfo("Realm closed: the castle in " + seconds + " s.");
            return true;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class KillHeroesCommand : Command
    {
        public KillHeroesCommand() : base("killheroes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (!(player.Owner is GameWorld) || ((GameWorld)player.Owner).Overseer == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            int killed = 0;
            for (int round = 0; round < 5; round++)
            {
                int before = killed;
                foreach (var e in new System.Collections.Generic.List<Enemy>(player.Owner.Enemies.Values))
                    if (Oryx.IsHeroOfOryx(e.ObjectDesc) && e.AdminKill(player, time) > 0) killed++;
                if (killed == before) break;
            }
            var left = new System.Collections.Generic.List<string>();
            foreach (var e in player.Owner.Enemies.Values)
                if (Oryx.IsHeroOfOryx(e.ObjectDesc) && e.HP > 0)
                    left.Add(string.Format("{0} at {1:0},{2:0}", e.ObjectDesc.ObjectId, e.X, e.Y));
            player.SendInfo(killed + " Heroes of Oryx killed." + (left.Count > 0 ? " Still alive: " + string.Join(", ", left) : ""));
            return true;
        }
    }
#endif

#if EXALTEDSANCTUM_TEST
    internal class RealmHeroesCommand : Command
    {
        public RealmHeroesCommand() : base("realmheroes", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            var heroes = new System.Collections.Generic.List<Enemy>();
            foreach (var kv in player.Owner.Enemies)
                if (Oryx.IsHeroOfOryx(kv.Value.ObjectDesc) && kv.Value.HP > 0) heroes.Add(kv.Value);
            heroes.Sort((x, y) => x.Dist(player).CompareTo(y.Dist(player)));
            var lines = new System.Collections.Generic.List<string>();
            foreach (var e in heroes)
            {
                if (lines.Count == 40) break;
                bool shut = e.HasConditionEffect(ConditionEffects.Invulnerable) || e.HasConditionEffect(ConditionEffects.Invincible) || e.CannotBeHurt;
                lines.Add(string.Format("{0} at {1:0},{2:0} {3}/{4}{5}", e.ObjectDesc.ObjectId, e.X, e.Y, e.HP, e.MaxHP, shut ? " (cannot be hurt now)" : ""));
            }
            player.SendInfo(string.Format("realmheroes: {0} alive, score {1}/{2}: {3}", heroes.Count, oryx.Score, Oryx.ScoreGoal, string.Join("; ", lines)));
            return true;
        }
    }
#endif

#if EXALTEDSANCTUM_TEST
    internal class RealmTauntCommand : Command
    {
        public RealmTauntCommand() : base("realmtaunt", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            string kind = string.IsNullOrWhiteSpace(args) ? null : args.Trim();
            string said = oryx.HandleAnnouncements(kind);
            player.SendInfo("realmtaunt: " + (said ?? (kind != null ? "nothing (none of " + kind + " stands, or it has no such line)" : "nothing (the kind drawn has none standing)")));
            return true;
        }
    }
#endif

#if EXALTEDSANCTUM_TEST
    internal class RealmScoreCommand : Command
    {
        public RealmScoreCommand() : base("realmscore", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            int points;
            if (!string.IsNullOrWhiteSpace(args))
            {
                if (!int.TryParse(args.Trim(), out points))
                {
                    player.SendError("Usage: /realmscore [points]");
                    return false;
                }
                oryx.SetScore(points);
            }
            int left = oryx.SecondsToCastle;
            player.SendInfo(string.Format("Realm Score {0}/{1}, {2} Heroes of Oryx left, {3}", oryx.Score, Oryx.ScoreGoal, oryx.HeroesLeft,
                !oryx.ClosingStarted ? "open" : left >= 0 ? "closed, the castle in " + left + " s" : "closed, the players have gone to the castle"));
            return true;
        }
    }
#endif

}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
