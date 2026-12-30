using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    public static class AssetFiles
    {
        public static string ReadText(string path) { return Text(ReadBytes(path)); }

        public static string Text(byte[] bytes)
        {
            using (var r = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true)) return r.ReadToEnd();
        }

        public static string[] ReadLines(string path)
        {
            var lines = new List<string>();
            using (var r = new StringReader(ReadText(path))) { string line; while ((line = r.ReadLine()) != null) lines.Add(line); }
            return lines.ToArray();
        }

        internal static AudioType TypeOf(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav": return AudioType.WAV;
                case ".ogg": return AudioType.OGGVORBIS;
                case ".mp3": return AudioType.MPEG;
            }
            return AudioType.UNKNOWN;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        public const string Source = "the web archive";

        private static System.Collections.Generic.Dictionary<string, byte[]> files;
        private static List<string> index;

        private static string Key(string path) { return path.Replace('\\', '/').TrimStart('/').ToLowerInvariant(); }
        private static string Url(string path) { return Application.streamingAssetsPath + "/" + path.Replace('\\', '/').TrimStart('/'); }

        public static string LoadError;

        public static IEnumerator Load(Action<float> progress)
        {
            if (files != null) yield break;
            using (var req = UnityWebRequest.Get(Url(WebArchive.FileName)))
            {
                var op = req.SendWebRequest();
                while (!op.isDone) { progress(req.downloadProgress); yield return null; }
                List<KeyValuePair<string, byte[]>> list = null;
                try
                {
                    if (req.result != UnityWebRequest.Result.Success) throw new IOException(req.error);
                    list = WebArchive.Read(req.downloadHandler.data);
                }
                catch (Exception e) { LoadError = "Could not download the game's files (" + req.url + "): " + e.Message; Debug.LogError(LoadError); yield break; }
                files = new System.Collections.Generic.Dictionary<string, byte[]>(list.Count);
                index = new List<string>(list.Count);
                foreach (var f in list) if (!files.ContainsKey(Key(f.Key))) { files[Key(f.Key)] = f.Value; index.Add(f.Key); }
                Debug.Log("Assets: " + index.Count + " files from " + req.url + " (" + req.downloadedBytes / 1024 / 1024 + " MB)");
            }
        }

        public static bool Exists(string path) { return PluginAssets.Owns(path) ? PluginAssets.FileOf(path) != null : files != null && files.ContainsKey(Key(path)); }

        public static byte[] ReadBytes(string path)
        {
            if (PluginAssets.Owns(path)) return PluginAssets.Read(path);
            byte[] bytes;
            if (files == null || !files.TryGetValue(Key(path), out bytes) || bytes == null) throw new FileNotFoundException("Not in the web archive: " + path, path);
            return bytes;
        }

        public static string PlainPath(string path) { return null; }

        public static string[] List(string folder, string extension, bool recursive)
        {
            if (index == null) return new string[0];
            var start = Key(folder) + "/";
            var found = new List<string>();
            foreach (var p in index)
            {
                var key = Key(p);
                if (!key.StartsWith(start) || !key.EndsWith(extension.ToLowerInvariant())) continue;
                if (!recursive && key.IndexOf('/', start.Length) >= 0) continue;
                found.Add(folder + p.Substring(folder.Length));
            }
            return found.ToArray();
        }

        public static IEnumerator LoadAudio(string path, bool stream, Action<AudioClip, string> done)
        {
            if (PluginAssets.Owns(path)) { yield return PluginAssets.LoadSound(path, stream, done); yield break; }
            var type = TypeOf(path);
            if (type == AudioType.OGGVORBIS) type = AudioType.MPEG;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(Url(path), type))
            {
                yield return req.SendWebRequest();
                var clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                done(clip, req.error);
            }
        }

        public static void Release(AudioClip clip) { PluginAssets.Release(clip); if (clip != null) UnityEngine.Object.Destroy(clip); }
#elif !EXALTEDSANCTUM_DEPLOY
        public const string Source = "StreamingAssets";

        private static string Full(string path) { return Path.Combine(Application.streamingAssetsPath, path); }

        public static bool Exists(string path) { return PluginAssets.Owns(path) ? PluginAssets.FileOf(path) != null : File.Exists(Full(path)); }

        public static byte[] ReadBytes(string path) { return PluginAssets.Owns(path) ? PluginAssets.Read(path) : File.ReadAllBytes(Full(path)); }

        public static string PlainPath(string path) { return PluginAssets.Owns(path) ? PluginAssets.FileOf(path) : Full(path); }

        public static string[] List(string folder, string extension, bool recursive)
        {
            var dir = Full(folder);
            if (!Directory.Exists(dir)) return new string[0];
            var files = Directory.GetFiles(dir, "*" + extension, recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly);
            for (int i = 0; i < files.Length; i++) files[i] = folder + "/" + files[i].Substring(dir.Length + 1).Replace('\\', '/');
            return files;
        }

        public static IEnumerator LoadAudio(string path, bool stream, Action<AudioClip, string> done)
        {
            if (PluginAssets.Owns(path)) { yield return PluginAssets.LoadSound(path, stream, done); yield break; }
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(Full(path)).AbsoluteUri, TypeOf(path)))
            {
                if (stream) ((DownloadHandlerAudioClip)req.downloadHandler).streamAudio = true;
                yield return req.SendWebRequest();
                var clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                done(clip, req.error);
            }
        }

        public static void Release(AudioClip clip) { PluginAssets.Release(clip); if (clip != null) UnityEngine.Object.Destroy(clip); }
#else
        public const string Source = "packs";

        private static AssetBundle files, sfx, music;
        private static List<string> index;
        private static HashSet<string> present;

        private static string Key(string path) { return path.Replace('\\', '/').TrimStart('/').ToLowerInvariant(); }

        private static void Open()
        {
            if (index != null) return;
            files = PackStream.Load("files.pak");
            sfx = PackStream.Load("sfx.pak");
            music = PackStream.Load("music.pak");
            index = new List<string>();
            present = new HashSet<string>();
            var list = files != null ? files.LoadAsset<TextAsset>(PackCipher.IndexName) : null;
            if (list == null) { Debug.LogError("The client's packs are missing or damaged: " + Application.streamingAssetsPath); return; }
            foreach (var line in list.text.Split('\n'))
            {
                var p = line.Trim('\r');
                if (p.Length > 0 && present.Add(Key(p))) index.Add(p);
            }
            Resources.UnloadAsset(list);
            Debug.Log("Assets: " + index.Count + " files from the packs in " + Application.streamingAssetsPath);
        }

        private static AssetBundle PackOf(string key)
        {
            return key.StartsWith("audio/sfx/") ? sfx : key.StartsWith("audio/music/") ? music : files;
        }

        public static bool Exists(string path) { if (PluginAssets.Owns(path)) return PluginAssets.FileOf(path) != null; Open(); return present.Contains(Key(path)); }

        public static string PlainPath(string path) { return PluginAssets.Owns(path) ? PluginAssets.FileOf(path) : null; }

        public static byte[] ReadBytes(string path)
        {
            if (PluginAssets.Owns(path)) return PluginAssets.Read(path);
            Open();
            var key = Key(path);
            var asset = present.Contains(key) && files != null ? files.LoadAsset<TextAsset>(key) : null;
            if (asset == null) throw new FileNotFoundException("Not in the client's packs: " + path, path);
            var bytes = asset.bytes;
            Resources.UnloadAsset(asset);
            return bytes;
        }

        public static string[] List(string folder, string extension, bool recursive)
        {
            Open();
            var start = Key(folder) + "/";
            var found = new List<string>();
            foreach (var p in index)
            {
                var key = Key(p);
                if (!key.StartsWith(start) || !key.EndsWith(extension.ToLowerInvariant())) continue;
                if (!recursive && key.IndexOf('/', start.Length) >= 0) continue;
                found.Add(folder + p.Substring(folder.Length));
            }
            return found.ToArray();
        }

        public static IEnumerator LoadAudio(string path, bool stream, Action<AudioClip, string> done)
        {
            if (PluginAssets.Owns(path)) { yield return PluginAssets.LoadSound(path, stream, done); yield break; }
            Open();
            var key = Key(path);
            var pack = PackOf(key);
            if (pack == null || !present.Contains(key)) { done(null, "not in the client's packs"); yield break; }
            var req = pack.LoadAssetAsync<AudioClip>(key);
            yield return req;
            var clip = req.asset as AudioClip;
            if (clip != null && !stream && clip.loadState != AudioDataLoadState.Loaded)
            {
                clip.LoadAudioData();
                while (clip.loadState == AudioDataLoadState.Loading) yield return null;
            }
            done(clip, clip == null ? "not an audio clip in its pack" : null);
        }

        public static void Release(AudioClip clip) { if (PluginAssets.Release(clip)) UnityEngine.Object.Destroy(clip); }
#endif
    }

    public static class WebArchive
    {
        public const string FileName = "web-files.bin.gz";
        private const string Magic = "ESWEB1";

        public static void Write(Stream output, IList<KeyValuePair<string, byte[]>> entries)
        {
            var w = new BinaryWriter(output, Encoding.UTF8);
            w.Write(Encoding.ASCII.GetBytes(Magic));
            w.Write(entries.Count);
            foreach (var e in entries)
            {
                var name = Encoding.UTF8.GetBytes(e.Key);
                w.Write(name.Length); w.Write(name);
                w.Write(e.Value == null ? -1 : e.Value.Length);
                if (e.Value != null) w.Write(e.Value);
            }
            w.Flush();
        }

        public static List<KeyValuePair<string, byte[]>> Read(byte[] data)
        {
            if (data == null || data.Length < 10 || Encoding.ASCII.GetString(data, 0, Magic.Length) != Magic)
                throw new InvalidDataException(data != null && data.Length > 1 && data[0] == 0x1f && data[1] == 0x8b
                    ? "The web archive came gzip-compressed without Content-Encoding: the server must send .gz files with Content-Encoding: gzip"
                    : "Not a web archive (" + (data == null ? 0 : data.Length) + " bytes)");
            var r = new BinaryReader(new MemoryStream(data, Magic.Length, data.Length - Magic.Length, false), Encoding.UTF8);
            int count = r.ReadInt32();
            var list = new List<KeyValuePair<string, byte[]>>(count);
            for (int i = 0; i < count; i++)
            {
                var name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
                int length = r.ReadInt32();
                list.Add(new KeyValuePair<string, byte[]>(name, length < 0 ? null : r.ReadBytes(length)));
            }
            return list;
        }
    }

    public static class PackCipher
    {
        public const string IndexName = "index";
        private const ulong Key = 0x5EC7A3D1B26F4E09UL;

        public static void Apply(byte[] buffer, int offset, int count, long position)
        {
            long block = position >> 3;
            int shift = (int)(position & 7) * 8;
            ulong word = Mix(block);
            for (int i = 0; i < count; i++)
            {
                buffer[offset + i] ^= (byte)(word >> shift);
                shift += 8;
                if (shift == 64) { shift = 0; word = Mix(++block); }
            }
        }

        private static ulong Mix(long block)
        {
            ulong x = (ulong)block * 0x9E3779B97F4A7C15UL + Key;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }

#if EXALTEDSANCTUM_DEPLOY
    internal sealed class PackStream : Stream
    {
        private readonly FileStream file;
        private readonly object gate = new object();
        private long position;
        private static readonly List<PackStream> open = new List<PackStream>();

        private PackStream(string path) { file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16); }

        public static AssetBundle Load(string name)
        {
            var path = Path.Combine(Application.streamingAssetsPath, name);
            if (!File.Exists(path)) { Debug.LogError("Missing pack " + path); return null; }
            var s = new PackStream(path);
            open.Add(s);
            var bundle = AssetBundle.LoadFromStream(s);
            if (bundle == null) Debug.LogError("Could not open pack " + path);
            return bundle;
        }

        public override bool CanRead { get { return true; } }
        public override bool CanSeek { get { return true; } }
        public override bool CanWrite { get { return false; } }
        public override long Length { get { return file.Length; } }
        public override long Position { get { lock (gate) return position; } set { lock (gate) position = value; } }

        public override int Read(byte[] buffer, int offset, int count)
        {
            lock (gate)
            {
                if (file.Position != position) file.Position = position;
                int n = file.Read(buffer, offset, count);
                PackCipher.Apply(buffer, offset, n, position);
                position += n;
                return n;
            }
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            lock (gate)
            {
                position = origin == SeekOrigin.Begin ? offset : origin == SeekOrigin.Current ? position + offset : file.Length + offset;
                return position;
            }
        }

        public override void Flush() { }
        protected override void Dispose(bool disposing) { if (disposing) file.Dispose(); base.Dispose(disposing); }
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
    }
#endif
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
