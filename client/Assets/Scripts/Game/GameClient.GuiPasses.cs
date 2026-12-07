using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private int gamePresses;

        private bool SkipsPass(Event e)
        {
            if (e.rawType == EventType.MouseDrag) return e.button < 8 && (gamePresses & (1 << e.button)) != 0 && GUIUtility.hotControl == 0;
            if (e.rawType == EventType.KeyDown) return WalkKeyRepeat(e);
            return false;
        }

        private void NotePress(Event e)
        {
            if (e.button >= 8) return;
            if (e.rawType == EventType.MouseUp) gamePresses &= ~(1 << e.button);
            else if (e.rawType == EventType.MouseDown)
            {
                bool game = e.type != EventType.Used && GUIUtility.hotControl == 0 && screen == Screen.Playing
                    && Input.mousePosition.x < UnityEngine.Screen.width - Sidebar.PixelWidth;
                if (game) gamePresses |= 1 << e.button; else gamePresses &= ~(1 << e.button);
            }
        }

        private static readonly Act[] walkKeys = { Act.MoveUp, Act.MoveDown, Act.MoveLeft, Act.MoveRight, Act.RotateLeft, Act.RotateRight };
        private static readonly Act[] chatKeys = { Act.Chat, Act.ChatCommand, Act.Tell, Act.GuildChat, Act.PartyChat, Act.ScrollChatUp, Act.ScrollChatDown };

        private bool WalkKeyRepeat(Event e)
        {
            if (Input.anyKeyDown) return false;
            if (screen != Screen.Playing || dead != null || menu.Open || mapEditor.Open || legends.Open || accountOpen || chatOpen
                || KeyboardMouseInput.Typing || GUIUtility.keyboardControl != 0) return false;
            var k = e.keyCode != KeyCode.None ? e.keyCode
                : e.character > ' ' && e.character < 127 ? (KeyCode)char.ToLowerInvariant(e.character) : KeyCode.None;
            if (k == KeyCode.None) return false;
            for (int i = 0; i < chatKeys.Length; i++) if (Options.Key(chatKeys[i]) == k) return false;
            for (int i = 0; i < walkKeys.Length; i++) if (Options.Key(walkKeys[i]) == k) return true;
            return false;
        }
    }
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
