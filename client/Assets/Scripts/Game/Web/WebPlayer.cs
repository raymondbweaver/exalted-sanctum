using System;
using System.Collections;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Networking;

namespace ExaltedSanctum.Game
{
    public static class WebPlayer
    {
        public const int WsPortOffset = 1000;

        public static string Host;
        public static int WsPort = 2050 + WsPortOffset;
        public static bool Secure;
        public static int PagePort = 80;
        public static string Status;
        public static float Progress = -1f;

        [Serializable] private sealed class Config { public string host; public int wsPort; public bool secure; }

        public static void Install()
        {
            if (!Offload.NoThreads) return;
            HttpHook.Send = Offload.Http;
#if UNITY_WEBGL && !UNITY_EDITOR
            GameConnection.PumpedSockets = uri => new BrowserSocket(uri);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] private static extern void EsKeepAwake(Action step);
#endif
        private static Action hiddenStep;

        public static void KeepAnswering(Action step)
        {
            hiddenStep = step;
#if UNITY_WEBGL && !UNITY_EDITOR
            EsKeepAwake(HiddenStep);
#endif
        }

        [AOT.MonoPInvokeCallback(typeof(Action))]
        private static void HiddenStep()
        {
            try { if (hiddenStep != null) hiddenStep(); }
            catch (Exception ex) { Debug.LogError("The step without frames failed: " + ex); }
        }

        public static IEnumerator LoadConfig()
        {
            Uri page;
            if (!Uri.TryCreate(Application.absoluteURL, UriKind.Absolute, out page)) page = new Uri("http://127.0.0.1/");
            PagePort = page.Port;
            Secure = page.Scheme == "https";
            Host = page.Host;
            string origin = page.GetLeftPart(UriPartial.Authority);
            using (var req = UnityWebRequest.Get(origin + "/api/v1/play/config"))
            {
                req.timeout = 10;
                yield return req.SendWebRequest();
                Config c = null;
                if (req.result == UnityWebRequest.Result.Success)
                {
                    try { c = JsonUtility.FromJson<Config>(req.downloadHandler.text); } catch (Exception) { }
                }
                if (c != null && !string.IsNullOrEmpty(c.host))
                {
                    Host = c.host.Trim();
                    if (c.wsPort > 0) WsPort = c.wsPort;
                    Secure |= c.secure;
                }
                else Debug.LogWarning("The page's /api/v1/play/config did not answer (" + (req.error ?? req.downloadHandler.text) + "): playing on " + Host + ", WebSocket port " + WsPort);
            }
            if (string.Equals(Host, "localhost", StringComparison.OrdinalIgnoreCase)) Host = "127.0.0.1";
            Debug.Log("Browser player: page " + page.GetLeftPart(UriPartial.Path) + ", server " + Host + ", WebSocket " + (Secure ? "wss" : "ws") + " port " + WsPort);
        }

        public static void Apply(ref string host, ref int apiPort, ref int gamePort, ref int platformPort)
        {
            host = Secure && !ServerAddress.Plain(Host) ? Host + ":" + PagePort : Host;
            platformPort = apiPort = PagePort;
            gamePort = WsPort - WsPortOffset;
        }

        public static string GameAddress(string host, int port)
        {
            var name = ServerAddress.Of(host).Host;
            if (name.IndexOf(':') >= 0 && !name.StartsWith("[")) name = "[" + name + "]";
            return (Secure ? "wss://" : "ws://") + name + ":" + (port + WsPortOffset);
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
