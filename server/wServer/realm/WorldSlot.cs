using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Sockets;
using log4net;
using wServer.networking;

namespace wServer.realm
{
    public sealed class WorldSlot
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(WorldSlot));
        private const int StaleMs = 15000;

        public static WorldSlot Current { get; private set; }

        public readonly char Letter;
        public readonly int FrontPort, OwnPort, PartnerPort;

        private RealmManager manager;
        private Server front, wsFront;
        private long nextFront, nextState, nextPartner;
        private bool written, wroteAdmits, wroteFront;
        private int myPid;
        private long myStarted;
        private int partnerAdmits;
        private bool frontRefusedSaid;

        private WorldSlot(char letter, int frontPort, int portA, int portB)
        {
            Letter = letter;
            FrontPort = frontPort;
            OwnPort = letter == 'a' ? portA : portB;
            PartnerPort = letter == 'a' ? portB : portA;
        }

        public static char? LetterFrom(string[] args)
        {
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i].Equals("--slot", StringComparison.OrdinalIgnoreCase))
                {
                    string s = args[i + 1].Trim().ToLowerInvariant();
                    if (s == "a" || s == "b") return s[0];
                    throw new ArgumentException("--slot takes a or b, not '" + args[i + 1] + "'");
                }
            return null;
        }

        public static string Suffix(char? letter) { return letter == null ? "" : "-" + letter.Value; }

        public static string FileSuffix { get { return Current == null ? "" : "-" + Current.Letter; } }

        public static WorldSlot Create(char letter, db.SimpleSettings settings, int frontPort)
        {
            int a = PortOr(settings, "slotPortA", frontPort + 150), b = PortOr(settings, "slotPortB", frontPort + 250);
            if (a == b || a == frontPort || b == frontPort) throw new InvalidOperationException("wServer.cfg: port, slotPortA and slotPortB must differ (" + frontPort + ", " + a + ", " + b + ")");
            return Current = new WorldSlot(letter, frontPort, a, b);
        }

        private static int PortOr(db.SimpleSettings settings, string key, int otherwise)
        {
            string text;
            int port;
            if (!settings.TryGetValue(key, out text) || string.IsNullOrWhiteSpace(text)) return otherwise;
            if (!int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out port) || port < 1 || port > 65535)
                throw new InvalidOperationException("wServer.cfg: " + key + " is '" + text + "', not a port");
            return port;
        }

        public int WorldIdBase { get { return Letter == 'a' ? 100000000 : 200000000; } }

        private static string StatePath(char letter) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "slot-" + letter + ".state"); }

        public void Start(RealmManager manager)
        {
            this.manager = manager;
            log.InfoFormat("Slot {0}: own port {1}, front {2}, partner's port {3}", Letter, OwnPort, FrontPort, PartnerPort);
            KeepFront(true);
            WriteState(true);
            FolderWorlds.FollowPartner(manager);
        }

        public int PartnerAdmits { get { return System.Threading.Volatile.Read(ref partnerAdmits); } }

        public bool HoldsFront { get { return front != null; } }

        public void Tick(long tick)
        {
            if (manager == null) return;
            try
            {
                if (tick >= nextPartner) { nextPartner = tick + manager.Logic.TicksFor(1000); ReadPartner(); }
                if (tick >= nextFront) { nextFront = tick + manager.Logic.TicksFor(100); KeepFront(false); }
                if (tick >= nextState) { nextState = tick + manager.Logic.TicksFor(5000); WriteState(true); }
                else WriteState(false);
            }
            catch (Exception ex) { log.Error("Slot tick failed", ex); }
        }

        private bool Admits { get { return !manager.Drain.Active && !manager.Drain.Finished.WaitOne(0); } }

        private void KeepFront(bool first)
        {
            bool want = Admits || PartnerAdmits == 0;
            if (want)
            {
                if (front == null)
                {
                    var s = new Server(manager, FrontPort);
                    if (s.TryStart())
                    {
                        front = s;
                        log.InfoFormat("Slot {0} holds the front, port {1}", Letter, FrontPort);
                        frontRefusedSaid = false;
                    }
                    else if (first || !frontRefusedSaid)
                    {
                        frontRefusedSaid = true;
                        log.InfoFormat("Slot {0}: the front, port {1}, is held by another process; trying every 100 ms", Letter, FrontPort);
                    }
                }
                if (front != null && wsFront == null && WebSocketFront.Port > 0)
                {
                    var w = new Server(manager, WebSocketFront.Port, true);
                    if (w.TryStart()) { wsFront = w; log.InfoFormat("Slot {0} holds the WebSocket front, port {1}", Letter, WebSocketFront.Port); }
                }
            }
            else if (front != null)
            {
                front.StopListening();
                front = null;
                if (wsFront != null) { wsFront.StopListening(); wsFront = null; }
                log.InfoFormat("Slot {0} let go of the front, port {1}: slot {2} admits", Letter, FrontPort, Letter == 'a' ? 'b' : 'a');
            }
        }

        private void ReadPartner()
        {
            int port = 0;
            try
            {
                char other = Letter == 'a' ? 'b' : 'a';
                string path = StatePath(other);
                var info = new FileInfo(path);
                if (info.Exists && (DateTime.UtcNow - info.LastWriteTimeUtc).TotalMilliseconds < StaleMs)
                {
                    int pid = 0, own = 0; long started = 0; bool admits = false;
                    foreach (var line in File.ReadAllLines(path))
                    {
                        int i = line.IndexOf('=');
                        if (i < 0) continue;
                        string k = line.Substring(0, i), v = line.Substring(i + 1);
                        if (k == "pid") int.TryParse(v, out pid);
                        else if (k == "started") long.TryParse(v, out started);
                        else if (k == "port") int.TryParse(v, out own);
                        else if (k == "admits") admits = v == "1";
                    }
                    if (admits && own > 0 && Alive(pid, started)) port = own;
                }
            }
            catch (IOException) { return; }
            catch (UnauthorizedAccessException) { return; }
            int was = System.Threading.Interlocked.Exchange(ref partnerAdmits, port);
            if (was != port) log.InfoFormat(port > 0 ? "Slot {0}: the partner admits on port {1}" : "Slot {0}: the partner does not admit (was port {2})", Letter, port, was);
        }

        private static bool Alive(int pid, long started)
        {
            try
            {
                using (var p = Process.GetProcessById(pid))
                    return !p.HasExited && p.StartTime.ToUniversalTime().Ticks == started;
            }
            catch (Exception) { return false; }
        }

        private void WriteState(bool force)
        {
            bool admits = Admits, holds = front != null;
            if (!force && written && admits == wroteAdmits && holds == wroteFront) return;
            if (myPid == 0) using (var me = Process.GetCurrentProcess()) { myStarted = me.StartTime.ToUniversalTime().Ticks; myPid = me.Id; }
            string text = "slot=" + Letter + "\r\npid=" + myPid + "\r\nstarted=" + myStarted + "\r\nport=" + OwnPort + "\r\nadmits=" + (admits ? "1" : "0") +
                "\r\nfront=" + (holds ? "1" : "0") + "\r\nversion=" + Program.ReleaseVersion() + "\r\n";
            try
            {
                string path = StatePath(Letter), tmp = path + ".tmp";
                File.WriteAllText(tmp, text);
                File.Move(tmp, path, true);
                written = true; wroteAdmits = admits; wroteFront = holds;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public void Stop()
        {
            try { front?.StopListening(); } catch (Exception) { }
            front = null;
            try { wsFront?.StopListening(); } catch (Exception) { }
            wsFront = null;
            try { File.Delete(StatePath(Letter)); } catch (Exception) { }
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
