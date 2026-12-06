using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using db;

namespace server.map
{
    internal static class MapFolder
    {
        public const int Rank = 7;
        public const int MaxBytes = 32 * 1024 * 1024;
        public const long MaxUploadBytes = 3L * MaxBytes + 4096;
        private static readonly Regex ValidName = new Regex(@"^[A-Za-z0-9_-]{1,40}$");

        public static string Folder
        {
            get { return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Program.Settings.GetValue("mapsFolder", "maps"))); }
        }

        public static string EditorFolder
        {
            get { return Path.GetFullPath(Path.Combine(Folder, Program.Settings.GetValue("editorMapsFolder", "editor"))); }
        }

        public static bool IsValidName(string name) { return name != null && ValidName.IsMatch(name); }

        public static string EditorPathOf(string name) { return Path.Combine(EditorFolder, name + ".jm"); }

        public static string ShippedPathOf(string name) { return Path.Combine(Folder, name + ".jm"); }

        public static string PathOf(string name)
        {
            string p = EditorPathOf(name);
            if (File.Exists(p)) return p;
            p = ShippedPathOf(name);
            return File.Exists(p) ? p : null;
        }

        public static Account Mapper(Database db, Func<Database, Account> resolve, Stream output)
        {
            var acc = resolve(db);
            string error = acc == null ? "Account credentials not valid" : acc.Rank < Rank ? "The map editor needs rank 7" : null;
            if (error == null) return acc;
            Write(output, "<Error>" + error + "</Error>");
            return null;
        }

        public static void Write(Stream output, string text)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            output.Write(bytes, 0, bytes.Length);
        }

        public static string Escape(string text) { return System.Security.SecurityElement.Escape(text ?? ""); }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
