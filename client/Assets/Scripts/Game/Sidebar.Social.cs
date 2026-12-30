using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        public Action<Func<AccountApi, string, string, object>, Action<object, string>> CallApi;
        public bool IsStaff;
        public bool IsAdmin;
        public Action<string> ChatLine;

        private static readonly Color Gold = new Color32(0xFC, 0xDF, 0x00, 255);
        private static readonly Color PartyBlue = new Color32(0x70, 0x9B, 0xFF, 255);
        private static readonly Color GuildGreen = new Color32(0xA6, 0xFF, 0x5D, 255);
        private static readonly Color BadRed = new Color32(0xFF, 0x40, 0x40, 255);
        private static readonly Color GoodGreen = new Color32(0x62, 0xE0, 0x30, 255);
        private static readonly Color Grey = new Color32(0xB3, 0xB3, 0xB3, 255);

        public void ResetSocial()
        {
            trading = null;
            invites.Clear();
            partyInfo = null; partyPollAt = 0f; partyField = 0;
            menuFor = null;
            CloseGuildWindows();
            friendOptionsSent = -1;
            discoverSent = -1;
        }

        private enum InviteKind { Trade, Guild }

        private sealed class Invite
        {
            public InviteKind Kind;
            public string Name, Guild;
            public float Until;
        }

        private readonly List<Invite> invites = new List<Invite>();

        private void AddInvite(Invite invite)
        {
            invites.RemoveAll(i => i.Kind == invite.Kind && i.Name == invite.Name);
            invite.Until = Time.time + 20f;
            invites.Add(invite);
        }

        public void OnTradeRequested(string name)
        {
            if (Options.Bool("tradePopup", true)) AddInvite(new Invite { Kind = InviteKind.Trade, Name = name });
            else if (ChatLine != null) ChatLine(name + " wants to trade with you.  Type \"/trade " + name + "\" to trade.");
        }

        public void OnInvitedToParty(InvitedToPartyPacket p) { partyPollAt = 0f; }
        public void OnInvitedToGuild(InvitedToGuildPacket p)
        {
            if (Options.Bool("guildPopup", true)) AddInvite(new Invite { Kind = InviteKind.Guild, Name = p.Name, Guild = p.GuildName });
            else if (ChatLine != null) ChatLine(p.Name + " invited you to " + p.GuildName + ".  Type \"/join " + p.GuildName + "\" to join.");
        }

        private bool DrawInvite(float y, GUIStyle text, Vector2 mouse, Event e)
        {
            invites.RemoveAll(i => Time.time > i.Until);
            if (invites.Count == 0) return false;
            var invite = invites[0];
            string line = invite.Kind == InviteKind.Trade ? invite.Name + " wants to trade with you"
                : invite.Name + " invited you to:\n" + invite.Guild;
            Fill(new Rect(0f, Height - 100f, Width, 100f), new Color32(0x36, 0x36, 0x36, 255));
            HudArt.Text(new Rect(10f, Height - 100f, Width - 20f, 49.39f), line, 18f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 12f, FontStyle.Normal, true);
            if (Button(new Rect(16f, Height - 14f - 32f, 80f, 32f), "Reject", text, mouse, e, true)) { invites.Remove(invite); return true; }
            if (Button(new Rect(104f, Height - 14f - 32f, 80f, 32f), "Accept", text, mouse, e, true))
            {
                invites.Remove(invite);
                if (invite.Kind == InviteKind.Trade) host.Send(new RequestTradePacket { Name = invite.Name });
                else host.Send(new JoinGuildPacket { GuildName = invite.Guild });
            }
            return true;
        }

        private readonly HashSet<int> locked = new HashSet<int>(), ignored = new HashSet<int>();

        private const int NamePrice = 1000;

        private void DrawNameChanger(WorldObject me, float y, GUIStyle centered, GUIStyle text, Vector2 mouse, Event e)
        {
            bool named = Stat(me, StatsType.NameChosen) != 0;
            if (named)
            {
                HudArt.Text(new Rect(6, y + 4, 188, 22), "Your name is:", 18f, new Color32(0xB4, 0xB4, 0xB4, 255), TextAnchor.MiddleCenter, HudArt.Look.Plain);
                HudArt.Text(new Rect(6, y + 24, 188, 28), me.Name, 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            }
            else HudArt.Text(new Rect(6, y + 4, 188, 40), "Choose your name", 25f, Color.white, TextAnchor.MiddleCenter, HudArt.Look.Plain, 14f);
            bool click = named ? ExaltButton(new Rect(12, y + 58, 176, 30), "Change " + NamePrice, "button_buy", mouse, e, "gold_icon")
                               : ExaltButton(new Rect(12, y + 58, 176, 30), "Choose", "button_primary", mouse, e);
            if (click)
                AskText("Choose your name", 10, c => char.IsLetter(c) && c < 128, name => host.Send(new ChooseNamePacket { Name = name }));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
