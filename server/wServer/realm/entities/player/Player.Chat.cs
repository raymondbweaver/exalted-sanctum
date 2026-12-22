using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        public void SendInfo(string text)
        {
            client.SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "",
                Text = text
            });
        }

        public void SendNotice(byte type, string text, string extra = "", int a = 0)
        {
            client.SendPacket(new TypedNotificationPacket { Type = type, Text = text, Extra = extra, A = a });
        }

        public void SendError(string text)
        {
            client.SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "*Error*",
                Text = text
            });
        }

        public void SendHelp(string text)
        {
            client.SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "*Help*",
                Text = text
            });
        }

        public void SendEnemy(string name, string text)
        {
            client.SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = "#" + name,
                Text = text
            });
        }

        public void SendText(string sender, string text)
        {
            client.SendPacket(new TextPacket
            {
                BubbleTime = 0,
                Stars = -1,
                Name = sender,
                Text = text
            });
        }

    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
