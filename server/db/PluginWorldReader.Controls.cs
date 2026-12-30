using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace db
{
    internal sealed partial class PluginWorldReader
    {
        private const int MaxStates = 1024, MaxInputs = 16, MaxCells = 8192, MaxCellsInAll = 32768, MaxScore = 1000000, MaxStampSide = 9, MaxLongest = 600000, MaxGrace = 10000,
            MinHold = 1000, MaxPriority = 60000, MaxRing = 3;
        private const float MinNear = 2.5f, MaxNear = 30f, MaxMargin = 3f, Margin = 0.5f;

        private readonly HashSet<string> timersSet = new HashSet<string>(StringComparer.Ordinal), boardsOfTables = new HashSet<string>(StringComparer.Ordinal);

        private void ReadControls(PluginJson o)
        {
            foreach (var f in new[] { "boards", "tables", "stamps", "points", "prompts" }) if (o.Has(f)) plugin.Controls(o.At + ", " + f);
            def.Boards = o.Named("boards", MaxNames, ReadBoard);
            def.Tables = o.Named("tables", MaxNames, ReadTable);
            int cells = def.Tables.Values.Sum(t => t.Next.Length * t.Inputs.Count);
            if (cells > MaxCellsInAll) throw o.Refuse("its tables have " + cells + " cells together; " + MaxCellsInAll + " at most");
            def.Stamps = o.Named("stamps", MaxNames, ReadStamp);
            def.Footprints = o.Named("footprints", MaxNames, ReadFootprint);
            def.Points = o.Named("points", MaxNames, (v, at) => ReadPoint(o, v, at));
            def.Prompts = o.Named("prompts", MaxNames, ReadPrompt);
        }

        private PluginBoard ReadBoard(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var b = new PluginBoard { Near = o.Has("near") ? o.Real(o.Take("near"), MinNear, MaxNear, "near") : 6f };
            if (o.Has("owner"))
            {
                var w = new PluginJson(o.Take("owner"), at + ", owner");
                b.HoldMs = w.Number("holdMs", MinHold, MaxMs);
                b.PriorityMs = w.Number("priorityMs", 0, MaxPriority, 3000);
                b.RestMs = w.Number("restMs", 0, MaxMs, 10000);
                b.Busy = w.Text("busy", MaxText, "Someone else is at it.");
                b.Rest = w.Text("rest", MaxText, "It is someone else's turn.");
                ReadOffer(w, b);
                w.Done();
            }
            o.Done();
            return b;
        }

        private void CheckBoards(PluginJson o)
        {
            foreach (var b in def.Boards)
            {
                var its = def.Devices.Where(d => d.Value.Board == b.Key).ToList();
                if (its.Count == 0) throw new PluginJson(new JObject(), o.At + ", boards." + b.Key).Refuse("no device is of this board");
                var turns = its.FirstOrDefault(d => d.Value.Turns);
                if (b.Value.HoldMs > 0 && turns.Value != null) throw new PluginJson(new JObject(), o.At + ", devices." + turns.Key).Refuse("it has turns, and its board has an owner; only one goes");
            }
        }

        private PluginTable ReadTable(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var t = new PluginTable { Inputs = new List<string>() };
            foreach (var i in o.List("inputs", MaxInputs))
            {
                string name = i.Type == JTokenType.String ? (string)i : "";
                if (name.Length < 1 || name.Length > 32 || name.Any(char.IsControl)) throw o.Refuse("an input is not a text of 1 to 32 characters");
                if (t.Inputs.Contains(name)) throw o.Refuse("the input \"" + name + "\" is there twice");
                t.Inputs.Add(name);
            }
            if (t.Inputs.Count == 0) throw o.Refuse("it has no inputs");
            var rows = o.List("next", MaxStates);
            if (rows.Count == 0) throw o.Refuse("next has no states");
            if (rows.Count * t.Inputs.Count > MaxCells) throw o.Refuse("it has " + rows.Count * t.Inputs.Count + " cells (states times inputs); " + MaxCells + " at most");
            t.Next = new int[rows.Count][];
            for (int s = 0; s < rows.Count; s++)
            {
                var row = rows[s] as JArray;
                if (row == null || row.Count != t.Inputs.Count) throw o.Refuse("next, state " + s + " is not a list of " + t.Inputs.Count + ", one for each input");
                t.Next[s] = new int[row.Count];
                for (int i = 0; i < row.Count; i++)
                {
                    int to = o.Value(row[i], "next, state " + s + ", input " + t.Inputs[i]);
                    if (to < -1 || to >= rows.Count) throw o.Refuse("next, state " + s + ", input " + t.Inputs[i] + ": there is no state " + to + "; -1 or 0 to " + (rows.Count - 1));
                    t.Next[s][i] = to;
                }
            }
            t.Start = o.Number("start", 0, rows.Count - 1, 0);
            if (o.Has("score"))
            {
                var score = o.List("score", MaxStates);
                if (score.Count != rows.Count) throw o.Refuse("score has " + score.Count + " numbers for " + rows.Count + " states");
                t.Score = score.Select((n, s) => o.Value(n, "score, state " + s)).ToArray();
                if (t.Score.Any(n => n < -MaxScore || n > MaxScore)) throw o.Refuse("a score is not " + -MaxScore + " to " + MaxScore);
            }
            if (o.Has("board"))
            {
                t.Board = Owned(o, "board");
                if (t.Score == null) throw o.Refuse("it has a board and no score, so nothing in it is progress");
                if (!boardsOfTables.Add(t.Board)) throw o.Refuse("another table is the board \"" + t.Board + "\"'s already");
            }
            if (o.Has("stateVar")) t.StateVar = o.Known(o.Take("stateVar"), def.Vars, "the variable");
            if (o.Has("scoreVar"))
            {
                if (t.Score == null) throw o.Refuse("it has a scoreVar and no score");
                t.ScoreVar = o.Known(o.Take("scoreVar"), def.Vars, "the variable");
            }
            o.Done();
            return t;
        }

        private string Owned(PluginJson o, string field)
        {
            string board = o.Known(o.Take(field), def.Boards, "the board");
            if (def.Boards[board].HoldMs == 0) throw o.Refuse("the board \"" + board + "\" has no owner");
            return board;
        }

        private PluginCountdown ReadCountdown(PluginJson owner)
        {
            var o = new PluginJson(owner.Take("countdown"), owner.At + ", countdown");
            plugin.Controls(o.At);
            if (owner.Has("waitMs")) throw owner.Refuse("it has waitMs and countdown; only one goes");
            var c = new PluginCountdown { Ms = o.Number("ms", 0, 60000), LongestMs = o.Number("longestMs", 1000, MaxLongest), GraceMs = o.Number("graceMs", 0, MaxGrace, 1500) };
            c.Threshold = o.Has("threshold") ? o.Real(o.Take("threshold"), 0f, MaxMargin, "threshold") : 1.5f;
            if (c.LongestMs < c.Ms) throw o.Refuse("longestMs is less than ms");
            o.Done();
            return c;
        }

        private PluginStamp ReadStamp(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var s = new PluginStamp();
            ReadShape(o, s);
            var state = new JObject();
            if (o.Has("object") && o.Take("object").Type == JTokenType.Null) throw o.Refuse("a stamp takes no object away");
            foreach (var f in new[] { "ground", "object" }) if (o.Has(f)) state[f] = o.Take(f);
            s.State = ReadState(state, at);
            s.Ms = o.Number("ms", 100, MaxMs);
            s.DeferMs = o.Number("deferMs", 0, MaxPriority, 0);
            s.Margin = ReadMargin(o);
            s.Ring = o.Number("ring", 0, MaxRing, 1);
            o.Done();
            return s;
        }

        private static void ReadShape(PluginJson o, PluginStamp s)
        {
            s.Squares = new List<PluginSpot>();
            var rows = o.List("shape", MaxStampSide);
            foreach (var row in rows)
            {
                string line = row.Type == JTokenType.String ? (string)row : "";
                if (line.Length < 1 || line.Length > MaxStampSide || line.Any(c => c != 'x' && c != '.')) throw o.Refuse("a row of shape is not 1 to " + MaxStampSide + " of x and .");
                if (s.Height > 0 && line.Length != s.Width) throw o.Refuse("the rows of shape are not of one length");
                s.Width = line.Length;
                for (int x = 0; x < line.Length; x++) if (line[x] == 'x') s.Squares.Add(new PluginSpot { X = x, Y = s.Height });
                s.Height++;
            }
            if (s.Squares.Count == 0) throw o.Refuse("shape has no x");
        }

        private static float ReadMargin(PluginJson o) { return o.Has("margin") ? o.Real(o.Take("margin"), 0f, MaxMargin, "margin") : Margin; }

        private PluginPrompt ReadPrompt(JToken v, string at)
        {
            var o = new PluginJson(v, at);
            var p = new PluginPrompt { Ms = o.Number("ms", 100, MaxMs) };
            switch (o.OneOf("say", "note", "steps"))
            {
                case "say":
                    p.Say = o.Text("say", MaxText);
                    if (o.Has("from")) p.From = o.Text("from", 40);
                    break;
                case "note": p.Note = o.Known(o.Take("note"), def.Notes, "the note"); break;
                default:
                    p.Steps = o.Known(o.Take("steps"), def.Steps, "the steps");
                    p.Done = o.Number("done", 0, def.Steps[p.Steps].Count - 1, 0);
                    break;
            }
            o.Done();
            return p;
        }

        private void ReadControlsWhen(PluginRule r, PluginJson o, string kind)
        {
            plugin.Controls(o.At);
            switch (kind)
            {
                case "taken": r.When = PluginEvent.Taken; r.Subject = Owned(o, kind); break;
                case "offered": r.When = PluginEvent.Offered; r.Subject = Owned(o, kind); break;
                case "released": r.When = PluginEvent.Released; r.Subject = Owned(o, kind); break;
                case "playerTimer": r.When = PluginEvent.PlayerTimer; r.Subject = o.Text(kind, 32); break;
                case "playerTimerLost": r.When = PluginEvent.PlayerTimerLost; r.Subject = o.Text(kind, 32); break;
                case "counting":
                    r.When = PluginEvent.Counting;
                    r.Subject = o.Known(o.Take(kind), def.Gatherings, "the gathering");
                    if (def.Gatherings[r.Subject].Countdown == null) throw o.Refuse("the gathering \"" + r.Subject + "\" has no countdown");
                    break;
                case "promptEnded": r.When = PluginEvent.PromptEnded; r.Subject = o.Known(o.Take(kind), def.Prompts, "the prompt"); break;
                default:
                    r.When = kind == "stamped" ? PluginEvent.Stamped : kind == "stampDeferred" ? PluginEvent.StampDeferred : kind == "stampSkipped" ? PluginEvent.StampSkipped : PluginEvent.StampEnded;
                    r.Subject = o.Known(o.Take(kind), def.Stamps, "the stamp");
                    break;
            }
        }

        private void ReadPrompted(PluginJson o, PluginCondition c, bool player)
        {
            if (!player) throw o.Refuse("no player makes this happen, so there is no prompt");
            c.Kind = PluginSubject.Prompt;
            c.Subject = o.Known(o.Take("prompt"), def.Prompts, "the prompt");
        }

        private void ReadOccupied(PluginJson o, PluginAction a)
        {
            if (!o.Has("occupied")) return;
            plugin.Controls(o.At);
            string what = o.Text("occupied", 10);
            if (what != "skip" && what != "defer") throw o.Refuse("occupied is skip or defer");
            a.Occupied = what == "skip" ? PluginOccupied.Skip : PluginOccupied.Defer;
            a.Margin = ReadMargin(o);
        }

        private void ReadControlsAction(PluginJson o, PluginAction a, string kind, bool player, PluginRule rule)
        {
            plugin.Controls(o.At);
            switch (kind)
            {
                case "progress":
                    a.Kind = PluginDo.Progress; a.Subject = Owned(o, kind);
                    if (boardsOfTables.Contains(a.Subject)) throw o.Refuse("the board \"" + a.Subject + "\" has a table, and only its score is progress there");
                    break;
                case "release": a.Kind = PluginDo.Release; a.Subject = Owned(o, kind); break;
                case "step":
                    a.Kind = PluginDo.Step; a.Subject = o.Known(o.Take(kind), def.Tables, "the table");
                    a.To = o.Text("input", 32);
                    a.N = def.Tables[a.Subject].Inputs.IndexOf(a.To);
                    if (a.N < 0) throw o.Refuse("the table \"" + a.Subject + "\" has no input \"" + a.To + "\": " + string.Join(", ", def.Tables[a.Subject].Inputs));
                    break;
                case "resetTable": a.Kind = PluginDo.ResetTable; a.Subject = o.Known(o.Take(kind), def.Tables, "the table"); break;
                case "playerTimer":
                    a.Kind = PluginDo.PlayerTimer; a.Subject = o.Text(kind, 32); a.N = o.Number("ms", 1, MaxMs); ReadWho(o, a, player);
                    timersSet.Add(a.Subject);
                    break;
                case "stopPlayerTimer": a.Kind = PluginDo.StopPlayerTimer; a.Subject = o.Text(kind, 32); ReadWho(o, a, player); break;
                case "save":
                    if (!player) throw o.Refuse("no player makes this happen, so there is no place to save");
                    a.Kind = PluginDo.Save; a.Subject = o.Known(o.Take(kind), def.Points, "the point");
                    break;
                case "stamp":
                    a.Kind = PluginDo.Stamp; a.Subject = o.Known(o.Take(kind), def.Stamps, "the stamp");
                    if (o.OneOf("at", "point") == "at") a.At = Spot(o, "at");
                    else if (o.Take("point").Type != JTokenType.Object) a.Saved = o.Known(o.Take("point"), def.Points, "the point");
                    else
                    {
                        var p = new PluginJson(o.Take("point"), o.At + ", point");
                        ReadStampPoint(p, a, rule);
                        p.Done();
                    }
                    a.Fight = o.Has("fight") ? Enemy(o, "fight") : a.SavedBy;
                    if (a.Fight == null && (rule.When == PluginEvent.Phase || rule.When == PluginEvent.PhaseEnded || rule.When == PluginEvent.Warned)) a.Fight = rule.Subject.Substring(0, rule.Subject.IndexOf('|'));
                    break;
                case "cancelStamp": a.Kind = PluginDo.CancelStamp; a.Subject = o.Known(o.Take(kind), def.Stamps, "the stamp"); break;
                case "prompt": a.Kind = PluginDo.Prompt; a.Subject = o.Known(o.Take(kind), def.Prompts, "the prompt"); ReadWho(o, a, player); break;
                default: a.Kind = PluginDo.EndPrompt; a.Subject = o.Known(o.Take(kind), def.Prompts, "the prompt"); ReadWho(o, a, player); break;
            }
        }

        private void CheckStarted(PluginJson o)
        {
            var lost = def.Rules.FirstOrDefault(r => (r.When == PluginEvent.PlayerTimer || r.When == PluginEvent.PlayerTimerLost) && !timersSet.Contains(r.Subject));
            if (lost != null) throw o.Refuse("the rule \"" + lost.Name + "\" waits for the player's timer \"" + lost.Subject + "\", which no rule sets");
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
