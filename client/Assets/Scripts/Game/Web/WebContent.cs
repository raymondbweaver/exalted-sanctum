#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    internal sealed class WebContent : PluginContent
    {
        [DllImport("__Internal")] private static extern int EsContentAsk(string key);
        [DllImport("__Internal")] private static extern int EsContentSize(int id);
        [DllImport("__Internal")] private static extern int EsContentTake(int id, byte[] buffer, int length);
        [DllImport("__Internal")] private static extern void EsContentPut(string key, byte[] buffer, int length);
        [DllImport("__Internal")] private static extern void EsContentPrune(string keys, int days);
        [DllImport("__Internal")] private static extern string EsContentUrl(int id);
        [DllImport("__Internal")] private static extern void EsContentFreeUrl(string url);

        private const int Lanes = 4, Tries = 3, CatalogSeconds = 10, FileSeconds = 60;
        private const string ListKey = "catalog";

        private static string origin;
        private static string Origin { get { return origin ?? (origin = new Uri(Application.absoluteURL).GetLeftPart(UriPartial.Authority)); } }

        private readonly Dictionary<string, byte[]> core = new Dictionary<string, byte[]>();
        private readonly HashSet<string> sounds = new HashSet<string>();
        private ContentCatalog catalog;
        private string error = "";
        private int downloaded;
        private long total, got;

        public override ContentCatalog Catalog { get { return catalog; } }
        public override string Error { get { return error; } }
        public override int Downloaded { get { return downloaded; } }
        public override float Progress { get { return total <= 0 ? -1f : Mathf.Min(1f, (float)got / total); } }
        public override string PlaceOf(ContentFile f) { return core.ContainsKey(f.Sha256) || sounds.Contains(f.Sha256) ? f.Sha256 : null; }
        public override byte[] Read(string place) { return core[place]; }

        public override IEnumerator Core()
        {
            ContentCatalog wanted = null;
            for (int t = 0; t < Tries && wanted == null; t++)
            {
                if (t > 0) yield return new WaitForSecondsRealtime(0.4f * t);
                yield return AskCatalog((c, why) => { wanted = c; error = why; });
            }
            if (wanted == null) { yield return UseLast(); Outcome = ContentSync.Outcome.Offline; yield break; }
            if (wanted.Empty) { Outcome = ContentSync.Outcome.None; yield break; }
            string wrong = wanted.Wrong(), lacks = wrong == null ? wanted.Lacks() : null;
            if (wrong != null || lacks != null)
            {
                error = wrong != null ? "the server's content list is not used: " + wrong : "the server's content needs " + lacks + ", which this version of the game does not have";
                Outcome = ContentSync.Outcome.Refused;
                yield break;
            }
            bool whole = false;
            yield return Fetch(wanted, true, ok => whole = ok);
            if (!whole) { core.Clear(); yield return UseLast(); Outcome = ContentSync.Outcome.Failed; yield break; }
            catalog = wanted;
            var json = wanted.ToJson();
            EsContentPut(ListKey, json, json.Length);
            var named = new List<string> { ListKey };
            foreach (var f in wanted.Files) named.Add(f.Sha256);
            EsContentPrune(string.Join(",", named), (int)ContentSync.KeepUnused.TotalDays);
            Outcome = ContentSync.Outcome.Ready;
        }

        public override IEnumerator Media()
        {
            MediaTried = false;
            bool whole = true;
            if (catalog != null) yield return Fetch(catalog, false, ok => whole = ok);
            MediaWhole = whole; MediaTried = true;
        }

        public override IEnumerator SoundUrl(string place, Action<string> done)
        {
            int id = EsContentAsk(place);
            while (EsContentSize(id) == -2) yield return null;
            var url = EsContentUrl(id);
            done(string.IsNullOrEmpty(url) ? null : url);
        }

        public override void Free(string url) { EsContentFreeUrl(url); }

        public static IEnumerator AskRevision(Action<string> done)
        {
            ContentCatalog c = null;
            yield return AskCatalog((got, why) => c = got);
            done(c == null ? null : c.Empty ? "" : c.Revision);
        }

        private static IEnumerator AskCatalog(Action<ContentCatalog, string> done)
        {
            using (var req = UnityWebRequest.Get(Origin + ContentCatalog.Route))
            {
                req.timeout = CatalogSeconds;
                req.SetRequestHeader("Cache-Control", "no-cache");
                yield return req.SendWebRequest();
                if (req.responseCode == 404) { done(new ContentCatalog(), ""); yield break; }
                if (req.result != UnityWebRequest.Result.Success) { done(null, req.error); yield break; }
                ContentCatalog c = null; string why = "";
                try
                {
                    var json = req.downloadHandler.data;
                    if (json == null || json.Length > ContentSync.MaxCatalog) why = "the server's content list is not whole";
                    else c = ContentCatalog.FromJson(json);
                }
                catch (Exception e) { why = e.Message; }
                done(c, why);
            }
        }

        private IEnumerator UseLast()
        {
            byte[] json = null;
            yield return Kept(ListKey, b => json = b);
            if (json == null) yield break;
            ContentCatalog last;
            try { last = ContentCatalog.FromJson(json); if (last.Wrong() != null || last.Lacks() != null) yield break; }
            catch (Exception) { yield break; }
            foreach (var f in last.Files)
            {
                if (!f.Core || core.ContainsKey(f.Sha256)) continue;
                byte[] bytes = null;
                yield return Kept(f.Sha256, b => bytes = b);
                if (bytes == null || f.Wrong(bytes) != null) { core.Clear(); yield break; }
                core[f.Sha256] = bytes;
            }
            catalog = last;
        }

        private static IEnumerator Kept(string key, Action<byte[]> done)
        {
            int id = EsContentAsk(key), size;
            while ((size = EsContentSize(id)) == -2) yield return null;
            byte[] bytes = null;
            if (size >= 0)
            {
                bytes = new byte[size];
                if (EsContentTake(id, bytes, size) == 0) bytes = null;
            }
            done(bytes);
        }

        private sealed class Lane { public ContentFile File; public UnityWebRequest Request; public int Tried; public float Again; public long Had; }

        private IEnumerator Fetch(ContentCatalog c, bool wantCore, Action<bool> done)
        {
            var missing = new Queue<ContentFile>();
            var seen = new HashSet<string>();
            total = got = 0;
            long sum = 0;
            foreach (var f in c.Files)
            {
                if (f.Core != wantCore || !seen.Add(f.Sha256) || PlaceOf(f) != null) continue;
                byte[] bytes = null;
                yield return Kept(f.Sha256, b => bytes = b);
                if (bytes != null && f.Wrong(bytes) == null) Keep(f, bytes);
                else { missing.Enqueue(f); sum += f.Size; }
            }
            total = sum;
            bool whole = true;
            var lanes = new List<Lane>();
            while (missing.Count > 0 || lanes.Count > 0)
            {
                while (lanes.Count < Lanes && missing.Count > 0) lanes.Add(new Lane { File = missing.Dequeue() });
                for (int i = lanes.Count - 1; i >= 0; i--)
                {
                    var l = lanes[i];
                    if (l.Request == null)
                    {
                        if (Time.realtimeSinceStartup < l.Again) continue;
                        l.Request = UnityWebRequest.Get(Origin + ContentCatalog.FileRoute + l.File.Sha256);
                        l.Request.timeout = FileSeconds;
                        l.Request.SendWebRequest();
                        continue;
                    }
                    long now = (long)l.Request.downloadedBytes;
                    got += now - l.Had; l.Had = now;
                    if (now > l.File.Size) l.Request.Abort();
                    if (!l.Request.isDone) continue;
                    byte[] bytes = l.Request.result == UnityWebRequest.Result.Success ? l.Request.downloadHandler.data : null;
                    string wrong = bytes == null ? l.Request.error : l.File.Wrong(bytes);
                    l.Request.Dispose(); l.Request = null;
                    if (wrong == null)
                    {
                        Keep(l.File, bytes);
                        EsContentPut(l.File.Sha256, bytes, bytes.Length);
                        downloaded++;
                        lanes.RemoveAt(i);
                        continue;
                    }
                    error = l.File.Path + ": " + wrong;
                    got -= l.Had; l.Had = 0;
                    if (++l.Tried < Tries) l.Again = Time.realtimeSinceStartup + 0.5f * l.Tried;
                    else { whole = false; lanes.RemoveAt(i); }
                }
                yield return null;
            }
            done(whole);
        }

        private void Keep(ContentFile f, byte[] bytes) { if (f.Core) core[f.Sha256] = bytes; else sounds.Add(f.Sha256); }
    }
}
#endif
// Last modified by raymond at 3:22 AM EST December 30th, 2026
