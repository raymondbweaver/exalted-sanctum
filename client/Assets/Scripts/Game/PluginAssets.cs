using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    public static class PluginAssets
    {
        private static volatile Dictionary<string, string> files = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static PluginContent source;

        public static string Revision { get; private set; } = "";
        public static string Problem { get; private set; }

        public static bool Owns(string path) { return path != null && path.StartsWith(ContentCatalog.Root, StringComparison.OrdinalIgnoreCase); }

        public static bool IsObject(int type) { return type >= ContentCatalog.FirstObject && type <= ContentCatalog.LastObject; }
        public static bool IsGround(int type) { return type >= ContentCatalog.FirstGround && type <= ContentCatalog.LastGround; }
        public static bool IsNamed(string name) { return name != null && name.IndexOf(':') > 0; }

        public static byte[] Read(string path)
        {
            var place = FileOf(path);
            if (place == null) throw new FileNotFoundException("Not in the server's content: " + path, path);
            return source.Read(place);
        }

        public static string FileOf(string path)
        {
            string file;
            return files.TryGetValue(path, out file) ? file : null;
        }

        internal static void Mount(PluginContent set)
        {
            Problem = ProblemOf(set);
            source = set;
            files = Placed(set, true, new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            Revision = set.Revision;
        }

        internal static void MountMedia(PluginContent set) { files = Placed(set, false, new Dictionary<string, string>(files, StringComparer.OrdinalIgnoreCase)); }

        internal static string ProblemOf(PluginContent set)
        {
            if (set.Outcome != ContentSync.Outcome.Refused && set.Outcome != ContentSync.Outcome.Failed) return null;
            return "The server's new content could not be loaded: " + set.Error + (Offload.NoThreads ? ". Load the page again." : ". Start the game again; if that does not help, update it with the launcher.");
        }

        private static Dictionary<string, string> Placed(PluginContent set, bool core, Dictionary<string, string> into)
        {
            if (set.Catalog == null) return into;
            foreach (var f in set.Catalog.Files)
            {
                if (f.Core != core) continue;
                var place = set.PlaceOf(f);
                if (place != null) into[f.Path] = place;
            }
            return into;
        }

        private static readonly HashSet<AudioClip> clips = new HashSet<AudioClip>();

        internal static bool Release(AudioClip clip) { return clip != null && clips.Remove(clip); }

        internal static IEnumerator LoadSound(string path, bool stream, Action<AudioClip, string> done)
        {
            string file = FileOf(path), url = null;
            var from = source;
            if (file != null) yield return from.SoundUrl(file, u => url = u);
            if (url == null) { done(null, "not in the server's content"); yield break; }
            var type = AssetFiles.TypeOf(path);
            if (Offload.NoThreads && type == AudioType.OGGVORBIS) type = AudioType.MPEG;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(url, type))
            {
                if (stream && !Offload.NoThreads) ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
                yield return req.SendWebRequest();
                var clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                if (clip != null) clips.Add(clip);
                done(clip, req.error);
            }
            from.Free(url);
        }

        internal static string[] AndDefinitions(string[] own)
        {
            var all = new List<string>(own);
            foreach (var p in Under("data/", ".xml")) all.Add(p);
            return all.ToArray();
        }

        private static List<string> Under(string folder, string extension)
        {
            var found = new List<string>();
            foreach (var p in files.Keys)
            {
                int inside = p.IndexOf('/', ContentCatalog.Root.Length) + 1;
                if (inside > 0 && string.CompareOrdinal(p, inside, folder, 0, folder.Length) == 0 && p.EndsWith(extension, StringComparison.Ordinal)) found.Add(p);
            }
            found.Sort(StringComparer.Ordinal);
            return found;
        }

        private static string PluginOf(string path) { return path.Substring(ContentCatalog.Root.Length, path.IndexOf('/', ContentCatalog.Root.Length) - ContentCatalog.Root.Length); }

        internal static List<SheetDef> Sheets()
        {
            var found = new List<SheetDef>();
            foreach (var p in Under("sheets/", "sheets.json"))
            {
                string id = PluginOf(p), own = ContentCatalog.Root + id + "/sheets/";
                try
                {
                    foreach (var d in JsonUtility.FromJson<SheetList>("{\"items\":" + AssetFiles.ReadText(p) + "}").items)
                    {
                        bool sound = d.name != null && d.name.StartsWith(id + ":", StringComparison.Ordinal) && d.cellW > 0 && d.cellH > 0 && Picture(d.file, own) && (string.IsNullOrEmpty(d.mask) || Picture(d.mask, own));
                        if (sound) found.Add(d); else Debug.LogWarning("[content] the sheet \"" + d.name + "\" of " + p + " is not used");
                    }
                }
                catch (Exception e) { Debug.LogWarning("[content] " + p + " is not used: " + e.Message); }
            }
            return found;
        }

        private static bool Picture(string file, string folder) { return !string.IsNullOrEmpty(file) && file.StartsWith(folder, StringComparison.Ordinal) && FileOf(file) != null; }

        internal static List<KeyValuePair<string, string>> Sounds(bool music)
        {
            var found = new List<KeyValuePair<string, string>>();
            string folder = music ? "audio/music/" : "audio/sfx/";
            foreach (var p in Under(folder, ""))
            {
                string name = p.Substring(p.IndexOf('/', ContentCatalog.Root.Length) + 1 + folder.Length);
                found.Add(new KeyValuePair<string, string>((PluginOf(p) + ":" + name.Substring(0, name.Length - Path.GetExtension(name).Length)).ToLowerInvariant(), p));
            }
            return found;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
