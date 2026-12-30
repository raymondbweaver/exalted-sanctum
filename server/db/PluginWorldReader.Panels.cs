using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using ExaltedSanctum.Protocol;

namespace db
{
    internal sealed partial class PluginWorldReader
    {
        private const string ReadButton = "read";
        private const int MaxNoteLines = 100;

        private void ReadPanel(PluginJson o, PluginDevice d)
        {
            if (o.Has("panel") && o.Has("note")) throw o.Refuse("it has panel and note; only one goes");
            if (o.Has("note"))
            {
                d.Note = o.Known(o.Take("note"), def.Notes, "the note");
                d.Panel = new PluginPanel { Title = def.Notes[d.Note].Title, Text = "" };
                d.Panel.Buttons.Add(new PluginPanelButton { Name = ReadButton, Label = "Read", If = new List<PluginCondition>() });
                return;
            }
            if (!o.Has("panel")) return;
            var p = new PluginJson(o.Take("panel"), o.At + ", panel");
            plugin.Panels(p.At);
            d.Panel = new PluginPanel { Title = Plain(p, "title", PluginPanelRules.MaxTitle), Text = p.Has("text") ? Plain(p, "text", PluginPanelRules.MaxText) : "" };
            var list = p.List("buttons", PluginPanelRules.MaxButtons);
            if (list.Count == 0) throw p.Refuse("it has no buttons");
            for (int i = 0; i < list.Count; i++)
            {
                var b = new PluginJson(list[i], p.At + ", button " + (i + 1));
                var button = new PluginPanelButton { Name = b.Text("name", 32), Label = Plain(b, "label", PluginPanelRules.MaxLabel), If = ReadConditions(b, true) };
                if (d.Panel.Buttons.Any(x => x.Name == button.Name)) throw b.Refuse("the name \"" + button.Name + "\" is there twice");
                b.Done();
                d.Panel.Buttons.Add(button);
            }
            p.Done();
        }

        private PluginSteps ReadSteps(JToken v, string at)
        {
            plugin.Panels(at);
            var o = new PluginJson(v, at);
            var s = new PluginSteps { Title = Plain(o, "title", PluginPanelRules.MaxStepTitle) };
            if (o.OneOf("count", "names") == "count") s.Count = o.Number("count", 1, PluginPanelRules.MaxSteps);
            else
            {
                s.Names = o.List("names", PluginPanelRules.MaxSteps).Select((n, i) =>
                    Plain(new PluginJson(new JObject { ["name"] = n }, at + ", names " + (i + 1)), "name", PluginPanelRules.MaxStepName)).ToList();
                s.Count = s.Names.Count;
                if (s.Count == 0) throw o.Refuse("it names no steps");
            }
            o.Done();
            return s;
        }

        private PluginNote ReadNote(JToken v, string at)
        {
            plugin.Panels(at);
            var o = new PluginJson(v, at);
            var n = new PluginNote { Title = Plain(o, "title", PluginPanelRules.MaxNoteTitle), Picture = ReadNotePicture(o, at) };
            var lines = o.Take("text") as JArray;
            if (lines == null) n.Text = Plain(o, "text", PluginPanelRules.MaxNote);
            else
            {
                o.ListOf(lines, MaxNoteLines, "text");
                if (lines.Any(l => l.Type != JTokenType.String || ((string)l).Any(char.IsControl))) throw o.Refuse("a line of text is not plain text");
                n.Text = string.Join("\n", lines.Select(l => ((string)l).TrimEnd()));
                if (n.Text.Trim().Length == 0 || n.Text.Length > PluginPanelRules.MaxNote) throw o.Refuse("text is not a text of 1 to " + PluginPanelRules.MaxNote + " characters");
                NoMarkup(o, "text", n.Text);
            }
            o.Done();
            return n;
        }

        private static string Plain(PluginJson o, string field, int max)
        {
            string s = o.Text(field, max);
            NoMarkup(o, field, s);
            return s;
        }

        private static void NoMarkup(PluginJson o, string field, string s)
        {
            if (s.IndexOfAny(new[] { '<', '>', '\\' }) >= 0 || s.Contains("{color") || s.Contains("{/color")) throw o.Refuse(field + " holds <, >, \\ or a colour tag; panels show plain text");
        }

        private string UsedDevice(PluginJson o)
        {
            string d = o.Known(o.Take("used"), def.Devices, "the device");
            if (def.Devices[d].Panel != null) throw o.Refuse("the device \"" + d + "\" has a panel or a note: its buttons are \"pressed\", it is not \"used\"");
            return d;
        }

        private string Pressed(PluginJson o)
        {
            string d = o.Known(o.Take("of"), def.Devices, "the device"), button = o.Text("pressed", 32);
            var panel = def.Devices[d].Panel;
            if (panel == null || panel.Buttons.All(b => b.Name != button))
                throw o.Refuse("the device \"" + d + "\" has no button \"" + button + "\": " + (panel == null ? "it has no panel" : string.Join(", ", panel.Buttons.Select(b => b.Name))));
            return d + "|" + button;
        }

        private void ReadStepsAction(PluginJson o, PluginAction a)
        {
            a.Kind = PluginDo.Steps;
            a.Subject = o.Known(o.Take("steps"), def.Steps, "the steps");
            if (o.OneOf("done", "next") == "next") { Yes(o, "next"); a.N = -1; }
            else a.N = o.Number("done", 0, def.Steps[a.Subject].Count);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
