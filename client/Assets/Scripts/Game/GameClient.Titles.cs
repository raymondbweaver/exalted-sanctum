using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private string SpeakerTitle(TextPacket tx)
        {
            if (tx.ObjectId <= 0 || string.IsNullOrEmpty(tx.Name) || "*#".IndexOf(tx.Name[0]) >= 0) return "";
            return Sidebar.TitleOf(data, world.Find(tx.ObjectId));
        }

        private static string ChatTitle(ChatLine line)
        {
            return line.Title.Length > 0 && Sidebar.ShowTitles ? " " + Plain(line.Title) : "";
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
