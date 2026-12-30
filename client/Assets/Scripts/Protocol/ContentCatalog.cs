using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    [DataContract] public sealed class ContentFile
    {
        [DataMember(Name = "path", Order = 0)] public string Path = "";
        [DataMember(Name = "sha256", Order = 1)] public string Sha256 = "";
        [DataMember(Name = "size", Order = 2)] public long Size;
        [DataMember(Name = "part", Order = 3)] public string Part = "";

        public bool Core { get { return Part == ContentCatalog.Core; } }

        public string Wrong(byte[] bytes)
        {
            return bytes.Length != Size ? "it came cut short (" + bytes.Length + " of " + Size + " bytes)"
                : ContentCatalog.HashOf(bytes) != Sha256 ? "its hash is wrong" : ContentCatalog.WrongBytes(Path, bytes);
        }
    }

    [DataContract] public sealed class ContentCatalog
    {
        public const int FormatNumber = 1;
        public const string Core = "core", Media = "media";
        public const string Root = "plugins/";
        public const string Route = "/api/v1/content", FileRoute = "/downloads/content/";
        public static readonly string[] Features = { "content.1", PluginEffectRules.Feature, PluginEffectRules.ThrowFeature, ShotCover.Feature, GroundSlip.Feature, PluginLookRules.Feature, PluginPanelRules.Feature,
            PluginBeneathRules.Feature, ShotCover.SeenFeature, PluginPanelRules.PictureFeature, PluginTrailRules.Feature, PluginBeneathRules.MoreFeature };

        public const long MaxFile = 8L << 20, MaxPlugin = 32L << 20, MaxAll = 64L << 20, MaxDefinitions = 4L << 20;
        public const int MaxFiles = 500, MaxAllFiles = 4000, MaxPicture = 2048;
        public const int FirstObject = 0xEA80, LastObject = 0xF07F, FirstGround = 0xE700, LastGround = 0xFCFF;

        [DataMember(Name = "format", Order = 0)] public int Format = FormatNumber;
        [DataMember(Name = "revision", Order = 1)] public string Revision = "";
        [DataMember(Name = "needs", Order = 2)] public List<string> Needs = new List<string>();
        [DataMember(Name = "files", Order = 3)] public List<ContentFile> Files = new List<ContentFile>();

        public bool Empty { get { return Files == null || Files.Count == 0; } }

        public string MakeRevision()
        {
            if (Files.Count == 0) return "";
            var text = new StringBuilder().Append(Format).Append('\n');
            foreach (var n in Needs) text.Append(n).Append('\n');
            foreach (var f in Files) text.Append(f.Path).Append('|').Append(f.Sha256).Append('|').Append(f.Size).Append('|').Append(f.Part).Append('\n');
            return HashOf(Encoding.UTF8.GetBytes(text.ToString()));
        }

        public static string HashOf(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(bytes));
        }

        public static string HashOf(Stream stream)
        {
            using (var sha = SHA256.Create()) return Hex(sha.ComputeHash(stream));
        }

        internal static string Hex(byte[] hash)
        {
            var text = new StringBuilder(hash.Length * 2);
            foreach (var b in hash) text.Append(b.ToString("x2"));
            return text.ToString();
        }

        public static bool IsHash(string s)
        {
            if (s == null || s.Length != 64) return false;
            foreach (char c in s) if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false;
            return true;
        }

        public static string PartOf(string path)
        {
            if (!PlainPath(path)) return null;
            string p = path.ToLowerInvariant();
            if (p.StartsWith("data/") && p.EndsWith(".xml")) return Core;
            if (p == "sheets/sheets.json") return Core;
            if (p.StartsWith("sheets/") && p.EndsWith(".png")) return Core;
            if ((p.StartsWith("audio/sfx/") || p.StartsWith("audio/music/")) && (p.EndsWith(".ogg") || p.EndsWith(".wav"))) return Media;
            return null;
        }

        private static bool PlainPath(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > 160) return false;
            foreach (var name in path.Split('/'))
            {
                if (name.Length == 0 || name[0] == '.' || name[0] == ' ' || name[name.Length - 1] == '.' || name[name.Length - 1] == ' ') return false;
                foreach (char c in name)
                    if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_' || c == '.' || c == ' ')) return false;
            }
            return true;
        }

        public static string WrongBytes(string path, byte[] b)
        {
            string p = path.ToLowerInvariant();
            if (p.EndsWith(".png"))
            {
                if (b.Length < 33 || b[0] != 0x89 || b[1] != 'P' || b[2] != 'N' || b[3] != 'G' || b[12] != 'I' || b[13] != 'H' || b[14] != 'D' || b[15] != 'R') return "it is not a PNG";
                long w = (long)b[16] << 24 | (long)b[17] << 16 | (long)b[18] << 8 | b[19], h = (long)b[20] << 24 | (long)b[21] << 16 | (long)b[22] << 8 | b[23];
                if (w < 1 || h < 1 || w > MaxPicture || h > MaxPicture) return "it is " + w + " x " + h + ", and a picture may be " + MaxPicture + " x " + MaxPicture;
            }
            else if (p.EndsWith(".ogg")) { if (!Starts(b, "OggS")) return "it is not an OGG"; }
            else if (p.EndsWith(".wav")) { if (!Starts(b, "RIFF")) return "it is not a WAV"; }
            return null;
        }

        private static bool Starts(byte[] b, string mark)
        {
            if (b.Length < 44) return false;
            for (int i = 0; i < mark.Length; i++) if (b[i] != mark[i]) return false;
            return true;
        }

        public string Wrong()
        {
            if (Format != FormatNumber) return "its format is " + Format;
            if (Files == null || Needs == null) return "it is not whole";
            if (Files.Count > MaxAllFiles) return "it names " + Files.Count + " files";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long all = 0;
            foreach (var f in Files)
            {
                if (f == null || f.Path == null || !f.Path.StartsWith(Root, StringComparison.Ordinal)) return "a file of it is not under " + Root;
                int slash = f.Path.IndexOf('/', Root.Length);
                string part = slash > Root.Length && PlainPath(f.Path) ? PartOf(f.Path.Substring(slash + 1)) : null;
                if (part == null || part != f.Part) return "it names a file no client takes";
                if (!IsHash(f.Sha256)) return f.Path + " has no hash";
                if (f.Size < 1 || f.Size > MaxFile) return f.Path + " has the size " + f.Size;
                if (!seen.Add(f.Path)) return f.Path + " is in it twice";
                all += f.Size;
            }
            if (all > MaxAll) return "its files are " + all + " bytes";
            return Revision == MakeRevision() ? null : "its revision is not its own";
        }

        public string Lacks()
        {
            foreach (var n in Needs) if (Array.IndexOf(Features, n) < 0) return n ?? "?";
            return null;
        }

        public byte[] ToJson()
        {
            using (var s = new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(ContentCatalog)).WriteObject(s, this);
                return s.ToArray();
            }
        }

        public static ContentCatalog FromJson(byte[] json)
        {
            using (var s = new MemoryStream(json))
            {
                var c = (ContentCatalog)new DataContractJsonSerializer(typeof(ContentCatalog)).ReadObject(s);
                if (c == null) throw new SerializationException("no catalog");
                if (c.Revision == null) c.Revision = "";
                return c;
            }
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
