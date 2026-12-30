using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private readonly Dictionary<int, PluginPanelMessage> devicePanels = new Dictionary<int, PluginPanelMessage>();

        internal void ForgetPluginPanels()
        {
            devicePanels.Clear();
            if (PluginNoteOpen) infoPopup = null;
        }

        private bool PluginNoteOpen { get { return infoPopup != null && infoPopup.Kind == PluginNote; } }
        private const string PluginNote = "PluginNote";

        internal void OnPluginPanel(PluginPanelPacket p)
        {
            var m = p.Message;
            if (m == null) { Debug.LogWarning("[panels] dropped: " + p.Wrong); return; }
            switch (m.Kind)
            {
                case PluginPanelKind.Device: devicePanels[m.Device] = m; break;
                case PluginPanelKind.Steps: DungeonProgress.Set(m.Title, m.Count, m.Done, m.Text); break;
                case PluginPanelKind.StepsGone: DungeonProgress.Hide(); break;
                case PluginPanelKind.Note:
                case PluginPanelKind.PictureNote:
                    PictureOf(m);
                    var note = new ActivateInfo { Kind = PluginNote };
                    note.Attributes["title"] = m.Title;
                    note.Attributes["text"] = m.Text;
                    infoPopup = note;
                    infoScroll = 0f;
                    infoOpenedFor = m.Device == 0 ? null : world.Find(m.Device);
                    break;
                case PluginPanelKind.NoteGone:
                    string open;
                    if (PluginNoteOpen && infoPopup.Attributes.TryGetValue("title", out open) && open == m.Title) infoPopup = null;
                    break;
            }
        }

        private bool HasDevicePanel(WorldObject o) { return devicePanels.ContainsKey(o.Id); }

        private bool DrawDevicePanel(WorldObject o, Vector2 mouse, Event e)
        {
            PluginPanelMessage m;
            if (!devicePanels.TryGetValue(o.Id, out m)) return false;
            var labels = new string[m.Buttons.Length];
            var closed = new bool[m.Buttons.Length];
            for (int i = 0; i < labels.Length; i++) { labels[i] = m.Buttons[i].Label; closed[i] = !m.Buttons[i].Open; }
            int pressed = InteractionPanel(m.Title, m.Text, Grey, mouse, e, labels, closed);
            if (pressed >= 0) host.Send(new PluginPressPacket { Device = o.Id, Button = (byte)pressed });
            return true;
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
