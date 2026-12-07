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

        private static AudioType TypeOf(string path)
        {
            switch (Path.GetExtension(path).ToLowerInvariant())
            {
                case ".wav": return AudioType.WAV;
                case ".ogg": return AudioType.OGGVORBIS;
                case ".mp3": return AudioType.MPEG;
            }
            return AudioType.UNKNOWN;
        }

#if !EXALTEDSANCTUM_DEPLOY
        public const string Source = "StreamingAssets";

        private static string Full(string path) { return Path.Combine(Application.streamingAssetsPath, path); }

        public static bool Exists(string path) { return File.Exists(Full(path)); }

        public static byte[] ReadBytes(string path) { return File.ReadAllBytes(Full(path)); }

        public static string PlainPath(string path) { return Full(path); }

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
            using (var req = UnityWebRequestMultimedia.GetAudioClip(new Uri(Full(path)).AbsoluteUri, TypeOf(path)))
            {
                if (stream) ((DownloadHandlerAudioClip)req.downloadHandler).compressed = true;
                yield return req.SendWebRequest();
                var clip = req.result == UnityWebRequest.Result.Success ? DownloadHandlerAudioClip.GetContent(req) : null;
                done(clip, req.error);
            }
        }

        public static void Release(AudioClip clip) { if (clip != null) UnityEngine.Object.Destroy(clip); }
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

        public static bool Exists(string path) { Open(); return present.Contains(Key(path)); }

        public static string PlainPath(string path) { return null; }

        public static byte[] ReadBytes(string path)
        {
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

        public static void Release(AudioClip clip) { }
#endif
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
        public override void SetLength(long value) { throw new NotSupportedException(); }
        public override void Write(byte[] buffer, int offset, int count) { throw new NotSupportedException(); }
    }
#endif
}
// Last modified by raymond at 6:56 AM EST December 7th, 2026
