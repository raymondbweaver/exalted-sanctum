using System.Collections.Generic;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private sealed class Table
        {
            public PluginTable Def;
            public int State, Revision;
            public int Expected;
        }

        private readonly Dictionary<string, Table> tables = new Dictionary<string, Table>();
        private bool input;

        private void PrepareControls()
        {
            foreach (var t in def.Tables)
            {
                tables[t.Key] = new Table { Def = t.Value, State = t.Value.Start };
                if (t.Value.StateVar != null) vars[t.Value.StateVar] = t.Value.Start;
                if (t.Value.ScoreVar != null) vars[t.Value.ScoreVar] = t.Value.Score[t.Value.Start];
            }
            foreach (var p in def.Points) points[p.Key] = p.Value;
        }

        private void Input(PluginEvent what, string subject, Player player)
        {
            foreach (var t in tables.Values) t.Expected = t.Revision;
            input = true;
            try { Fire(what, subject, player); }
            finally { input = false; }
        }

        private void Step(string name, int by, Player player)
        {
            var t = tables[name];
            if (input && t.Expected != t.Revision) { Complain("the table \"" + name + "\" was to take a second step for one input; it takes one"); return; }
            int next = t.Def.Next[t.State][by];
            if (next < 0) return;
            Enter(t, next);
            if (t.Def.Board != null)
            {
                var b = boards[t.Def.Board];
                if (b.Owner != 0 && (player == null || player.AccountId == b.Owner) && t.Def.Score[next] > b.Best)
                {
                    b.Best = t.Def.Score[next];
                    Progress(t.Def.Board, player);
                }
            }
            TellTable(t, next);
        }

        private void ResetTable(string name)
        {
            var t = tables[name];
            Enter(t, t.Def.Start);
            TellTable(t, t.Def.Start);
        }

        private void Enter(Table t, int state)
        {
            t.State = state;
            t.Revision++;
            if (t.Def.Board != null) boards[t.Def.Board].Changed = true;
        }

        private void TellTable(Table t, int state)
        {
            if (t.Def.ScoreVar != null) SetVar(t.Def.ScoreVar, t.Def.Score[state]);
            if (t.Def.StateVar != null) SetVar(t.Def.StateVar, state);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
