using wServer.networking.cliPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal class PlayerTextPacketHandler : PacketHandlerBase<PlayerTextPacket>
    {
        public override PacketID ID
        {
            get { return PacketID.PlayerText; }
        }

        protected override void HandlePacket(Client client, PlayerTextPacket packet)
        {
            client.Manager.Logic.AddPendingAction(t => Handle(client.Player, t, packet.Text));
        }

        internal const int MaxChatCharacters = 128;

        private static bool HasControl(string text)
        {
            foreach (char c in text)
                if (char.IsControl(c)) return true;
            return false;
        }

        static readonly string[] chatCommands = { "tell", "g", "guild", "p" };

        internal static bool CarriesChat(string text)
        {
            if (text.Length < 2 || text[0] != '/') return false;
            int end = 1;
            while (end < text.Length && !char.IsWhiteSpace(text[end])) end++;
            string cmd = text.Substring(1, end - 1);
            foreach (var c in chatCommands)
                if (cmd.Equals(c, System.StringComparison.OrdinalIgnoreCase)) return true;
            if (!cmd.Equals("party", System.StringComparison.OrdinalIgnoreCase)) return false;
            string rest = text.Substring(end).TrimStart();
            return rest.StartsWith("chat", System.StringComparison.OrdinalIgnoreCase) && (rest.Length == 4 || char.IsWhiteSpace(rest[4]));
        }

        private void Handle(Player player, RealmTime time, string text)
        {
            if (player == null || player.Owner == null || string.IsNullOrEmpty(text)) return;
            bool chat = text[0] != '/' || CarriesChat(text);
            if (chat && (text.Length > MaxChatCharacters || HasControl(text)))
            {
                player.Client.Disconnect(text.Length > MaxChatCharacters ? "chat line of " + text.Length + " characters (at most " + MaxChatCharacters + ")" : "chat line with a control character");
                return;
            }
            if (chat && !ChatLimits.TakeLine(player)) return;
            if ((!player.Client.Account.NameChosen) && (text[0] != '/'))
            {
                player.SendInfo("Only named accounts may use chat");
                return;
            }  
                
            if (text[0] == '/')
                player.Manager.Commands.Execute(player, time, text);
            else
            {
                player.Manager.Chat.Say(player, text);
                wServer.logic.transitions.ChatTransition.Hear(player, text);
                (player.Owner as wServer.realm.worlds.CursedLibrary)?.Hear(player, text);
                (player.Owner as wServer.realm.worlds.OceanTrench)?.Hear(player, text);
                (player.Owner as wServer.realm.worlds.TheNest)?.Hear(player, text);
            }
            if (text.Trim().Equals("start", System.StringComparison.OrdinalIgnoreCase))
                foreach (var enemy in player.Owner.Enemies.Values)
                    if (enemy.StartDps(player)) break;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
