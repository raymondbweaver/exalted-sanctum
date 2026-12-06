using System;
using System.IO;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static class ClientLog
    {
        private static StreamWriter writer;
        private static readonly object gate = new object();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Start()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-logFile") >= 0) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "client.log");
                if (File.Exists(path)) File.Copy(path, Path.Combine(Application.persistentDataPath, "client-prev.log"), true);
                writer = new StreamWriter(new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite)) { AutoFlush = true };
                writer.WriteLine(DateTime.Now.ToString("s") + " ExaltedSanctum " + Application.version + ", Unity " + Application.unityVersion + ", " + string.Join(" ", Masked(Environment.GetCommandLineArgs())));
                Application.logMessageReceivedThreaded += OnLog;
                Application.quitting += () => { lock (gate) { if (writer != null) { writer.Dispose(); writer = null; } } };
            }
            catch (Exception) { writer = null; }
        }

        private static string[] Masked(string[] args)
        {
            var copy = (string[])args.Clone();
            for (int i = 0; i < copy.Length - 1; i++)
                if (copy[i] == "-launchTicket") copy[i + 1] = "***";
            return copy;
        }

        private static void OnLog(string text, string stack, LogType type)
        {
            lock (gate)
            {
                if (writer == null) return;
                try { writer.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " [" + type + "] " + text + (type == LogType.Log || type == LogType.Warning ? "" : "\n" + stack)); }
                catch (Exception) { }
            }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
