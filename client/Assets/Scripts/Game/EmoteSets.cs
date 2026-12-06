using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed class EmoteSets
    {
        public const int Size = EmoteRules.Size, Presets = EmoteRules.Presets;
        public readonly string[][] Sets = new string[Presets][];
        public int Active;
        public string Victory = "";
        public readonly HashSet<int> Owned = new HashSet<int>();
        public Action Saved;
        private bool loaded;

        public EmoteSets() { for (int i = 0; i < Presets; i++) Sets[i] = new string[Size]; Clear(); }

        public string[] Current { get { return Sets[Active]; } }

        public bool Owns(ObjectInfo o) { return o != null && (!o.SecretEmote || Owned.Contains(o.Type)); }

        private void Clear()
        {
            for (int i = 0; i < Presets; i++) for (int j = 0; j < Size; j++) Sets[i][j] = "";
            Active = 0;
            Victory = "";
        }

        public void Load(List<ObjectInfo> all)
        {
            if (loaded) return;
            loaded = true;
            Defaults(all);
        }

        private void Defaults(List<ObjectInfo> all)
        {
            Clear();
            int j = 0;
            foreach (var o in all) if (!o.SecretEmote && j < Size) Sets[0][j++] = o.Id;
        }

        public bool Apply(OwnedEmotesPacket p, List<ObjectInfo> all)
        {
            loaded = true;
            Owned.Clear();
            foreach (int t in p.Types) Owned.Add(t);
            if (!p.HasPresets) { Defaults(all); return false; }
            var byType = new Dictionary<int, ObjectInfo>();
            foreach (var o in all) byType[o.Type] = o;
            bool cleared = false;
            Func<int, string> id = t =>
            {
                ObjectInfo o;
                if (t == 0 || !byType.TryGetValue(t, out o)) return "";
                if (!Owns(o)) { cleared = true; return ""; }
                return o.Id;
            };
            for (int i = 0; i < Presets; i++) for (int j = 0; j < Size; j++) Sets[i][j] = id(p.Presets[i * Size + j]);
            Active = Mathf.Clamp(p.Active, 0, Presets - 1);
            Victory = id(p.Victory);
            return cleared;
        }

        public EmoteRequestPacket ToRequest(List<ObjectInfo> all)
        {
            var byId = new Dictionary<string, int>();
            foreach (var o in all) byId[o.Id] = o.Type;
            Func<string, int> type = s => { int t; return !string.IsNullOrEmpty(s) && byId.TryGetValue(s, out t) ? t : 0; };
            var req = new EmoteRequestPacket { Kind = EmoteRules.Save, Active = Active, Victory = type(Victory) };
            for (int i = 0; i < Presets; i++) for (int j = 0; j < Size; j++) req.Presets[i * Size + j] = type(Sets[i][j]);
            return req;
        }

        public void Save() { if (Saved != null) Saved(); }

        public static TextureRef Frame(ObjectInfo o, float time)
        {
            if (o.EmoteFrames.Count == 0) return o.Texture;
            float total = 0f;
            foreach (var f in o.EmoteFrames) total += Mathf.Max(0.01f, f.Key);
            float t = time % total;
            foreach (var f in o.EmoteFrames) { t -= Mathf.Max(0.01f, f.Key); if (t < 0f) return f.Value; }
            return o.EmoteFrames[0].Value;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
