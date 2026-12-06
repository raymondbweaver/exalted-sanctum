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
                if (MapFolder.Mapper(db, ResolveAccount, Output) == null) return;
            string name = NameValueCollection["name"];
            if (!MapFolder.IsValidName(name)) { MapFolder.Write(Output, "<Error>A map name has only letters, digits, - and _</Error>"); return; }
            string path = MapFolder.PathOf(name);
            if (path == null) { MapFolder.Write(Output, "<Error>There is no map called " + name + "</Error>"); return; }
            MapFolder.Write(Output, File.ReadAllText(path));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
