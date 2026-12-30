using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    public sealed class PluginRefusedException : Exception
    {
        public PluginRefusedException(string message) : base(message) { }

        internal object Where;
        internal int Line, Column;
        internal bool Follows;
        internal readonly List<string> Names = new List<string>();

        internal PluginRefusedException At(object where, int line = 0, int column = 0) { Where = where; Line = line; Column = column; return this; }
        internal PluginRefusedException About(string kind, string name) { Names.Add(kind + "|" + name); return this; }
    }

    internal sealed class PluginFiles
    {
        public const int MaxFiles = 2000;
        public const long MaxBytes = 256L << 20;

        private readonly Dictionary<string, byte[]> files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        private long total;

        public List<string> Paths { get { return files.Keys.OrderBy(p => p, StringComparer.Ordinal).ToList(); } }

        public bool Has(string path) { return files.ContainsKey(path); }

        public byte[] Read(string path)
        {
            byte[] bytes;
            if (!files.TryGetValue(path, out bytes)) throw new PluginRefusedException("there is no " + path);
            if (bytes == null) throw new InvalidOperationException(path + " is not a file the server reads");
            return bytes;
        }

        private static bool IsRead(string path)
        {
            string p = path.ToLowerInvariant();
            return p == "plugin.json" || p.StartsWith("server/data/") || p.StartsWith("client/") || p.StartsWith("server/maps/") || p.StartsWith("server/worlds/") || p.StartsWith("server/encounters/");
        }

        private void Add(string path, long length, Func<Stream> open)
        {
            if (files.ContainsKey(path)) throw new PluginRefusedException("it holds " + path + " twice");
            if (files.Count >= MaxFiles) throw new PluginRefusedException("it holds more than " + MaxFiles + " files");
            total += length;
            if (length < 0 || total > MaxBytes) throw new PluginRefusedException("it is bigger than " + (MaxBytes >> 20) + " MB");
            if (length > ContentCatalog.MaxFile && path.StartsWith("client/", StringComparison.OrdinalIgnoreCase))
                throw new PluginRefusedException(path + " is bigger than the " + (ContentCatalog.MaxFile >> 20) + " MB of a client's file");
            files[path] = IsRead(path) ? ReadAll(path, length, open) : null;
        }

        private static byte[] ReadAll(string path, long length, Func<Stream> open)
        {
            var bytes = new byte[length];
            using (var stream = open())
            {
                int got = 0, n;
                while (got < bytes.Length && (n = stream.Read(bytes, got, bytes.Length - got)) > 0) got += n;
                if (got < bytes.Length || stream.ReadByte() >= 0) throw new PluginRefusedException(path + " is not as long as it says");
            }
            return bytes;
        }

        public static PluginFiles FromFolder(string folder)
        {
            var result = new PluginFiles();
            var root = new DirectoryInfo(folder);
            if (IsLink(root)) throw new PluginRefusedException("its folder is a link");
            result.AddFolder(root, "");
            return result;
        }

        private static bool IsLink(FileSystemInfo f) { return (f.Attributes & FileAttributes.ReparsePoint) != 0; }

        private void AddFolder(DirectoryInfo folder, string prefix)
        {
            foreach (var f in folder.GetFileSystemInfos().OrderBy(f => f.Name, StringComparer.Ordinal))
            {
                if (f.Name.StartsWith(".")) continue;
                if (IsLink(f)) throw new PluginRefusedException(prefix + f.Name + " is a link");
                var sub = f as DirectoryInfo;
                if (sub != null) { AddFolder(sub, prefix + f.Name + "/"); continue; }
                var file = (FileInfo)f;
                Add(prefix + f.Name, file.Length, file.OpenRead);
            }
        }

        public static PluginFiles FromZip(string path, string id)
        {
            var result = new PluginFiles();
            try
            {
                using (var stream = File.OpenRead(path))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    if (zip.Entries.Count > MaxFiles * 2) throw new PluginRefusedException("it holds more than " + MaxFiles + " files");
                    foreach (var e in zip.Entries) CheckName(e);
                    var entries = zip.Entries.Where(e => !e.FullName.EndsWith("/")).ToList();
                    string wrap = id + "/";
                    int skip = entries.Count > 0 && entries.All(e => e.FullName.StartsWith(wrap, StringComparison.OrdinalIgnoreCase)) ? wrap.Length : 0;
                    foreach (var e in entries)
                    {
                        var entry = e;
                        result.Add(e.FullName.Substring(skip), e.Length, entry.Open);
                    }
                }
            }
            catch (InvalidDataException e) { throw new PluginRefusedException("the zip is damaged: " + e.Message); }
            return result;
        }

        private static void CheckName(ZipArchiveEntry e)
        {
            string name = e.FullName;
            var parts = (name.EndsWith("/") ? name.Substring(0, name.Length - 1) : name).Split('/');
            if (name.IndexOf('\\') >= 0 || name.IndexOf(':') >= 0 || name.Any(char.IsControl) || parts.Any(p => p.Trim(' ', '.').Length == 0))
                throw new PluginRefusedException("the zip holds a path that is not allowed: \"" + new string(name.Where(c => !char.IsControl(c)).ToArray()) + "\"");
            if (((e.ExternalAttributes >> 16) & 0xF000) == 0xA000) throw new PluginRefusedException("the zip holds a link: " + name);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
