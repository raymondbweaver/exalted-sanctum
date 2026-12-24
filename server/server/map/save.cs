using System;
using System.IO;
using db;
using ExaltedSanctum.Protocol;

namespace server.map
{
    [HttpUrlRequest("/map/save")]
    internal class save : RequestHandler
    {
        protected override bool PostOnly => true;
        protected override long BodyLimit => MapFolder.MaxUploadBytes;

        protected override void HandleRequest()
        {
            Account acc;
            using (var db = new Database(Program.Settings.GetValue("conn")))
                if ((acc = MapFolder.Mapper(db, ResolveAccountRow, Output)) == null) return;
            string name = NameValueCollection["name"], text = NameValueCollection["map"] ?? "";
            if (!MapFolder.IsValidName(name)) { MapFolder.Write(Output, "<Error>" + MapFolder.NameRule + "</Error>"); return; }
            if (text.Length == 0 || text.Length > MapFolder.MaxBytes) { MapFolder.Write(Output, "<Error>The map is empty or too big</Error>"); return; }
            JmMap map;
            try { map = JmMap.Parse(text); }
            catch (JmFormatException e) { MapFolder.Write(Output, "<Error>Not a map: " + MapFolder.Escape(e.Message) + "</Error>"); return; }

            if (MapFolder.EditorIsShipped) { MapFolder.Write(Output, "<Error>editorMapsFolder is the maps folder itself: a save would overwrite a shipped map</Error>"); return; }
            string path = MapFolder.EditorPathOf(name);
            bool exists = File.Exists(path), shadows = !exists && File.Exists(MapFolder.ShippedPathOf(name));
            if ((exists || shadows) && NameValueCollection["overwrite"] != "1") { MapFolder.Write(Output, "<Exists/>"); return; }
            Directory.CreateDirectory(MapFolder.EditorFolder);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, text);
            if (exists) File.Replace(temp, path, null);
            else File.Move(temp, path);
            log.InfoFormat("Map {0} {1} by account {2} ({3} x {4}, {5} bytes)", name, exists ? "replaced" : shadows ? "saved over the shipped map" : "saved", acc.AccountId, map.Width, map.Height, text.Length);
            MapFolder.Write(Output, "<Success/>");
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
