using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.worlds;
using db;

namespace wServer.realm.entities
{
    public static class PartyActions
    {
        public const byte Refresh = 0, Create = 1, Join = 2, Apply = 3, CancelApply = 4, AcceptRequest = 5, RejectRequest = 6,
            Invite = 7, CancelInvite = 8, AcceptInvite = 9, DeclineInvite = 10, Kick = 11, Promote = 12, Leave = 13,
            SetAllowInvites = 14, Browse = 15, JoinMember = 16;
    }

    public enum PartyPrivacy : byte { Public = 0, Private = 1 }

    public class PartyLimiter
    {
        readonly int count;
        readonly double seconds;
        readonly Queue<DateTime> uses = new Queue<DateTime>();

        public PartyLimiter(int count, double seconds) { this.count = count; this.seconds = seconds; }

        public bool Ready
        {
            get
            {
                var now = DateTime.UtcNow;
                while (uses.Count > 0 && (now - uses.Peek()).TotalSeconds >= seconds) uses.Dequeue();
                return uses.Count < count;
            }
        }

        public void Use() { uses.Enqueue(DateTime.UtcNow); }
    }

    public class PartyLimits
    {
        public readonly PartyLimiter Create = new PartyLimiter(1, 30), Join = new PartyLimiter(5, 30),
            Invite = new PartyLimiter(10, 30), InviteBurst = new PartyLimiter(3, 6), Setting = new PartyLimiter(1, 5);
        private readonly Dictionary<string, DateTime> InvitedAt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);

        public const double InviteSamePerson = 5;
        static readonly Dictionary<int, PartyLimits> byAccount = new Dictionary<int, PartyLimits>();

        public static PartyLimits Of(Player p)
        {
            PartyLimits l;
            if (!byAccount.TryGetValue(p.AccountId, out l)) byAccount[p.AccountId] = l = new PartyLimits();
            return l;
        }

        public static bool TryInvite(Player player, Player target)
        {
            var limits = Of(player);
            var mine = player.Party;
            if (mine != null && !mine.MayInvite(player)) { player.SendInfo("You are not allowed to invite players to this party"); return false; }
            DateTime last;
            if (limits.InvitedAt.TryGetValue(target.Name ?? "", out last) && (DateTime.UtcNow - last).TotalSeconds < InviteSamePerson)
            { player.SendInfo("You invited this player just a moment ago"); return false; }
            if (!limits.Invite.Ready || !limits.InviteBurst.Ready) { player.SendInfo("Wait before inviting more people"); return false; }
            if (mine == null) { mine = new Party(player); player.Party = mine; player.UpdateCount++; }
            if (!mine.Invite(player, target)) return false;
            limits.Invite.Use(); limits.InviteBurst.Use();
            limits.InvitedAt[target.Name ?? ""] = DateTime.UtcNow;
            return true;
        }
    }

    public class PartyRequest
    {
        public int AccountId;
        public string Name;
        public ushort Type;
    }

    public class Party
    {
        public const int MaxSize = 50, MinSize = 2, DescriptionLength = 50, MaxPowerLevel = 2000;
        public static readonly string[] Activities = { "Dungeons", "Realm", "Other" };

        public static bool ValidDescription(string s, Regex filter)
        {
            if (s == null || s.Length > DescriptionLength) return false;
            foreach (char c in s)
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != ',' && c != '-' && c != '.') return false;
            return !Offensive(s, filter);
        }

        public static bool Offensive(string s, Regex filter)
        {
            return WordFilter.Offensive(s, filter);
        }

        public static int nextID = 1;
        public static Dictionary<int, Party> Parties = new Dictionary<int, Party>();
        public static Dictionary<int, int> AccountStorage = new Dictionary<int, int>();

        public static Party GetParty(Player player)
        {
            if (AccountStorage.ContainsKey(player.AccountId))
                return GetParty(AccountStorage[player.AccountId]);
            return null;
        }

        public static Party GetParty(int ID)
        {
            if (Parties.ContainsKey(ID))
                return Parties[ID];
            return null;
        }

        public int ID;
        public Player Leader;
        public List<Player> Members;
        public List<int> Invitations;
        public Dictionary<int, PartyRequest> InvitedNames = new Dictionary<int, PartyRequest>();
        public List<PartyRequest> Requests = new List<PartyRequest>();
        public HashSet<int> Banned = new HashSet<int>();

        public string Activity = "", Description = "";
        public byte Privacy, MaxedStats;
        public ushort PowerLevel;
        public int Size = 8;
        public bool AllowMemberInvites;

        public Party(Player leader)
        {
            ID = Party.nextID++;
            if (Party.nextID == int.MaxValue)
                Party.nextID = 1;
            Leader = leader;
            Members = new List<Player>();
            Invitations = new List<int>();

            Parties.Add(ID, this);
            AccountStorage.Add(Leader.AccountId, ID);
            Leader.SendInfo("You are now in a party");
        }

        public int Count { get { return Members.Count + 1; } }
        public bool IsFull { get { return Count >= Size; } }

        public bool IsMember(Player p) { return p != null && (p.AccountId == Leader.AccountId || Members.Any(m => m.AccountId == p.AccountId)); }

        public Player FindMember(string name)
        {
            if (string.Equals(Leader.Name, name, StringComparison.OrdinalIgnoreCase)) return Leader;
            return Members.FirstOrDefault(m => string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase));
        }

        public void SendPacket(Packet packet, Player exclude)
        {
            if (Leader.Client != null && Leader != exclude)
                Leader.Client.SendPacket(packet);
            foreach (var i in Members)
                if (i.Client != null && i != exclude)
                    i.Client.SendPacket(packet);
        }

        void Say(string text)
        {
            SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "",
                Recipient = "*Party*",
                Text = text
            }, null);
        }

        public string CheckJoin(Player p)
        {
            if (Banned.Contains(p.AccountId)) return "You can't join this party, you were kicked from it before";
            if (IsFull) return "Party is full";
            if (p.GetMaxed().Count < MaxedStats) return "Min. " + MaxedStats + "/8 required.";
            if (p.PowerLevel < PowerLevel) return "Min. " + PowerLevel + " power level.";
            return null;
        }

        public static string JoinRefusal(Player who, Player member)
        {
            string no = "Can not teleport to " + (member != null ? member.Name : "");
            var w = member != null ? member.Owner : null;
            if (w == null || member.Client == null || w.Manager == null || w.isDisposing || w.Building) return no;
            if (w is Nexus) return null;
            if (w is GameWorld) return ((GameWorld) w).Closed ? no : null;
            if (w is GuildHall)
            {
                string hall = ((GuildHall) w).Guild;
                bool same = who.Guild != null && !who.Guild.IsDefault && member.Guild != null && who.Guild.Name == member.Guild.Name && who.Guild.Name == hall;
                return same ? null : no;
            }
            if (w.IsPrivate || w.IsLimbo || w is NexusLimbo || w is Market || w is Tutorial) return no;
            int max = WorldLimits.MaxPlayers(w);
            if (max > 0 && w.Players.Count >= max) return no;
            return null;
        }

        public PartyEntry Entry()
        {
            return new PartyEntry
            {
                Id = ID,
                Leader = Leader.Name ?? "",
                LeaderType = (ushort) Leader.ObjectType,
                Activity = Activity,
                Description = Description,
                Privacy = Privacy,
                MaxedStats = MaxedStats,
                Count = (byte) Math.Min(Count, 255),
                Size = (byte) Size,
                PowerLevel = PowerLevel
            };
        }

        public static PartyInfoPacket BuildInfo(Player viewer, bool browse)
        {
            var info = new PartyInfoPacket();
            var party = viewer.Party;
            if (party != null)
            {
                info.Mine = party.Entry();
                info.AllowInvites = party.AllowMemberInvites;
                info.Members.Add(Person(viewer, party.Leader, true));
                foreach (var m in party.Members)
                    info.Members.Add(Person(viewer, m, false));
                if (party.Leader == viewer)
                    foreach (var r in party.Requests)
                        info.Requests.Add(new PartyPerson { Name = r.Name, Type = r.Type });
                foreach (var r in party.InvitedNames.Values)
                    info.Sent.Add(new PartyPerson { Name = r.Name, Type = r.Type });
            }
            else
                foreach (var p in Parties.Values)
                    if (p.Invitations.Contains(viewer.AccountId))
                        info.Invitations.Add(p.Entry());
            if (browse)
            {
                info.HasBrowse = true;
                foreach (var p in Parties.Values)
                    if (p != party && p.Privacy != (byte) PartyPrivacy.Private && info.Browse.Count < 200)
                        info.Browse.Add(p.Entry());
            }
            return info;
        }

        static PartyPerson Person(Player viewer, Player m, bool leader)
        {
            return new PartyPerson
            {
                Name = m.Name ?? "", Type = (ushort) m.ObjectType, Leader = leader,
                World = m.Owner != null ? m.Owner.Name ?? "" : "",
                CanJoin = m != viewer && JoinRefusal(viewer, m) == null
            };
        }

        public static void SendInfo(Player p, bool browse = false)
        {
            if (p != null && p.Client != null)
                p.Client.SendPacket(BuildInfo(p, browse));
        }

        public void BroadcastInfo()
        {
            SendInfo(Leader);
            foreach (var m in Members.ToList()) SendInfo(m);
        }

        public bool MayInvite(Player p) { return p == Leader || (AllowMemberInvites && Members.Contains(p)); }

        public bool Invite(Player from, Player target)
        {
            if (target.Party == this) { from.SendInfo("Player is already in your party."); return false; }
            if (target.Party != null) { from.SendInfo("The player is already in a party!"); return false; }
            if (target.Client == null) { from.SendError("Player no longer exists!"); return false; }
            if (IsFull) { from.SendInfo("Party is full"); return false; }
            if (target.Ignored != null && target.Ignored.Contains(from.AccountId)) { from.SendInfo("Sending party invitation to " + target.Name + "."); return true; }
            if (!Invitations.Contains(target.AccountId))
                Invitations.Add(target.AccountId);
            InvitedNames[target.AccountId] = new PartyRequest { AccountId = target.AccountId, Name = target.Name ?? "", Type = (ushort) target.ObjectType };
            Requests.RemoveAll(r => r.AccountId == target.AccountId);
            from.SendInfo("Sending party invitation to " + target.Name + ".");
            target.SendInfo("You have been invited to join a party by " + from.Name + ". Open Party Finder to see your invitations.");
            target.Client.SendPacket(new InvitedToPartyPacket { Name = from.Name, PartyID = ID });
            BroadcastInfo();
            SendInfo(target);
            return true;
        }

        public void CancelInvite(string name)
        {
            var one = InvitedNames.Values.FirstOrDefault(r => string.Equals(r.Name, name, StringComparison.OrdinalIgnoreCase));
            if (one == null) return;
            Invitations.Remove(one.AccountId);
            InvitedNames.Remove(one.AccountId);
            BroadcastInfo();
            SendInfo(Leader.Manager.FindPlayer(one.Name));
        }

        public void AddMember(Player member)
        {
            Invitations.Remove(member.AccountId);
            InvitedNames.Remove(member.AccountId);
            Requests.RemoveAll(r => r.AccountId == member.AccountId);
            Members.Add(member);
            member.Party = this;
            member.UpdateCount++;
            AccountStorage.Add(member.AccountId, ID);
            member.SendInfo("You are now in a party");
            SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "",
                Recipient = "*Party*",
                Text = member.Name + " has joined your party."
            }, member);
            BroadcastInfo();
        }

        public void RemoveMember(Player member)
        {
            Say(member.Name + " has left the party");
            Members.Remove(member);
            member.Party = null;
            member.UpdateCount++;
            AccountStorage.Remove(member.AccountId);
            SendInfo(member);
            BroadcastInfo();
        }

        public void Kick(Player target)
        {
            Banned.Add(target.AccountId);
            Say(target.Name + " was kicked from party");
            target.SendInfo("You were kicked from party");
            Members.Remove(target);
            target.Party = null;
            target.UpdateCount++;
            AccountStorage.Remove(target.AccountId);
            SendInfo(target);
            BroadcastInfo();
        }

        public void Promote(Player member)
        {
            if (member == Leader || !Members.Remove(member)) return;
            Members.Insert(0, Leader);
            Leader = member;
            member.UpdateCount++;
            foreach (var m in Members) m.UpdateCount++;
            Say(member.Name + " was promoted to the party leader");
            member.SendInfo("You were promoted to party leader");
            BroadcastInfo();
        }

        public void Leave(Player p)
        {
            p.SendInfo("You left the party");
            if (p != Leader)
            {
                RemoveMember(p);
                return;
            }
            if (Members.Count == 0)
            {
                Disband();
                return;
            }
            var next = Members[0];
            Promote(next);
            RemoveMember(p);
        }

        public void Disband()
        {
            SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "",
                Recipient = "*Party*",
                Text = "The party has been disbanded"
            }, null);
            Leader.Party = null;
            Leader.UpdateCount++;
            AccountStorage.Remove(Leader.AccountId);
            var all = new List<Player> { Leader };
            foreach (var i in Members)
            {
                i.Party = null;
                i.UpdateCount++;
                AccountStorage.Remove(i.AccountId);
                all.Add(i);
            }
            Parties.Remove(ID);
            foreach (var p in all) SendInfo(p);
        }

        public void Configure(string activity, string description, byte privacy, byte maxed, byte size, bool allowInvites, ushort powerLevel)
        {
            Activity = Activities.FirstOrDefault(a => string.Equals(a, (activity ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) ?? Activities[0];
            Description = (description ?? "").Trim();
            Privacy = privacy > (byte) PartyPrivacy.Private ? (byte) PartyPrivacy.Public : privacy;
            MaxedStats = Math.Min(maxed, (byte) 8);
            PowerLevel = (ushort) Math.Min((int) powerLevel, MaxPowerLevel);
            Size = Math.Max(Math.Max((int) size, MinSize), Count);
            if (Size > MaxSize) Size = MaxSize;
            AllowMemberInvites = allowInvites;
        }
    }

    partial class Player
    {
        public void JoinPartyMember(string name)
        {
            if (Party == null || Owner == null || connecting_Paused == 1) return;
            var member = Party.FindMember(name);
            if (member == null || member == this) return;
            if (member.Owner == Owner) return;
            string why = Party.JoinRefusal(this, member);
            if (why != null) { SendError(why); Party.SendInfo(this); return; }
            var world = member.Owner;
            connecting_Paused = 1;
            Client.Save();
            Client.Reconnect(new ReconnectPacket
            {
                Host = "",
                Port = Program.Port,
                GameId = world.Id,
                Name = world.Name,
                Key = Empty<byte>.Array
            });
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
