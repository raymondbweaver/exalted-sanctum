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

        static readonly string[] chatCommands = { "tell", "t", "w", "whisper", "g", "guild", "p", "party", "yell", "a" };

        internal static bool CarriesChat(string text)
        {
            if (text.Length < 2 || text[0] != '/') return false;
            int end = 1;
            while (end < text.Length && !char.IsWhiteSpace(text[end])) end++;
            string cmd = text.Substring(1, end - 1);
            foreach (var c in chatCommands)
                if (cmd.Equals(c, System.StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        internal static bool PassesChatLimits(Player player, string text)
        {
            bool chat = text[0] != '/' || CarriesChat(text);
            if (chat && (text.Length > MaxChatCharacters || HasControl(text)))
            {
                player.Client.Disconnect(text.Length > MaxChatCharacters ? "chat line of " + text.Length + " characters (at most " + MaxChatCharacters + ")" : "chat line with a control character");
                return false;
            }
            return !chat || ChatLimits.TakeLine(player);
        }

        private void Handle(Player player, RealmTime time, string text)
        {
            if (player == null || player.Owner == null || string.IsNullOrEmpty(text)) return;
            if (!PassesChatLimits(player, text)) return;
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
                (player.Owner as wServer.realm.worlds.SpectralPenitentiary)?.Hear(player, text);
            }
            if (text.Trim().Equals("start", System.StringComparison.OrdinalIgnoreCase))
                foreach (var enemy in player.Owner.Enemies.Values)
                    if (enemy.StartDps(player)) break;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
