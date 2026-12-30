using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using System.Linq;

namespace wServer.realm.commands
{
    internal class TpPosCommand : Command
    {
        public TpPosCommand() : base("tpPos", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string[] coordinates = args.Split(' ');
            bool hide = true;
            if (coordinates.Length != 2)
            {
                player.SendError("Invalid coordinates!");
                return false;
            }

            int x, y;
            if (!int.TryParse(coordinates[0], out x) || !int.TryParse(coordinates[1], out y))
            {
                player.SendError("Invalid coordinates!");
                return false;
            }
            if (x < 0 || y < 0 || x >= player.Owner.Map.Width || y >= player.Owner.Map.Height)
            {
                player.SendError("Outside the map: " + player.Owner.Name + " is " + player.Owner.Map.Width + " x " + player.Owner.Map.Height + "!");
                return false;
            }

            player.Move(x + 0.5f, y + 0.5f);
            if (hide) player.SetNewbiePeriod();
            player.UpdateCount++;
            player.Owner.BroadcastPacket(new GotoPacket
            {
                ObjectId = player.Id,
                Position = new Position
                {
                    X = player.X,
                    Y = player.Y
                }
            }, null);
            return true;
        }
    }

    internal class TpQuestCommand : Command
    {
        public TpQuestCommand() : base("tpq", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (player.Quest == null)
                return false;

            player.Move(player.Quest.X + 0.5f, player.Quest.Y + 0.5f);
            player.SetNewbiePeriod();
            player.UpdateCount++;
            player.Owner.BroadcastPacket(new GotoPacket
            {
                ObjectId = player.Id,
                Position = new Position
                {
                    X = player.Quest.X,
                    Y = player.Quest.Y
                }
            }, null);
            return true;
        }
    }

    internal class SummonCommand : Command
    {
        public SummonCommand() : base("summon", 7)
        {
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var target = player.Manager.Clients.Values.FirstOrDefault(_ => _.Player != null && _.Player.Name.EqualsIgnoreCase(args));

            if (target == null || !target.Player.IsValid())
            {
                player.SendError(string.Format("Unable to find player: {0}", args));
                return false;
            }

            if ((target.Player.Owner == player.Owner) && target != null && target.Player.Owner != null && target.Player != null)
            {
                target.Player.Move(player.X, player.Y);
                target.SendPacket(new GotoPacket
                {
                    ObjectId = target.Player.Id,
                    Position = new Position
                    {
                        X = player.X,
                        Y = player.Y
                    }
                });
                target.Player.UpdateCount++;
                player.SendInfo("Target moved to your position!");
                return true;
            }

            if ((target.Player.Owner != player.Owner) && target != null && target.Player.Owner != null && target.Player != null)
            {
                target.Reconnect(new ReconnectPacket
                {
                    Host = "",
                    Port = Program.Port,
                    GameId = player.Owner.Id,
                    Name = "Summoned by " + player.Name,
                    Key = Empty<byte>.Array
                });
                player.SendInfo("Target connecting to your world!");
            }
            return true;
        }
    }

    internal class SummonAllCommand : Command
    {
        public SummonAllCommand() : base("summonall", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            foreach (var i in player.Manager.Clients.Values)
            {
                if (i.Player != null && i != null && i.Player.Owner != null && (player.Owner != i.Player.Owner))
                {
                    i.Reconnect(new ReconnectPacket
                    {
                        Host = "",
                        Port = Program.Port,
                        GameId = player.Owner.Id,
                        Name = "Summoned by " + player.Name,
                        Key = Empty<byte>.Array,
                    });
                }
             }
            player.SendInfo("All online players connecting to your world!");
            return true;
        }
    }

    internal class VisitCommand : Command
    {
        public VisitCommand() : base("visit", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            if (args.Length < 1)
            {
                player.SendHelp("Usage: /visit <playername>");
                return false;
            }
            else if (string.Equals(player.Name.ToLower(), args.ToLower()))
            {
                player.SendInfo("You are You.");
                return false;
            }
            foreach (Client i in player.Manager.Clients.Values)
            {
                if (i.Player != null && i != null && i.Player.Owner != null)
                {
                    if (string.Equals(i.Player.Name.ToLower(), args.ToLower()) && (player.Owner == i.Player.Owner))
                    {
                        player.SendInfo("You are already in the same world as this Player.");
                        return false;
                    }
                    if (string.Equals(i.Player.Name.ToLower(), args.ToLower()) && player.Owner != i.Player.Owner)
                    {
                        player.Client.Reconnect(new ReconnectPacket
                        {
                            Host = "",
                            Port = Program.Port,
                            GameId = i.Player.Owner.Id,
                            Key = Empty<byte>.Array,
                            Name = i.Player.Owner.Name,
                        });
                        return true;
                    }
                }
            }
            player.SendError(string.Format("Unable to find player: {0}", args));
            return false;
        }
    }

#if EXALTEDSANCTUM_TEST
    internal class WalkCheckCommand : Command
    {
        public WalkCheckCommand() : base("walkcheck", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendInfo("Walk: " + player.WalkSummary);
            return true;
        }
    }
#endif
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
