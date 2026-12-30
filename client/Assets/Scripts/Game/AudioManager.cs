using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    public sealed partial class AudioManager : MonoBehaviour
    {
        public const float DefaultMaster = 100f, DefaultMusic = 100f, DefaultSfx = 100f;
        private const float MusicLevel = 0.65f, FadeSeconds = 1.2f, FadePerSecond = MusicLevel / FadeSeconds;
        private const float SilenceLevel = 0.01f;
        private const int VoicesEach = 3;

        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>
        {
            { "monster/tress_death", "monster/trees_death" }, { "weapon/long", "weapon/long_sword" }, { "weapon/long sword", "weapon/long_sword" }
        };

        private static readonly Dictionary<string, int> Voices = new Dictionary<string, int>
        {
            { "daggerswing", 6 }, { "other_warp_done", 5 }, { "item_forge/forge_success", 1 }, { "fanfare_alert", 1 }, { "fanfare_death", 1 },
            { "fanfare_melody", 1 }, { "reroll_mods", 1 }, { "key_open", 1 }, { "keymod_reroll", 1 }, { "keymod_upgrade", 1 }, { "keymod_working", 1 },
            { "keyslot_lock", 1 }, { "keyslot_unlock", 1 }
        };

        public static readonly string[] InterfaceSounds =
        {
            "button_click", "error", "no_mana", "inventory_move_item", "use_potion", "loot_appears", "level_up", "death_screen", "char_select",
            "other_warp_done", "monster/default_hit", "monster/default_death"
        };

        public const float EntranceSoundDelay = 0.33f;

        public const float MapEntrySoundDelay = 0.20f;

        private static AudioManager instance;

        public static bool QuietClick;
        private static int clickFrame = -1;

        public static void Click()
        {
            if (!QuietClick) Play("button_click");
        }

        public static void PlayAfter(string name, float seconds, float volume = 1f)
        {
            if (instance != null) instance.StartCoroutine(instance.Later(name, seconds, volume));
        }

        private IEnumerator Later(string name, float seconds, float volume)
        {
            float until = Time.unscaledTime + seconds;
            while (Time.unscaledTime < until) yield return null;
            Play(name, volume);
        }

        public static void PlayAfterFrame(string name, float seconds)
        {
            if (instance != null) instance.StartCoroutine(instance.AfterFrame(name, seconds));
        }

        private IEnumerator AfterFrame(string name, float seconds)
        {
            yield return new WaitForEndOfFrame();
            float until = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < until) yield return null;
            Play(name);
        }

        private readonly Dictionary<string, string> sfxFiles = new Dictionary<string, string>();
        private readonly Dictionary<string, AudioClip> sfx = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, int> sfxStart = new Dictionary<string, int>();
        private int sfxTried;
        private readonly HashSet<string> reported = new HashSet<string>();
        private readonly Dictionary<string, string> musicFiles = new Dictionary<string, string>();
        private readonly Dictionary<string, string[]> musicMap = new Dictionary<string, string[]>();
        private readonly Dictionary<string, AudioSource[]> voices = new Dictionary<string, AudioSource[]>();

        private AudioSource musicIn, musicOut;
        private float levelIn, levelOut;
        private string musicKey;
        private string musicTrack = "";
        private int musicTicket;
        private int musicStarted;

        private void Awake()
        {
            instance = this;
            musicIn = NewSource(true); musicOut = NewSource(true);
            ScanFiles("Audio/sfx", sfxFiles);
            ScanFiles("Audio/music", musicFiles);
            ReadMusicMap("Audio/music-map.txt");
            StartCoroutine(LoadEffects());
        }

        private AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = loop; s.spatialBlend = 0f;
            return s;
        }

        private static void ScanFiles(string folder, Dictionary<string, string> into)
        {
            var files = AssetFiles.List(folder, "", true);
            if (files.Length == 0) { Debug.LogWarning("No audio folder: " + folder); return; }
            foreach (var file in files)
            {
                if (TypeOf(file) == AudioType.UNKNOWN) continue;
                var name = file.Substring(folder.Length + 1).Replace('\\', '/');
                into[name.Substring(0, name.Length - Path.GetExtension(name).Length).ToLowerInvariant()] = file;
            }
        }

        private static AudioType TypeOf(string file)
        {
            switch (Path.GetExtension(file).ToLowerInvariant())
            {
                case ".wav": return AudioType.WAV;
                case ".ogg": return AudioType.OGGVORBIS;
                case ".mp3": return AudioType.MPEG;
            }
            return AudioType.UNKNOWN;
        }

        private void ReadMusicMap(string file)
        {
            if (!AssetFiles.Exists(file)) return;
            foreach (var raw in AssetFiles.ReadLines(file))
            {
                var line = raw.Trim();
                int eq = line.IndexOf('=');
                if (line.Length == 0 || line[0] == '#' || eq <= 0) continue;
                var tracks = line.Substring(eq + 1).Split('|');
                for (int i = 0; i < tracks.Length; i++) tracks[i] = tracks[i].Trim();
                musicMap[line.Substring(0, eq).Trim().ToLowerInvariant()] = tracks;
            }
        }

        private IEnumerator LoadEffects()
        {
            var names = new List<string>(sfxFiles.Keys);
            names.Sort((a, b) => (a.Contains("/") ? 1 : 0).CompareTo(b.Contains("/") ? 1 : 0));
            var queue = new Queue<string>(names);
            int lanes = Offload.NoThreads ? 4 : 1, running = lanes;
            for (int i = 0; i < lanes; i++) StartCoroutine(LoadEffectLane(queue, () => running--));
            while (running > 0) yield return null;
            Debug.Log("Audio: " + sfx.Count + " of " + sfxFiles.Count + " sounds loaded, " + musicFiles.Count + " music tracks, from " + AssetFiles.Source + ".");
        }

        private IEnumerator LoadEffectLane(Queue<string> queue, Action done)
        {
            while (queue.Count > 0)
            {
                var name = queue.Dequeue();
                string file; int set = pluginSet;
                if (!sfxFiles.TryGetValue(name, out file)) continue;
                AudioClip clip = null; string error = null;
                yield return AssetFiles.LoadAudio(file, false, (c, e) => { clip = c; error = e; });
                sfxTried++;
                if (clip == null) { Debug.LogWarning("Could not load " + file + ": " + error); continue; }
                if (set != pluginSet && PluginAssets.IsNamed(name)) { AssetFiles.Release(clip); continue; }
                sfx[name] = clip;
                sfxStart[name] = FirstSound(clip);
            }
            done();
        }

        public static void AddPluginSounds()
        {
            if (instance == null) return;
            var queue = new Queue<string>();
            foreach (var s in PluginAssets.Sounds(false)) if (!instance.sfxFiles.ContainsKey(s.Key)) { instance.sfxFiles[s.Key] = s.Value; queue.Enqueue(s.Key); }
            foreach (var s in PluginAssets.Sounds(true)) if (!instance.musicFiles.ContainsKey(s.Key)) instance.musicFiles[s.Key] = s.Value;
            int count = queue.Count;
            if (count > 0) instance.StartCoroutine(instance.LoadEffectLane(queue, () => Debug.Log("Audio: the plugins' " + count + " sounds loaded")));
        }

        private int pluginSet;

        public static void DropPluginSounds()
        {
            if (instance == null) return;
            var a = instance;
            a.pluginSet++;
            foreach (var k in new List<string>(a.voices.Keys))
                if (PluginAssets.IsNamed(k)) { foreach (var v in a.voices[k]) { v.Stop(); v.clip = null; Destroy(v); } a.voices.Remove(k); }
            foreach (var k in new List<string>(a.sfxFiles.Keys))
            {
                AudioClip clip;
                if (!PluginAssets.IsNamed(k)) continue;
                if (a.sfx.TryGetValue(k, out clip)) { a.sfx.Remove(k); AssetFiles.Release(clip); }
                a.sfxFiles.Remove(k); a.sfxStart.Remove(k);
            }
            foreach (var k in new List<string>(a.musicFiles.Keys)) if (PluginAssets.IsNamed(k)) a.musicFiles.Remove(k);
            a.reported.RemoveWhere(PluginAssets.IsNamed);
            if (PluginAssets.IsNamed(a.musicTrack)) a.musicKey = a.musicTrack = "";
        }

        public static float EffectsProgress()
        {
            if (instance == null || instance.sfxFiles.Count == 0) return 1f;
            return Mathf.Clamp01((float)instance.sfxTried / instance.sfxFiles.Count);
        }

        private static int FirstSound(AudioClip clip)
        {
            if (Offload.NoThreads) return 0;
            var samples = new float[clip.samples * clip.channels];
            if (!clip.GetData(samples, 0)) return 0;
            for (int i = 0; i < samples.Length; i++) if (Mathf.Abs(samples[i]) > SilenceLevel) return i / clip.channels;
            return 0;
        }

        public static bool Play(string name, float volume = 1f, bool weapon = false)
        {
            return instance != null && instance.StartVoice(name, volume, weapon);
        }

        private static string Key(string name)
        {
            var key = name.Trim().ToLowerInvariant();
            string alias;
            return Aliases.TryGetValue(key, out alias) ? alias : key;
        }

        private static int VoicesFor(string key) { int n; return Voices.TryGetValue(key, out n) ? n : VoicesEach; }

        private bool StartVoice(string name, float volume, bool weapon)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (!Options.Bool("playSfx", true) || (weapon && !Options.Bool("weaponSounds", true))) return false;
            var key = Key(name);
            AudioClip clip;
            if (!sfx.TryGetValue(key, out clip))
            {
                if (!sfxFiles.ContainsKey(key) && reported.Add(key)) Debug.LogWarning("No sound file for \"" + name + "\"");
                return false;
            }
            if (key == "button_click")
            {
                if (clickFrame == Time.frameCount) return false;
                clickFrame = Time.frameCount;
            }

            AudioSource[] own;
            if (!voices.TryGetValue(key, out own))
            {
                own = new AudioSource[VoicesFor(key)];
                for (int i = 0; i < own.Length; i++) own[i] = NewSource(false);
                voices[key] = own;
            }
            AudioSource v = null;
            foreach (var s in own) if (!s.isPlaying) { v = s; break; }
            if (v == null) return false;
            v.clip = clip;
            v.timeSamples = sfxStart[key];
            v.volume = volume * Options.Float("sfx", DefaultSfx) / 100f;
            v.Play();
            return true;
        }

        public static bool PlayMusic(string name, string world = null)
        {
            return instance != null && instance.ChangeMusic(name, world);
        }

        private bool ChangeMusic(string name, string world)
        {
            var key = name + "|" + world;
            if (string.IsNullOrEmpty(name) || key == musicKey) return true;
            var track = Resolve(name, world);
            string file;
            if (!musicFiles.TryGetValue(track.ToLowerInvariant(), out file))
            {
                if (reported.Add("music:" + name)) Debug.LogWarning("No music file for \"" + name + "\"");
                return false;
            }
            musicKey = key;
            if (track.Equals(musicTrack, StringComparison.OrdinalIgnoreCase)) return true;
            musicTrack = track;
            StartCoroutine(LoadMusic(file, ++musicTicket));
            return true;
        }

        private string Resolve(string name, string world)
        {
            string[] tracks;
            if (!string.IsNullOrEmpty(world) && musicMap.TryGetValue("world:" + world.ToLowerInvariant(), out tracks)) return Pick(tracks);
            if (PluginAssets.IsNamed(name)) return name;
            name = name.Substring(name.LastIndexOf('/') + 1);
            return musicMap.TryGetValue(name.ToLowerInvariant(), out tracks) ? Pick(tracks) : name;
        }

        private static string Pick(string[] tracks) { return tracks[UnityEngine.Random.Range(0, tracks.Length)]; }

        private IEnumerator LoadMusic(string file, int ticket)
        {
            AudioClip clip = null; string error = null;
            yield return AssetFiles.LoadAudio(file, true, (c, e) => { clip = c; error = e; });
            if (clip == null || (clip.length < 1f && !Offload.NoThreads)) { Debug.LogWarning("Could not load " + file + ": " + error); yield break; }
            if (ticket == musicTicket) { Crossfade(clip); musicStarted = ticket; } else AssetFiles.Release(clip);
        }

        public const float DeathPitchSeconds = 2f, ResumePitchSeconds = 1f;
        private const float MinPitch = 0.01f;
        private float pitchFrom = 1f, pitchTo = 1f, pitchSeconds = 1f, pitchElapsed = 1f;

        public static void RampMusicPitch(float from, float to, float seconds)
        {
            if (instance == null) return;
            instance.pitchFrom = from; instance.pitchTo = to; instance.pitchSeconds = Mathf.Max(0.001f, seconds); instance.pitchElapsed = 0f;
            instance.ApplyPitch();
        }

        private float PitchNow() { return Mathf.Lerp(pitchFrom, pitchTo, Mathf.Clamp01(pitchElapsed / pitchSeconds)); }

        private void ApplyPitch()
        {
            float p = Mathf.Max(MinPitch, PitchNow());
            musicIn.pitch = p; musicOut.pitch = p;
        }

        private void Crossfade(AudioClip clip)
        {
            if (clip != null && pitchTo < 1f) { pitchFrom = pitchTo = 1f; pitchElapsed = pitchSeconds; ApplyPitch(); }
            Release(musicOut);
            var old = musicOut; musicOut = musicIn; musicIn = old;
            levelOut = levelIn; levelIn = 0f;
            if (clip != null) { musicIn.clip = clip; musicIn.volume = 0f; musicIn.Play(); }
        }

        private static void Release(AudioSource s)
        {
            s.Stop();
            if (s.clip != null) { AssetFiles.Release(s.clip); s.clip = null; }
        }

        private void Update()
        {
            float step = fadePerSecond * Time.unscaledDeltaTime;
            levelIn = Mathf.Min(MusicLevel, levelIn + step);
            levelOut = Mathf.Max(0f, levelOut - step);
            if (levelOut <= 0f && musicOut.clip != null) Release(musicOut);
            if (pitchElapsed < pitchSeconds) { pitchElapsed += Time.unscaledDeltaTime; ApplyPitch(); }
            float music = Options.Bool("playMusic", true) ? Options.Float("music", DefaultMusic) / 100f : 0f;
            musicIn.volume = levelIn * music;
            musicOut.volume = levelOut * music;
        }

        public static string Status()
        {
            if (instance == null) return "No audio.";
            int busy = 0;
            foreach (var own in instance.voices.Values) foreach (var v in own) if (v.isPlaying) busy++;
            return instance.sfx.Count + "/" + instance.sfxFiles.Count + " sounds loaded, " + busy + " playing; " + instance.musicFiles.Count + " tracks, now \"" + instance.musicTrack
                + "\" (" + (instance.musicIn.isPlaying ? "playing" : "not playing") + ", level " + instance.levelIn.ToString("0.00") + ")";
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
