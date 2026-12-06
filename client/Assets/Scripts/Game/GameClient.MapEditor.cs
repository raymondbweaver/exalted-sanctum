using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private MapEditor mapEditor;
        private bool reopenMapEditor;

        private void MakeMapEditor()
        {
            mapEditor = new MapEditor(data, sheets)
            {
                Command = text => { if (con != null) con.Send(new PlayerTextPacket { Text = text }); },
                Server = (call, done) => CallApi((api, u, pw) => call(new MapApi(api, u, pw)), done),
            };
        }

        private void MapEditorWorld(string world)
        {
            if (mapEditor.WorldEntered(world)) reopenMapEditor = true;
            else if (mapEditor.TestingName != null) AddChat("", "Testing " + mapEditor.TestingName + ". Go to the Nexus to return to the map editor, or type /editor.");
        }

        private void ReopenMapEditor()
        {
            if (!reopenMapEditor || screen != Screen.Playing || me == null || dead != null) return;
            reopenMapEditor = false;
            OpenMapEditor();
        }

        private void OpenMapEditor()
        {
            if (account != null && account.Rank >= 7) { chatOpen = false; mapEditor.Show(); }
            else AddChat("*Client*", "The map editor needs rank 7.");
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
