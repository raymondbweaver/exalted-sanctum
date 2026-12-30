using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginWorldReader
    {
        private const int MaxNames = 64, MaxRules = 500, MaxActions = 50, MaxConditions = 10, MaxText = 200, MaxMs = 3600000, MaxSpawn = 50, MaxVersions = 32,
            MaxHidden = 32, MaxHiddenSquares = 4096, MaxHiddenInAll = 16384;
        private static readonly string[] Actions = { "set", "add", "random", "setPlayer", "addPlayer", "tiles", "say", "timer", "stopTimer", "spawn", "remove", "move", "device", "finish", "credit", "effect", "cancelEffect", "hide", "show", "look", "steps", "hideSteps", "note",
            "progress", "release", "step", "resetTable", "playerTimer", "stopPlayerTimer", "save", "stamp", "cancelStamp", "prompt", "endPrompt", "beneath", "trail", "music", "stopMusic", "carry", "putDown" };

        internal partial interface IPlugin
        {
            string Id { get; }
            string Full(string name, bool ground, string at, string what);
            XElement ObjectOf(string fullName);
            bool IsItem(string fullName);
            string Entrance(string name, string at);
            string Map(string file, bool needsSpawn, string at);
            string Track(string name);
            ExaltedSanctum.Protocol.PluginEffect Effect(JToken effect, string at);
            ExaltedSanctum.Protocol.PluginLook Look(PluginJson look);
            void Panels(string at);
            void Controls(string at);
        }

        private readonly IPlugin plugin;
        private readonly PluginWorldDef def = new PluginWorldDef();

        private PluginWorldReader(IPlugin plugin) { this.plugin = plugin; }

        public static PluginWorldDef Read(IPlugin plugin, string name, JObject json, string path) { return new PluginWorldReader(plugin).ReadWorld(name, json, path); }

        private PluginWorldDef ReadWorld(string name, JObject json, string path)
        {
            var o = new PluginJson(json, path);
            def.Plugin = plugin.Id;
            def.Name = plugin.Id + ":" + name;
            PluginLint.Kept(() => { def.World = o.Text("name", 40); });
            PluginLint.Kept(() => { def.Portal = plugin.Entrance(o.Text("portal", 100), path); }, o.Take("portal"));
            def.Capacity = o.Number("capacity", 1, 85, 10);
            def.Lifetime = o.Number("lifetime", 0, 3600, 30);
            def.Difficulty = o.Number("difficulty", 0, 10, 5);
            if (o.Has("music")) PluginLint.Kept(() => { def.Music = plugin.Track(o.Text("music", 60)); });
            def.AllowTeleport = o.Flag("allowTeleport", true);
            def.AdminsOnly = o.Flag("adminsOnly", false);
            PluginLint.Kept(() =>
            {
                string sight = o.Text("sight", 10, "circle");
                if (sight != "circle" && sight != "walls") throw o.Refuse("sight is circle or walls");
                def.Walls = sight == "walls";
            }, o.Take("sight"));
            PluginLint.Kept(() => ReadMap(o.Take("map"), path + ", map"), o.Take("map"));

            def.Vars = o.Named("vars", MaxNames, (v, at) => o.Value(v, at));
            def.PlayerVars = o.Named("playerVars", MaxNames, (v, at) => o.Value(v, at));
            def.Areas = o.Named("areas", MaxNames, ReadArea);
            def.Spots = o.Named("spots", MaxNames, (v, at) => ReadPoint(o, v, at));
            def.Tiles = o.Named("tiles", MaxNames, ReadTiles);
            def.Gatherings = o.Named("gatherings", MaxNames, ReadGathering);
            def.Notes = o.Named("notes", MaxNames, ReadNote);
            def.Steps = o.Named("steps", MaxNames, ReadSteps);
            ReadControls(o);
            def.Devices = o.Named("devices", MaxNames, ReadDevice);
            CheckBoards(o);
            def.Hidden = o.Named("visibility", MaxHidden, ReadHidden);
            int hidden = def.Hidden.Values.Sum(h => h.Count);
            if (hidden > MaxHiddenInAll) throw o.Refuse("its visibility areas are " + hidden + " squares together; " + MaxHiddenInAll + " at most");
            ReadLooks(o);
            ReadBeneath(o);
            ReadTrails(o);
            var rules = o.List("rules", MaxRules);
            for (int i = 0; i < rules.Count; i++) { int n = i; PluginLint.Kept(() => def.Rules.Add(ReadRule(rules[n], path + ", rule " + (n + 1))), rules[n]); }
            var twice = def.Rules.GroupBy(r => r.Name).FirstOrDefault(g => g.Count() > 1);
            CheckStarted(o);
            if (twice != null) throw o.Refuse("two rules are named \"" + twice.Key + "\"");
            o.Done();
            def.Text = json.ToString(Newtonsoft.Json.Formatting.None);
            return def;
        }

        private void ReadMap(JToken token, string at)
        {
            if (token != null && token.Type == JTokenType.String) { def.Bases.Add(plugin.Map((string)token, true, at)); return; }
            var o = new PluginJson(token, at);
            if (o.OneOf("file", "oneOf") == "file") def.Bases.Add(plugin.Map(o.Text("file", 60), true, at));
            else def.Bases.AddRange(Files(o, true));
            var pieces = o.List("pieces", 16);
            for (int i = 0; i < pieces.Count; i++)
            {
                var p = new PluginJson(pieces[i], at + ", piece " + (i + 1));
                var where = p.ListOf(p.Take("at"), 2, "at");
                if (where.Count != 2) throw p.Refuse("at is not [x, y]");
                var piece = new PluginPiece { X = Square(p, where[0], "x"), Y = Square(p, where[1], "y"), Name = p.Has("name") ? p.Text("name", 32) : null };
                piece.Maps.AddRange(Files(p, false));
                if (p.Has("as"))
                {
                    piece.As = p.Text("as", 32);
                    var like = def.Pieces.FirstOrDefault(q => q.Name == piece.As);
                    if (like == null || like.As != null) throw p.Refuse("as names no piece before it that is chosen by itself");
                    if (like.Maps.Count != piece.Maps.Count) throw p.Refuse("it has " + piece.Maps.Count + " versions and " + piece.As + " has " + like.Maps.Count);
                }
                if (piece.Name != null && def.Pieces.Any(q => q.Name == piece.Name)) throw p.Refuse("the name is there twice");
                p.Done();
                def.Pieces.Add(piece);
            }
            long versions = def.Bases.Count;
            foreach (var p in def.Pieces.Where(p => p.As == null)) versions *= p.Maps.Count;
            if (versions > MaxVersions) throw o.Refuse("it can be put together in " + versions + " ways; " + MaxVersions + " at most, for each is checked at the start");
            o.Done();
        }

        private IEnumerable<string> Files(PluginJson o, bool needsSpawn)
        {
            var list = o.List("oneOf", MaxVersions);
            if (list.Count == 0) throw o.Refuse("oneOf names no map");
            return list.Select(f => plugin.Map(f.Type == JTokenType.String ? (string)f : "", needsSpawn, o.At)).ToList();
        }

        private static int Square(PluginJson o, JToken v, string what) { return (int)Math.Floor(o.Real(v, 0, 2047, what)); }

        private PluginArea ReadArea(JToken v, string at)
        {
            var o = new PluginJson(new JObject(), at);
            var list = o.ListOf(v, 4, "the area");
            if (list.Count != 4) throw o.Refuse("it is not [x0, y0, x1, y1]");
            var a = new PluginArea { X0 = Square(o, list[0], "x0"), Y0 = Square(o, list[1], "y0"), X1 = Square(o, list[2], "x1"), Y1 = Square(o, list[3], "y1") };
            if (a.X1 < a.X0 || a.Y1 < a.Y0) throw o.Refuse("its second corner is before its first");
            return a;
        }

        private static PluginSpot ReadPoint(PluginJson o, JToken v, string at)
        {
            var list = o.ListOf(v, 2, at);
            if (list.Count != 2) throw o.Refuse(at + " is not [x, y]");
            Func<JToken, string, float> one = (t, what) => o.Real(t, 0, 2047, what) + (t.Type == JTokenType.Integer ? 0.5f : 0f);
            return new PluginSpot { X = one(list[0], "x"), Y = one(list[1], "y") };
        }

        private PluginSpot Spot(PluginJson o, string field)
        {
            var v = o.Take(field);
            if (v != null && v.Type == JTokenType.String) return def.Spots[o.Known(v, def.Spots, "the spot")];
            return ReadPoint(o, v, field);
        }

        private PluginHiddenArea ReadHidden(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var h = new PluginHiddenArea();
            if (o.OneOf("area", "squares") == "area")
            {
                var area = o.Take("area");
                h.Area = area.Type == JTokenType.String ? def.Areas[o.Known(area, def.Areas, "the area")] : ReadArea(area, at + ", area");
                if (h.Count > MaxHiddenSquares) throw o.Refuse("it is more than " + MaxHiddenSquares + " squares");
            }
            else
            {
                h.Squares = new List<PluginSpot>();
                var seen = new HashSet<int>();
                foreach (var s in o.List("squares", MaxHiddenSquares))
                {
                    var pair = o.ListOf(s, 2, "a square");
                    if (pair.Count != 2) throw o.Refuse("a square is not [x, y]");
                    int x = Square(o, pair[0], "x"), y = Square(o, pair[1], "y");
                    if (!seen.Add(y * 2048 + x)) throw o.Refuse("the square " + x + "," + y + " is in it twice");
                    h.Squares.Add(new PluginSpot { X = x, Y = y });
                }
                if (h.Squares.Count == 0) throw o.Refuse("it has no squares");
            }
            string start = o.Text("start", 10);
            if (start != "hidden" && start != "shown") throw o.Refuse("start is hidden or shown");
            h.StartsHidden = start == "hidden";
            o.Done();
            return h;
        }

        private PluginTiles ReadTiles(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var t = new PluginTiles();
            if (o.OneOf("at", "area") == "at")
            {
                var spot = Spot(o, "at");
                t.Area = new PluginArea { X0 = (int)spot.X, X1 = (int)spot.X, Y0 = (int)spot.Y, Y1 = (int)spot.Y };
            }
            else
            {
                var area = o.Take("area");
                t.Area = area.Type == JTokenType.String ? def.Areas[o.Known(area, def.Areas, "the area")] : ReadArea(area, at + ", area");
            }
            if ((long)(t.Area.X1 - t.Area.X0 + 1) * (t.Area.Y1 - t.Area.Y0 + 1) > 4096) throw o.Refuse("it is more than 4096 squares");
            t.States = o.Named("states", 16, ReadState);
            if (t.States.Count < 1) throw o.Refuse("it has no states");
            t.Start = o.Known(o.Take("start"), t.States, "start");
            o.Done();
            return t;
        }

        private PluginTileState ReadState(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var s = new PluginTileState();
            if (o.Has("ground")) s.Ground = plugin.Full(o.Text("ground", 100), true, at, "it has the ground");
            s.SetsObject = o.Has("object");
            var thing = o.Take("object");
            if (s.SetsObject && thing.Type != JTokenType.Null)
            {
                s.Object = plugin.Full(o.Text("object", 100), false, at, "it has the object");
                var e = plugin.ObjectOf(s.Object);
                if (e.Element("Static") == null || e.Element("Enemy") != null || plugin.IsItem(s.Object) || ((string)e.Element("Class") ?? "").EndsWith("Portal", StringComparison.Ordinal))
                    throw o.Refuse("\"" + s.Object + "\" is no wall or other fixed thing a square can hold");
            }
            if (s.Ground == null && !s.SetsObject) throw o.Refuse("it changes neither ground nor object");
            o.Done();
            return s;
        }

        private PluginGathering ReadGathering(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var g = new PluginGathering { Area = o.Known(o.Take("area"), def.Areas, "the area") };
            if (o.Has("players") && o.Has("share")) throw o.Refuse("it has players and share; only one goes");
            g.Players = o.Number("players", 1, 85, 0);
            g.Share = o.Has("share") ? o.Real(o.Take("share"), 0.01f, 1f, "share") : 1f;
            g.WaitMs = o.Number("waitMs", 0, 60000, 0);
            g.Latecomers = o.Flag("latecomers", false);
            if (o.Has("countdown")) g.Countdown = ReadCountdown(o);
            if (o.Has("door"))
            {
                var d = new PluginJson(o.Take("door"), at + ", door");
                g.Tiles = d.Known(d.Take("tiles"), def.Tiles, "the tiles");
                g.Open = d.Known(d.Take("open"), def.Tiles[g.Tiles].States, "open");
                g.Closed = d.Known(d.Take("closed"), def.Tiles[g.Tiles].States, "closed");
                d.Done();
            }
            o.Done();
            return g;
        }

        private PluginDevice ReadDevice(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var d = new PluginDevice { Object = plugin.Full(o.Text("object", 100), false, at, "it is the object"), At = Spot(o, "at") };
            var e = plugin.ObjectOf(d.Object);
            if (!d.Object.StartsWith(plugin.Id + ":", StringComparison.Ordinal) || (string)e.Element("Class") != "Portal" || e.Element("TeleportingPortal") == null)
                throw o.Refuse("\"" + d.Object + "\" is not an object of this plugin with the Class Portal and <TeleportingPortal/>");
            d.Board = o.Text("board", 32, at);
            d.WaitMs = o.Number("waitMs", 0, MaxMs, 0);
            d.PlayerWaitMs = o.Number("playerWaitMs", 0, MaxMs, 500);
            d.Turns = o.Flag("turns", false);
            d.If = ReadConditions(o, true);
            d.Refusal = o.Text("refusal", MaxText, "Nothing happens.");
            ReadPanel(o, d);
            o.Done();
            return d;
        }

        private PluginRule ReadRule(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var r = new PluginRule { Name = o.Text("name", 60, at.Substring(at.LastIndexOf(", ", StringComparison.Ordinal) + 2)) };
            bool known = PluginLint.Kept(() => ReadWhen(r, new PluginJson(o.Take("when"), at + ", when")), o.Take("when")), player = r.HasPlayer || !known;
            if (o.Has("once"))
            {
                string once = o.Text("once", 10);
                r.OncePerWorld = once == "world";
                r.OncePerPlayer = once == "player";
                if (!r.OncePerWorld && !r.OncePerPlayer) throw o.Refuse("once is world or player");
                if (r.OncePerPlayer && !player) throw o.Refuse("once is player, and no player makes this happen");
            }
            r.If = ReadConditions(o, player);
            var list = o.List("do", MaxActions);
            if (list.Count == 0) throw o.Refuse("it does nothing");
            for (int i = 0; i < list.Count; i++) { int n = i; PluginLint.Kept(() => r.Do.Add(ReadAction(list[n], at + ", do " + (n + 1), player, r)), list[n]); }
            o.Done();
            return r;
        }

        private void ReadWhen(PluginRule r, PluginJson o)
        {
            string kind = o.OneOf("start", "arrived", "died", "enter", "leave", "used", "after", "every", "timer", "var", "playerVar", "gathered", "wiped", "phase", "phaseEnded", "fightLost", "pressed",
                "taken", "offered", "released", "playerTimer", "playerTimerLost", "counting", "stamped", "stampDeferred", "stampSkipped", "stampEnded", "promptEnded", "warned");
            switch (kind)
            {
                case "start": r.When = PluginEvent.Start; Yes(o, kind); break;
                case "arrived": r.When = PluginEvent.Arrived; Yes(o, kind); break;
                case "died":
                    r.When = PluginEvent.Died;
                    r.Subject = Enemy(o, kind);
                    break;
                case "enter": r.When = PluginEvent.Enter; r.Subject = o.Known(o.Take(kind), def.Areas, "the area"); break;
                case "leave": r.When = PluginEvent.Leave; r.Subject = o.Known(o.Take(kind), def.Areas, "the area"); break;
                case "used": r.When = PluginEvent.Used; r.Subject = UsedDevice(o); break;
                case "pressed": r.When = PluginEvent.Pressed; r.Subject = Pressed(o); break;
                case "after": r.When = PluginEvent.After; r.Ms = o.Number(kind, 1, MaxMs); break;
                case "every": r.When = PluginEvent.Every; r.Ms = o.Number(kind, 100, MaxMs); break;
                case "timer": r.When = PluginEvent.Timer; r.Subject = o.Text(kind, 32); break;
                case "var": r.When = PluginEvent.Var; r.Subject = o.Known(o.Take(kind), def.Vars, "the variable"); r.Compare = ReadCompare(o); break;
                case "playerVar": r.When = PluginEvent.PlayerVar; r.Subject = o.Known(o.Take(kind), def.PlayerVars, "the player's variable"); r.Compare = ReadCompare(o); break;
                case "gathered": r.When = PluginEvent.Gathered; r.Subject = o.Known(o.Take(kind), def.Gatherings, "the gathering"); break;
                case "phase":
                case "phaseEnded":
                    r.When = kind == "phase" ? PluginEvent.Phase : PluginEvent.PhaseEnded;
                    r.Subject = Enemy(o, "of") + "|" + o.Text(kind, 40);
                    break;
                case "fightLost": r.When = PluginEvent.FightLost; r.Subject = Enemy(o, kind); break;
                case "warned": ReadWarned(r, o); break;
                case "wiped": r.When = PluginEvent.Wiped; r.Subject = o.Known(o.Take(kind), def.Gatherings, "the gathering"); break;
                default: ReadControlsWhen(r, o, kind); break;
            }
            o.Done();
        }

        private static void Yes(PluginJson o, string field) { if (!o.Flag(field, false)) throw o.Refuse(field + " is not true"); }

        private string Enemy(PluginJson o, string field)
        {
            string full = plugin.Full(o.Text(field, 100), false, o.At, "it names");
            if (plugin.ObjectOf(full).Element("Enemy") == null) throw o.Refuse("\"" + full + "\" is not an enemy");
            return full;
        }

        private static PluginCompare ReadCompare(PluginJson o)
        {
            Func<string, int?> one = f => o.Has(f) ? o.Value(o.Take(f), f) : (int?)null;
            var c = new PluginCompare { Is = one("is"), Not = one("not"), AtLeast = one("atLeast"), AtMost = one("atMost") };
            if (c.Is == null && c.Not == null && c.AtLeast == null && c.AtMost == null) throw o.Refuse("it compares with nothing: is, not, atLeast or atMost");
            return c;
        }

        private List<PluginCondition> ReadConditions(PluginJson owner, bool player)
        {
            var all = new List<PluginCondition>();
            var list = owner.List("if", MaxConditions);
            int n = 0;
            foreach (var one in list) PluginLint.Kept(() =>
            {
                var o = new PluginJson(one, owner.At + ", if " + ++n);
                var c = new PluginCondition();
                switch (o.OneOf("var", "playerVar", "alive", "inside", "tiles", "prompt"))
                {
                    case "var": c.Kind = PluginSubject.Var; c.Subject = o.Known(o.Take("var"), def.Vars, "the variable"); break;
                    case "playerVar":
                        if (!player) throw o.Refuse("no player makes this happen, so there is no playerVar");
                        c.Kind = PluginSubject.PlayerVar; c.Subject = o.Known(o.Take("playerVar"), def.PlayerVars, "the player's variable"); break;
                    case "alive": c.Kind = PluginSubject.Alive; c.Subject = Enemy(o, "alive"); break;
                    case "prompt": ReadPrompted(o, c, player); break;
                    case "inside": c.Kind = PluginSubject.Inside; c.Subject = o.Known(o.Take("inside"), def.Areas, "the area"); break;
                    default:
                        c.Kind = PluginSubject.Tiles; c.Subject = o.Known(o.Take("tiles"), def.Tiles, "the tiles");
                        c.State = o.Known(o.Take("are"), def.Tiles[c.Subject].States, "are");
                        break;
                }
                if (c.Kind != PluginSubject.Tiles && c.Kind != PluginSubject.Prompt) c.Compare = ReadCompare(o);
                o.Done();
                all.Add(c);
            }, one);
            return all;
        }

        private PluginAction ReadAction(JToken v, string at, bool player, PluginRule rule)
        {
            var o = new PluginJson(v, at);
            var a = new PluginAction();
            string kind = o.OneOf(o.Has("look") || o.Has("beneath") || o.Has("trail") ? Actions.Where(n => n != "show").ToArray() : Actions);
            switch (kind)
            {
                case "set": a.Kind = PluginDo.Set; Pair(o, a, kind, def.Vars, 1); break;
                case "add": a.Kind = PluginDo.Add; Pair(o, a, kind, def.Vars, 1); break;
                case "random":
                    a.Kind = PluginDo.Random; Pair(o, a, kind, def.Vars, 2);
                    if (a.M < a.N) throw o.Refuse("random's second number is below its first");
                    break;
                case "setPlayer": a.Kind = PluginDo.SetPlayer; Pair(o, a, kind, def.PlayerVars, 1); ReadWho(o, a, player); break;
                case "addPlayer": a.Kind = PluginDo.AddPlayer; Pair(o, a, kind, def.PlayerVars, 1); ReadWho(o, a, player); break;
                case "tiles":
                    a.Kind = PluginDo.Tiles; a.Subject = o.Known(o.Take(kind), def.Tiles, "the tiles");
                    a.To = o.Known(o.Take("to"), def.Tiles[a.Subject].States, "the state");
                    ReadOccupied(o, a);
                    break;
                case "carry":
                case "putDown": ReadCarry(o, a, kind); break;
                case "say":
                    a.Kind = PluginDo.Say; a.Text = o.Text(kind, MaxText);
                    if (o.Has("from")) a.From = o.Text("from", 40);
                    ReadWho(o, a, player, PluginWho.World);
                    break;
                case "hide":
                case "show": a.Kind = kind == "hide" ? PluginDo.Hide : PluginDo.Show; a.Subject = o.Known(o.Take(kind), def.Hidden, "the visibility area"); break;
                case "timer": a.Kind = PluginDo.Timer; a.Subject = o.Text(kind, 32); a.N = o.Number("ms", 1, MaxMs); break;
                case "stopTimer": a.Kind = PluginDo.StopTimer; a.Subject = o.Text(kind, 32); break;
                case "spawn":
                    a.Kind = PluginDo.Spawn; a.Subject = plugin.Full(o.Text(kind, 100), false, at, "it makes");
                    if (plugin.IsItem(a.Subject)) throw o.Refuse("\"" + a.Subject + "\" is an item");
                    a.At = Spot(o, "at"); a.N = o.Number("count", 1, MaxSpawn, 1);
                    break;
                case "remove": a.Kind = PluginDo.Remove; a.Subject = plugin.Full(o.Text(kind, 100), false, at, "it removes"); break;
                case "move":
                    a.Kind = PluginDo.Move; a.At = Spot(o, kind); ReadWho(o, a, player);
                    break;
                case "device":
                    a.Kind = PluginDo.Device; a.Subject = o.Known(o.Take(kind), def.Devices, "the device");
                    if (!o.Has("usable")) throw o.Refuse("it does not say usable");
                    a.Flag = o.Flag("usable", true);
                    break;
                case "credit":
                    a.Kind = PluginDo.Credit; a.Subject = Enemy(o, kind); a.Share = o.Real(o.Take("share"), 0.001f, 1f, "share"); ReadWho(o, a, player);
                    break;
                case "effect": ReadEffect(o, a, player, rule); break;
                case "steps": ReadStepsAction(o, a); break;
                case "hideSteps": a.Kind = PluginDo.HideSteps; a.Subject = o.Known(o.Take(kind), def.Steps, "the steps"); break;
                case "note": a.Kind = PluginDo.Note; a.Subject = o.Known(o.Take(kind), def.Notes, "the note"); ReadWho(o, a, player); break;
                case "cancelEffect": a.Kind = PluginDo.CancelEffect; a.Subject = PluginEffectReader.Name(o.Text(kind, 32), at); break;
                case "beneath": ReadBeneathAction(o, a); break;
                case "trail": ReadTrailAction(o, a, player); break;
                case "music":
                case "stopMusic": ReadMusic(o, a, kind); break;
                case "look": a.Kind = PluginDo.Look; a.Subject = o.Known(o.Take(kind), def.Looks, "the look"); a.Flag = o.Flag("show", true); break;
                case "finish": a.Kind = PluginDo.Finish; a.Subject = o.Known(o.Take(kind), def.Gatherings, "the gathering"); break;
                default: ReadControlsAction(o, a, kind, player, rule); break;
            }
            o.Done();
            return a;
        }

        private void ReadEffect(PluginJson o, PluginAction a, bool player, PluginRule rule)
        {
            a.Kind = PluginDo.Effect;
            a.Effect = plugin.Effect(o.Take("effect"), o.At + ", effect");
            var kind = a.Effect.Kind;
            if (o.Has("name")) a.Subject = PluginEffectReader.Name(o.Text("name", 32), o.At);
            a.HasPlace = o.Has("at") || o.Has("on");
            if (a.HasPlace) a.On = EffectPlace(o, "at", "on", player, out a.At);
            else if (kind.Placed || a.Effect["range"] > 0) throw o.Refuse("a " + kind.Name + (kind.Placed ? "" : " with a range") + " needs a place: at or on");
            if (kind.Ends) a.EndOn = EffectPlace(o, "end", "endOn", player, out a.End);
            if (o.Has("gathering")) a.Gathering = o.Known(o.Take("gathering"), def.Gatherings, "the gathering");
            else if (rule.When == PluginEvent.Gathered || rule.When == PluginEvent.Wiped) a.Gathering = rule.Subject;
            ReadWho(o, a, player, PluginWho.World);
        }

        private string EffectPlace(PluginJson o, string spot, string on, bool player, out PluginSpot at)
        {
            at = new PluginSpot();
            if (o.OneOf(spot, on) == spot) { at = Spot(o, spot); return null; }
            if (o.Text(on, 100) != "player") return Enemy(o, on);
            if (!player) throw o.Refuse("no player makes this happen, so there is no \"" + on + "\": \"player\"");
            return "player";
        }

        private static void Pair(PluginJson o, PluginAction a, string field, Dictionary<string, int> vars, int numbers)
        {
            var list = o.ListOf(o.Take(field), numbers + 1, field);
            if (list.Count != numbers + 1) throw o.Refuse(field + " is not a name and " + numbers + " number" + (numbers > 1 ? "s" : ""));
            a.Subject = o.Known(list[0], vars, "the variable");
            a.N = o.Value(list[1], field);
            if (numbers > 1) a.M = o.Value(list[2], field);
        }

        private void ReadWho(PluginJson o, PluginAction a, bool player, PluginWho? normal = null)
        {
            string to = o.Text("to", 32, normal == PluginWho.World || !player ? "world" : "player");
            if (to == "world") { a.Who = PluginWho.World; return; }
            if (to == "player")
            {
                if (!player) throw o.Refuse("no player makes this happen, so there is no \"to\": \"player\"");
                a.Who = PluginWho.Player;
                return;
            }
            a.Who = PluginWho.Area;
            a.To = o.Known(new JValue(to), def.Areas, "to is player, world or an area;");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
