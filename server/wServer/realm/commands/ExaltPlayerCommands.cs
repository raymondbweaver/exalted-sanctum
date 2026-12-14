using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.cliPackets;
using wServer.networking.handlers;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.realm.commands
{

    internal class HCommand : HelpCommand
    {
        public HCommand() : base("h") { }
    }

    internal class TCommand : TellCommand
    {
        public TCommand() : base("t") { }
    }

    internal class WCommand : TellCommand
    {
        public WCommand() : base("w") { }
    }

    internal class WhisperCommand : TellCommand
    {
        public WhisperCommand() : base("whisper") { }
    }

    internal class TpCommand : TeleportCommand
    {
        public TpCommand() : base("tp") { }
    }

    internal class ClassesCommand : Command
    {
        public ClassesCommand() : base("classes") { }
        protected ClassesCommand(string name) : base(name) { }

        internal static string Line(Player player)
        {
            var counts = new List<KeyValuePair<ushort, int>>();
            int total = 0;
            foreach (var p in player.Owner.Players.Values)
            {
                if (p != player && !player.HasOnClient(p)) continue;
                int at = counts.FindIndex(c => c.Key == p.ObjectType);
                if (at < 0) counts.Add(new KeyValuePair<ushort, int>(p.ObjectType, 1));
                else counts[at] = new KeyValuePair<ushort, int>(p.ObjectType, counts[at].Value + 1);
                total++;
            }
            string list = "";
            foreach (var c in counts)
            {
                string name;
                if (!player.Manager.GameData.ObjectTypeToId.TryGetValue(c.Key, out name)) name = "0x" + c.Key.ToString("x");
                list += " " + name + ": " + c.Value;
            }
            return string.Format("Classes online ({0}):{1}", total, list);
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            player.SendInfo(Line(player));
            return true;
        }
    }

    internal class ClassCommand : ClassesCommand
    {
        public ClassCommand() : base("class") { }
    }

    internal class CCommand : ClassesCommand
    {
        public CCommand() : base("c") { }
    }

    internal class YellCommand : Command
    {
        public YellCommand() : base("yell") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string text = (args ?? "").Trim();
            if (text.Length == 0)
            {
                player.SendHelp("Usage: /yell <message>");
                return false;
            }
            if (player.Client.Account.Muted) return false;
            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }
            if (!player.Manager.Chat.EmoteAllowed(player, text)) return false;
            World nexus;
            if (!player.Manager.Worlds.TryGetValue(World.NEXUS_ID, out nexus) || nexus == null) return false;
            string safe = text.ToSafeText(), clean = WordFilter.Mask(safe, player.Manager.GameData.FilterList);
            foreach (var p in nexus.Players.Values)
            {
                if (p.Client == null || (p.Ignored != null && p.Ignored.Contains(player.AccountId))) continue;
                bool same = p.Owner == player.Owner;
                p.Client.SendPacket(new TextPacket
                {
                    Name = player.Name,
                    ObjectId = same ? player.Id : 0,
                    Stars = player.Stars,
                    BubbleTime = (byte)(same ? 10 : 0),
                    Recipient = "",
                    Text = safe,
                    CleanText = clean
                });
            }
            if (!(player.Owner is Nexus))
                player.Client.SendPacket(new TextPacket { Name = player.Name, ObjectId = player.Id, Stars = player.Stars, BubbleTime = 10, Recipient = "", Text = safe, CleanText = clean });
            return true;
        }
    }

    internal class AllCommand : Command
    {
        public AllCommand() : base("a") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string text = (args ?? "").Trim();
            if (text.Length == 0)
            {
                player.SendHelp("Usage: /a <message>");
                return false;
            }
            if (player.Client.Account.Muted) return false;
            if (!player.NameChosen)
            {
                player.SendError("Choose a name!");
                return false;
            }
            if (!player.Manager.Chat.EmoteAllowed(player, text)) return false;
            string safe = text.ToSafeText(), clean = WordFilter.Mask(safe, player.Manager.GameData.FilterList);
            foreach (var c in player.Manager.Clients.Values)
            {
                var p = c.Player;
                if (p == null || (p != player && p.Ignored != null && p.Ignored.Contains(player.AccountId))) continue;
                c.SendPacket(new TextPacket { Name = player.Name, ObjectId = 0, Stars = player.Stars, BubbleTime = 0, Recipient = "*All*", Text = safe, CleanText = clean });
            }
            return true;
        }
    }

    internal class AddFriendCommand : Command
    {
        public AddFriendCommand() : base("addfriend") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = (args ?? "").Trim();
            if (name.Length == 0)
            {
                player.SendHelp("Usage: /addfriend <player name>");
                return false;
            }
            if (name.Length > 20 || name.Any(c => !char.IsLetter(c)))
            {
                player.SendError(db.Database.FriendNotFound);
                return false;
            }
            var acc = player.Client.Account;
            player.Client.DatabaseThen(d => d.RequestFriend(acc, name), (error, ex) =>
            {
                if (player.Owner == null || player.Client == null) return;
                if (ex != null) player.SendError("Error when executing the command.");
                else if (error != null) player.SendError(error);
                else player.SendInfo("Friend invitation sent to " + name + ".");
            });
            return true;
        }
    }

    internal abstract class PartyActionCommand : Command
    {
        private readonly byte action;
        private readonly bool needsName;

        protected PartyActionCommand(string name, byte action, bool needsName) : base(name)
        {
            this.action = action;
            this.needsName = needsName;
        }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string name = (args ?? "").Trim();
            if (needsName && name.Length == 0)
            {
                player.SendHelp("Usage: /" + CommandName + " <player name>");
                return false;
            }
            if (action != PartyActions.Invite && player.Party == null)
            {
                player.SendInfo(PartyChatCommand.NotInParty);
                return false;
            }
            if ((action == PartyActions.Kick || action == PartyActions.Promote) && player.Party.FindMember(name) == null)
            {
                player.SendError("Unable to find player: " + name);
                return false;
            }
            PartyActionPacketHandler.Handle(player, new PartyActionPacket { Action = action, Name = name });
            return true;
        }
    }

    internal class PInviteCommand : PartyActionCommand
    {
        public PInviteCommand() : base("pinvite", PartyActions.Invite, true) { }
    }

    internal class PartyInviteCommand : PartyActionCommand
    {
        public PartyInviteCommand() : base("partyinvite", PartyActions.Invite, true) { }
    }

    internal class PLeaveCommand : PartyActionCommand
    {
        public PLeaveCommand() : base("pleave", PartyActions.Leave, false) { }
    }

    internal class PartyLeaveCommand : PartyActionCommand
    {
        public PartyLeaveCommand() : base("partyleave", PartyActions.Leave, false) { }
    }

    internal class PKickCommand : PartyActionCommand
    {
        public PKickCommand() : base("pkick", PartyActions.Kick, true) { }
    }

    internal class PTransferCommand : PartyActionCommand
    {
        public PTransferCommand() : base("ptransfer", PartyActions.Promote, true) { }
    }

    internal class PWhoCommand : Command
    {
        public PWhoCommand() : base("pwho") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var party = player.Party;
            if (party == null)
            {
                player.SendInfo(PartyChatCommand.NotInParty);
                return false;
            }
            var names = new List<string> { party.Leader.Name };
            names.AddRange(party.Members.Select(m => m.Name));
            player.SendInfo(string.Format("Party members ({0}/{1}): ", party.Count, party.Size) + string.Join(", ", names));
            return true;
        }
    }

    internal class PartyAllowInviteCommand : Command
    {
        public PartyAllowInviteCommand() : base("partyallowinvite") { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            string v = (args ?? "").Trim();
            if (v != "1" && v != "0")
            {
                player.SendHelp("Usage: /partyallowinvite 1|0");
                return false;
            }
            if (player.Party == null)
            {
                player.SendInfo(PartyChatCommand.NotInParty);
                return false;
            }
            PartyActionPacketHandler.Handle(player, new PartyActionPacket { Action = PartyActions.SetAllowInvites, AllowInvites = v == "1" });
            return true;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
