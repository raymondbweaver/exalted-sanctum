using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;

namespace ExaltedSanctum.Protocol
{
    public sealed class ServerMap
    {
        public string Name = "";
        public long Bytes;
        public long Time;
    }

    public sealed class MapApi
    {
        private readonly Func<string, Dictionary<string, string>, string> post;
        private readonly AccountApi account;

        public Action<long, long> Progress { set { if (account != null) account.Progress = value; } }

        public MapApi(Func<string, Dictionary<string, string>, string> post) { this.post = post; }

        public MapApi(AccountApi api, string guid, string password)
            : this((path, form) => { form["guid"] = guid ?? ""; form["password"] = password ?? ""; return api.Post(path, form); }) { account = api; }

        public List<ServerMap> List()
        {
            var root = XDocument.Parse(Call("/map/list", new Dictionary<string, string>())).Root;
            return root.Elements("Map").Select(m => new ServerMap
            {
                Name = (string)m.Attribute("name") ?? "",
                Bytes = Long((string)m.Attribute("bytes")),
                Time = Long((string)m.Attribute("time")),
            }).ToList();
        }

        public string Get(string name) { return Call("/map/get", new Dictionary<string, string> { { "name", name } }); }

        public bool Save(string name, string json, bool overwrite)
        {
            var reply = Call("/map/save", new Dictionary<string, string> { { "name", name }, { "map", json }, { "overwrite", overwrite ? "1" : "0" } });
            return !reply.TrimStart().StartsWith("<Exists", StringComparison.Ordinal);
        }

        public void Delete(string name) { Call("/map/delete", new Dictionary<string, string> { { "name", name } }); }

        private string Call(string path, Dictionary<string, string> form)
        {
            var reply = post(path, form) ?? "";
            if (reply.TrimStart().StartsWith("<Error>", StringComparison.Ordinal)) throw new InvalidOperationException(AccountApi.ParseError(reply));
            return reply;
        }

        private static long Long(string s) { long n; return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out n) ? n : 0; }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
