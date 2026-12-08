using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    public static class Offload
    {
        public static bool NoThreads
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            get { return true; }
#else
            get { return false; }
#endif
        }

        private static Job current;

        public static void Run(Action work)
        {
            if (!NoThreads) { System.Threading.Tasks.Task.Run(work); return; }
            if (current != null) { current.Later(() => Run(work)); return; }
            new Job(work).Step();
        }

        public static void Sleep(int ms)
        {
            if (!NoThreads) { System.Threading.Thread.Sleep(ms); return; }
            if (current != null) current.Wait(ms);
        }

        public sealed class Queue
        {
            private readonly ConcurrentQueue<Action> items = new ConcurrentQueue<Action>();
            public void Enqueue(Action action)
            {
                var job = current;
                if (job != null) job.Later(() => items.Enqueue(action));
                else items.Enqueue(action);
            }
            public bool TryDequeue(out Action action) { return items.TryDequeue(out action); }
        }

        internal static HttpReply Http(HttpCall call)
        {
            var job = current;
            if (job == null) throw new InvalidOperationException("An HTTP request outside Offload.Run on the browser player: " + call.Url);
            return job.Http(call);
        }

        private sealed class Pending : Exception
        {
            public Pending() : base("waiting for the server (the browser player runs this again when the reply is in)") { }
        }

        private sealed class Job
        {
            private readonly Action work;
            private readonly Dictionary<string, List<HttpReply>> replies = new Dictionary<string, List<HttpReply>>();
            private readonly Dictionary<string, int> asked = new Dictionary<string, int>();
            private readonly List<Action> later = new List<Action>();
            private bool waiting;

            public Job(Action work) { this.work = work; }

            public void Later(Action action) { later.Add(action); }

            public void Step()
            {
                asked.Clear(); later.Clear(); waiting = false;
                var outer = current;
                current = this;
                try { work(); }
                catch (Pending) { }
                catch (Exception ex) { if (!waiting) Debug.LogException(ex); }
                finally { current = outer; }
                if (waiting) { later.Clear(); return; }
                var done = later.ToArray();
                later.Clear();
                foreach (var a in done) a();
            }

            private bool Have(string key, out HttpReply reply)
            {
                int n;
                asked.TryGetValue(key, out n);
                asked[key] = n + 1;
                List<HttpReply> got;
                if (replies.TryGetValue(key, out got) && n < got.Count) { reply = got[n]; return true; }
                reply = null;
                if (waiting) throw new Pending();
                waiting = true;
                return false;
            }

            private void Got(string key, HttpReply reply)
            {
                List<HttpReply> got;
                if (!replies.TryGetValue(key, out got)) replies[key] = got = new List<HttpReply>();
                got.Add(reply);
                Step();
            }

            public HttpReply Http(HttpCall call)
            {
                string key = call.Method + " " + call.Url + "\n" + call.Bearer + "\n" + Fingerprint(call.Body);
                HttpReply reply;
                if (Have(key, out reply)) return reply;
                WebHttp.Send(call, key, r => Got(key, r));
                throw new Pending();
            }

            public void Wait(int ms)
            {
                HttpReply none;
                if (Have("wait", out none)) return;
                WebPump.After(ms, () => Got("wait", null));
                throw new Pending();
            }
        }

        private static string Fingerprint(byte[] body)
        {
            if (body == null) return "-";
            ulong h = 14695981039346656037UL;
            for (int i = 0; i < body.Length; i++) { h ^= body[i]; h *= 1099511628211UL; }
            return body.Length + ":" + h.ToString("x16");
        }
    }

    internal static class WebHttp
    {
        private static readonly Dictionary<string, List<Action<HttpReply>>> inFlight = new Dictionary<string, List<Action<HttpReply>>>();

        public static void Send(HttpCall call, string key, Action<HttpReply> done)
        {
            List<Action<HttpReply>> waiters;
            if (inFlight.TryGetValue(key, out waiters)) { waiters.Add(done); return; }
            inFlight[key] = waiters = new List<Action<HttpReply>> { done };
            var req = new UnityWebRequest(call.Url, call.Method) { downloadHandler = new DownloadHandlerBuffer() };
            if (call.Body != null) { req.uploadHandler = new UploadHandlerRaw(call.Body); req.SetRequestHeader("Content-Type", call.ContentType ?? "application/octet-stream"); }
            if (call.Bearer != null) req.SetRequestHeader("Authorization", "Bearer " + call.Bearer);
            req.timeout = Math.Max(1, (call.TimeoutMs + 999) / 1000);
            req.SendWebRequest().completed += _ =>
            {
                var reply = new HttpReply();
                if (req.result == UnityWebRequest.Result.Success || req.result == UnityWebRequest.Result.ProtocolError)
                {
                    reply.Status = (int)req.responseCode;
                    reply.Body = req.downloadHandler.data;
                }
                else
                {
                    reply.Error = req.error;
                    reply.TimedOut = req.error != null && req.error.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0;
                    Debug.LogWarning("HTTP " + call.Method + " " + call.Url + " failed: " + req.error);
                }
                req.Dispose();
                inFlight.Remove(key);
                foreach (var w in waiters) w(reply);
            };
        }
    }

    internal sealed class WebPump : MonoBehaviour
    {
        private static WebPump instance;

        public static void After(int ms, Action done)
        {
            if (instance == null)
            {
                var go = new GameObject("WebPump");
                DontDestroyOnLoad(go);
                instance = go.AddComponent<WebPump>();
            }
            instance.StartCoroutine(Later(ms, done));
        }

        private static IEnumerator Later(int ms, Action done)
        {
            yield return new WaitForSecondsRealtime(ms / 1000f);
            done();
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
