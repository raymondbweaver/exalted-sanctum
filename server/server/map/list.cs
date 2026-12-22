using System;
using System.IO;
using System.Linq;
using System.Text;
using db;

namespace server.map
{
    [HttpUrlRequest("/map/list")]
    internal class list : RequestHandler
    {
        protected override void HandleRequest()
        {
            using (var db = new Database(Program.Settings.GetValue("conn")))
                if (MapFolder.Mapper(db, ResolveAccountRow, Output) == null) return;
            var sb = new StringBuilder("<Maps>");
            var files = new System.Collections.Generic.Dictionary<string, FileInfo>(StringComparer.OrdinalIgnoreCase);
            foreach (var folder in new[] { MapFolder.EditorFolder, MapFolder.Folder })
                if (Directory.Exists(folder))
                    foreach (var f in Directory.GetFiles(folder, "*.jm"))
                    {
                        string n = Path.GetFileNameWithoutExtension(f);
                        if (MapFolder.IsValidName(n) && !files.ContainsKey(n)) files[n] = new FileInfo(f);
                    }
            foreach (var pair in files.OrderBy(f => f.Key, StringComparer.OrdinalIgnoreCase))
                {
                    var file = pair.Value;
                    string name = pair.Key;
                    long when = (long)(file.LastWriteTimeUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                    sb.AppendFormat("<Map name=\"{0}\" bytes=\"{1}\" time=\"{2}\"/>", MapFolder.Escape(name), file.Length, when);
                }
            sb.Append("</Maps>");
            MapFolder.Write(Output, sb.ToString());
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
