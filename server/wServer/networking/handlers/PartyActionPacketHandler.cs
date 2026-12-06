using System;
using wServer.networking.cliPackets;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class PartyActionPacketHandler : PacketHandlerBase<PartyActionPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PartyAction; }
        }

        protected override void HandlePacket(Client client, PartyActionPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, packet));
        }

        static void Handle(Player player, PartyActionPacket p)
        {
            if (player == null || player.Owner == null) return;
            var mine = player.Party;
            bool leader = mine != null && mine.Leader == player;
            var limits = PartyLimits.Of(player);
            switch (p.Action)
            {
                case PartyActions.Refresh:
                    Party.SendInfo(player);
                    break;
                case PartyActions.Browse:
                    Party.SendInfo(player, true);
                    break;
                case PartyActions.Create:
                    {
                        if (mine != null) { player.SendInfo("You are already in a party."); return; }
                        if (!Party.ValidDescription((p.Description ?? "").Trim(), player.Manager.GameData.FilterList)) { player.SendError("Party description invalid."); return; }
                        if (!limits.Create.Ready) { player.SendInfo("Wait before creating another party"); return; }
                        limits.Create.Use();
                        var party = new Party(player);
                        player.Party = party;
                        player.UpdateCount++;
                        party.Configure(p.Activity, p.Description, p.Privacy, p.MaxedStats, p.Size, p.AllowInvites, p.PowerLevel);
                        party.BroadcastInfo();
                        break;
                    }
                case PartyActions.Join:
                case PartyActions.Apply:
                case PartyActions.AcceptInvite:
                    {
                        var party = Party.GetParty(p.PartyId);
                        if (party == null) { player.SendError("Party no longer exists!"); Party.SendInfo(player); return; }
                        bool invited = party.Invitations.Contains(player.AccountId);
                        if (p.Action == PartyActions.AcceptInvite && !invited) { player.SendInfo("You must be invited to join a party!"); Party.SendInfo(player); return; }
                        if (mine == party) return;
                        if (mine != null) { player.SendInfo("You are already in a party."); return; }
                        if (p.Action != PartyActions.AcceptInvite)
                        {
                            if (!limits.Join.Ready) { player.SendInfo("Wait before applying to more parties"); return; }
                            limits.Join.Use();
                        }
                        string why = party.CheckJoin(player);
                        if (why != null) { player.SendError(why); return; }
                        if (invited || party.Privacy == (byte) PartyPrivacy.Public) { party.AddMember(player); break; }
                        if (party.Requests.Exists(r => r.AccountId == player.AccountId)) return;
                        party.Requests.Add(new PartyRequest { AccountId = player.AccountId, Name = player.Name ?? "", Type = (ushort) player.ObjectType });
                        player.SendInfo("Sending party application");
                        party.Leader.SendInfo((player.Name ?? "") + " has applied to join your party.");
                        Party.SendInfo(party.Leader);
                        break;
                    }
                case PartyActions.CancelApply:
                    {
                        var party = Party.GetParty(p.PartyId);
                        if (party == null) return;
                        if (party.Requests.RemoveAll(r => r.AccountId == player.AccountId) > 0)
                        {
                            party.Leader.SendInfo("A party join application from " + player.Name + " was cancelled.");
                            Party.SendInfo(party.Leader);
                        }
                        break;
                    }
                case PartyActions.AcceptRequest:
                case PartyActions.RejectRequest:
                    {
                        if (!leader) return;
                        var req = mine.Requests.Find(r => string.Equals(r.Name, p.Name, System.StringComparison.OrdinalIgnoreCase));
                        if (req == null) return;
                        var applicant = player.Manager.FindPlayer(req.Name);
                        mine.Requests.Remove(req);
                        if (p.Action == PartyActions.AcceptRequest && applicant != null && applicant.Party == null)
                        {
                            string why = mine.CheckJoin(applicant);
                            if (why != null) { player.SendError(why); mine.BroadcastInfo(); return; }
                            mine.AddMember(applicant);
                        }
                        else
                            mine.BroadcastInfo();
                        Party.SendInfo(applicant);
                        break;
                    }
                case PartyActions.Invite:
                    {
                        if (mine != null && !mine.MayInvite(player)) { player.SendInfo("You are not allowed to invite players to this party"); return; }
                        var target = player.Manager.FindPlayer(p.Name ?? "");
                        if (target == null) { player.SendError("Unable to find player: " + p.Name); return; }
                        DateTime last;
                        if (limits.InvitedAt.TryGetValue(target.Name ?? "", out last) && (DateTime.UtcNow - last).TotalSeconds < PartyLimits.InviteSamePerson)
                        { player.SendInfo("You invited this player just a moment ago"); return; }
                        if (!limits.Invite.Ready || !limits.InviteBurst.Ready) { player.SendInfo("Wait before inviting more people"); return; }
                        if (mine == null) { mine = new Party(player); player.Party = mine; player.UpdateCount++; }
                        if (!mine.Invite(player, target)) return;
                        limits.Invite.Use(); limits.InviteBurst.Use();
                        limits.InvitedAt[target.Name ?? ""] = DateTime.UtcNow;
                        break;
                    }
                case PartyActions.CancelInvite:
                    if (mine != null && mine.MayInvite(player)) mine.CancelInvite(p.Name);
                    break;
                case PartyActions.DeclineInvite:
                    {
                        var party = Party.GetParty(p.PartyId);
                        if (party != null && party.Invitations.Remove(player.AccountId))
                        {
                            party.InvitedNames.Remove(player.AccountId);
                            party.BroadcastInfo();
                        }
                        Party.SendInfo(player);
                        break;
                    }
                case PartyActions.Kick:
                    {
                        if (!leader) { player.SendInfo("You must be the leader of a party to kick others."); return; }
                        var target = mine.FindMember(p.Name);
                        if (target == null || target == player) return;
                        mine.Kick(target);
                        break;
                    }
                case PartyActions.Promote:
                    {
                        if (!leader) return;
                        var target = mine.FindMember(p.Name);
                        if (target == null || target == player) return;
                        mine.Promote(target);
                        break;
                    }
                case PartyActions.Leave:
                    if (mine != null) mine.Leave(player);
                    break;
                case PartyActions.SetAllowInvites:
                    if (leader)
                    {
                        if (!limits.Setting.Ready) { player.SendInfo("Wait before inviting more people"); Party.SendInfo(player); return; }
                        limits.Setting.Use();
                        mine.AllowMemberInvites = p.AllowInvites;
                        mine.BroadcastInfo();
                    }
                    break;
                case PartyActions.JoinMember:
                    player.JoinPartyMember(p.Name ?? "");
                    break;
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
