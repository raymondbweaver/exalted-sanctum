using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginEnemyReader
    {
        private readonly Dictionary<string, bool> directed = new Dictionary<string, bool>(StringComparer.Ordinal);
        private readonly List<string[]> offsets = new List<string[]>();

        private void StartPhaseThird()
        {
            directed.Clear();
            offsets.Clear();
        }

        private static bool Yes(JToken flag) { return flag != null && flag.Type == JTokenType.Boolean && (bool)flag; }

        private static bool Offset(JObject made) { return made["forward"] != null || made["side"] != null; }

        private static PluginRefusedException NoDirection(string at, string name)
        {
            return Refuse(at, "forward and side go along a saved direction, and \"" + name + "\" is saved without frame or bearings");
        }

        private void Placed(JObject spot, string at) { if (Offset(spot)) offsets.Add(new[] { at, (string)spot["saved"] }); }

        private void CheckDirected()
        {
            var u = offsets.FirstOrDefault(o => directed.TryGetValue(o[1], out bool has) && !has);
            if (u != null) throw NoDirection(u[0], u[1]);
        }

        private void ThirdStep(string name, JObject made, JObject given, string at)
        {
            CheckFrame(made, at);
            CheckAbsorbed(made, given, at);
            if (name == "capture")
            {
                if (made["from"] != null && !Yes(made["frame"])) throw Refuse(at, "from is where a frame begins, and frame is missing");
                Directed((string)made["name"], Yes(made["frame"]) || Yes(made["bearings"]));
            }
            if (name == "pick")
            {
                if (made["area"] == null && made["grounds"] == null) throw Refuse(at, "it has neither area nor grounds");
                Directed((string)made["name"], false);
            }
            if (Yes(made["whole"]) && made["marks"] == null) throw Refuse(at, "whole belongs to a marks");
        }

        private void Directed(string name, bool has) { directed[name] = has && (!directed.TryGetValue(name, out bool before) || before); }

        private static void CheckFrame(JObject made, string at)
        {
            if (Yes(made["frame"]) && Yes(made["bearings"])) throw Refuse(at, "it has both frame and bearings");
        }

        private static void CheckAbsorbed(JObject made, JObject given, string at)
        {
            if (made["absorbed"] != null && given["most"] != null) throw Refuse(at, "it has both most, of each strike, and absorbed, of the whole fight");
        }

        private void ThirdPart(JObject made, JObject given, string at)
        {
            CheckFrame(made, at);
            CheckAbsorbed(made, given, at);
            if (Offset(made) && !directed[(string)made["saved"]]) throw NoDirection(at, (string)made["saved"]);
            if (made["least"] == null) return;
            if (!Yes(made["byEntry"])) throw Refuse(at, "least belongs to byEntry");
            if ((double)made["least"] > (double)made["share"]) throw Refuse(at, "least is above share");
        }

        private JArray Grounds(JToken v, PluginParam p, string at)
        {
            var list = v as JArray;
            if (list == null || list.Count < 1 || list.Count > PluginEnemyKinds.MaxGrounds) throw Refuse(at, p.Name + " is not a list of 1 to " + PluginEnemyKinds.MaxGrounds + " grounds");
            return new JArray(list.Select(g => names.Ground(TextOf(g, p.Name, at), at)));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
