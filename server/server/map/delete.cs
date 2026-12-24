using System.IO;
using db;

namespace server.map
{
    [HttpUrlRequest("/map/delete")]
    internal class delete : RequestHandler
    {
        protected override bool PostOnly => true;

        protected override void HandleRequest()
        {
            Account acc;
            using (var db = new Database(Program.Settings.GetValue("conn")))
                if ((acc = MapFolder.Mapper(db, ResolveAccountRow, Output)) == null) return;
            string name = NameValueCollection["name"];
            if (!MapFolder.IsValidName(name)) { MapFolder.Write(Output, "<Error>" + MapFolder.NameRule + "</Error>"); return; }
            if (MapFolder.EditorIsShipped) { MapFolder.Write(Output, "<Error>editorMapsFolder is the maps folder itself: a delete would remove a shipped map</Error>"); return; }
            string path = MapFolder.EditorPathOf(name);
            if (!File.Exists(path))
            {
                bool shipped = File.Exists(MapFolder.ShippedPathOf(name));
                MapFolder.Write(Output, "<Error>" + (shipped ? name + " is a map the game ships; only maps saved from the editor can be deleted" : "There is no map called " + name) + "</Error>");
                return;
            }
            File.Delete(path);
            log.InfoFormat("Map {0} deleted by account {1}", name, acc.AccountId);
            MapFolder.Write(Output, "<Success/>");
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
