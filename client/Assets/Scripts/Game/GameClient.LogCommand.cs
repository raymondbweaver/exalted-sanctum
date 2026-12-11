using System;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool LogChatCommand(string text)
        {
            if (!string.Equals(text, "/log", StringComparison.OrdinalIgnoreCase)) return false;
            Notices.RestoreLast();
            return true;
        }

    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
