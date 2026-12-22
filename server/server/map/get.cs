using System.IO;
using db;

namespace server.map
{
    [HttpUrlRequest("/map/get")]
    internal class get : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
                if (MapFolder.Mapper(db, ResolveAccountRow, Output) == null) return;
            string name = NameValueCollection["name"];
            if (!MapFolder.IsValidName(name)) { MapFolder.Write(Output, "<Error>" + MapFolder.NameRule + "</Error>"); return; }
            string path = MapFolder.PathOf(name);
            if (path == null) { MapFolder.Write(Output, "<Error>There is no map called " + name + "</Error>"); return; }
            MapFolder.Write(Output, File.ReadAllText(path));
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
