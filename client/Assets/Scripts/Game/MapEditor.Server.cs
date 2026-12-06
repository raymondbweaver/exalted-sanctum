using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;

namespace ExaltedSanctum.Game
{
    public sealed partial class MapEditor
    {
        private enum Testing { None, Waiting, Playing }

        public Action<Func<MapApi, object>, Action<object, string>> Server;

        private string serverName;
        private int serverEdits;
        private string busy;
        private long upSent, upTotal;
        internal string BusyText { get { long t = System.Threading.Interlocked.Read(ref upTotal), s = System.Threading.Interlocked.Read(ref upSent); return busy == null ? null : t > 65536 ? busy + " " + s * 100 / t + "% of " + t / 1024 + " KB" : busy; } }
        private List<ServerMap> serverMaps;
        private string serverError;
        private Testing testing;
        private string testName;

        private bool ServerCurrent { get { return serverName != null && serverName == mapName && serverEdits == edits && stroke.Count == 0; } }

        private bool Ask(string what, Func<MapApi, object> call, Action<object> then)
        {
            if (busy != null) { Say("Wait: " + busy.ToLowerInvariant() + ".", Warn); return false; }
            if (Server == null) { Say("Not connected to a server.", Bad); return false; }
            busy = what;
            System.Threading.Interlocked.Exchange(ref upSent, 0); System.Threading.Interlocked.Exchange(ref upTotal, 0);
            Server(call, (result, error) =>
            {
                busy = null;
                if (error != null) { Say(what + " failed: " + error, Bad); if (popup == Popup.Open) serverError = error; return; }
                then(result);
            });
            return true;
        }

        internal void SaveToServer(string name, bool overwrite, Action then = null)
        {
            EndStroke();
            if (!NameRule.IsMatch(name ?? "")) { Say("A map name has only letters, digits, - and _ (up to 40).", Bad); return; }
            string json = map.ToJson();
            int at = edits;
            var issues = Check();
            Ask("Saving " + name, api =>
            {
                api.Progress = (sent, total) => { System.Threading.Interlocked.Exchange(ref upTotal, total); System.Threading.Interlocked.Exchange(ref upSent, sent); };
                return api.Save(name, json, overwrite);
            }, saved =>
            {
                if (!(bool)saved) { overwriteName = name; overwriteThen = then; popup = Popup.Overwrite; return; }
                popup = Popup.None;
                mapName = name; serverName = name; serverEdits = at;
                if (at == edits) unsaved = false;
                var error = issues.FirstOrDefault(i => i.IsError);
                if (error != null) Say("Saved " + name + " on the server, but it would refuse to play it: " + error, Warn);
                else if (issues.Any(i => i.Message == JmValidator.NoSpawn)) Say("Saved " + name + " on the server. It has no Spawn yet, so it cannot be tested.", Warn);
                else Say("Saved " + name + " on the server.", Good);
                if (then != null) then();
            });
        }

        private void ListServer()
        {
            serverMaps = null; serverError = null;
            if (!Ask("Listing the server's maps", api => api.List(), list => serverMaps = (List<ServerMap>)list))
                serverError = Server == null ? "Not connected to a server." : "The server is still busy: open this again.";
        }

        internal void OpenFromServer(string name)
        {
            Ask("Opening " + name, api => JmMap.Parse(api.Get(name)), loaded =>
            {
                popup = Popup.None;
                Replace((JmMap)loaded, name, name);
                Say("Opened " + name + " from the server.", Good);
            });
        }

        internal void DeleteOnServer(string name)
        {
            Ask("Deleting " + name, api => { api.Delete(name); return null; }, _ =>
            {
                if (serverName == name) serverName = null;
                Say("Deleted " + name + " from the server.", Good);
                popup = Popup.Open; ListServer();
            });
        }

        internal void Test()
        {
            EndStroke();
            if (busy != null) { Say("Wait: " + busy.ToLowerInvariant() + ".", Warn); return; }
            if (!NameRule.IsMatch(mapName)) { OpenSave(true); return; }
            var issues = Check();
            var fatal = issues.FirstOrDefault(i => i.IsError) ?? issues.FirstOrDefault(i => i.Message == JmValidator.NoSpawn);
            if (fatal != null) { Say("Cannot test: " + fatal.Message + (fatal.X >= 0 ? " (at " + fatal.X + "," + fatal.Y + ")" : ""), Bad); return; }
            if (ServerCurrent) SendTest();
            else SaveToServer(mapName, serverName == mapName, SendTest);
        }

        private void SendTest()
        {
            if (Command == null) { Say("Not connected to a server.", Bad); return; }
            Command("/testmap " + mapName);
            testing = Testing.Waiting; testName = mapName;
            Say("Opening " + mapName + " on the server...", Good);
        }

        public void ServerText(string name, string text)
        {
            if (testing != Testing.Waiting || name != "*Error*") return;
            testing = Testing.None;
            Say("The server refused the test: " + text, Bad);
        }

        public bool WorldEntered(string world)
        {
            if (world == "Editor") { if (testing == Testing.Waiting) testing = Testing.Playing; return false; }
            bool back = testing == Testing.Playing;
            testing = Testing.None;
            return back;
        }

        public string TestingName { get { return testing == Testing.Playing ? testName : null; } }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
