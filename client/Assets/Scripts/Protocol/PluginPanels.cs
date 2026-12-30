using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ExaltedSanctum.Protocol
{
    public static class PluginPanelRules
    {
        public const string Feature = "panels.1", PictureFeature = "panels.2";
        public const int MaxCells = 12;
        public const int MaxTitle = 30, MaxText = 120, MaxButtons = 3, MaxLabel = 16;
        public const int MaxStepTitle = 26, MaxSteps = 20, MaxStepName = 34;
        public const int MaxNoteTitle = 40, MaxNote = 2000;
        public const int MaxSent = 4000;
        public const float TellRange = 6f;
    }

    public enum PluginPanelKind : byte { Device = 1, Steps = 2, StepsGone = 3, Note = 4, NoteGone = 5, PictureNote = 6 }

    public sealed class PluginNotePicture
    {
        public string Content = "";
        public int Index, Count = 1, Across = 1;
    }

    public struct PluginButton
    {
        public string Label;
        public bool Open;
    }

    public sealed class PluginPanelMessage
    {
        public PluginPanelKind Kind;
        public int Device;
        public string Title = "", Text = "";
        public PluginButton[] Buttons = new PluginButton[0];
        public int Count, Done;
        public PluginNotePicture Picture;

        public byte[] ToBytes()
        {
            var body = new MemoryStream();
            body.WriteByte((byte)Kind);
            if (Kind == PluginPanelKind.StepsGone) return body.ToArray();
            if (Kind != PluginPanelKind.Steps) for (int shift = 24; shift >= 0; shift -= 8) body.WriteByte((byte)(Device >> shift));
            WriteText(body, Title);
            WriteText(body, Text);
            if (Kind == PluginPanelKind.Steps) { body.WriteByte((byte)Count); body.WriteByte((byte)Done); }
            if (Kind == PluginPanelKind.PictureNote)
            {
                WriteText(body, Picture.Content);
                body.WriteByte((byte)(Picture.Index >> 8)); body.WriteByte((byte)Picture.Index); body.WriteByte((byte)Picture.Count); body.WriteByte((byte)Picture.Across);
            }
            if (Kind == PluginPanelKind.Device)
            {
                body.WriteByte((byte)Buttons.Length);
                foreach (var b in Buttons) { WriteText(body, b.Label); body.WriteByte((byte)(b.Open ? 1 : 0)); }
            }
            return body.ToArray();
        }

        private static void WriteText(MemoryStream body, string s)
        {
            s = s ?? "";
            var bytes = Encoding.UTF8.GetBytes(s.Length > PluginPanelRules.MaxSent ? s.Substring(0, PluginPanelRules.MaxSent) : s);
            body.WriteByte((byte)(bytes.Length >> 8));
            body.WriteByte((byte)bytes.Length);
            body.Write(bytes, 0, bytes.Length);
        }

        private sealed class Reader
        {
            public byte[] Data;
            public int At;
            public byte Byte()
            {
                if (At >= Data.Length) throw new EndOfStreamException();
                return Data[At++];
            }
            public int Int()
            {
                int n = 0;
                for (int i = 0; i < 4; i++) n = n << 8 | Byte();
                return n;
            }
            public string Text()
            {
                int n = Byte() << 8;
                n |= Byte();
                if (At + n > Data.Length) throw new EndOfStreamException();
                At += n;
                return Encoding.UTF8.GetString(Data, At - n, n);
            }
        }

        public static PluginPanelMessage Read(byte[] bytes, out string wrong)
        {
            try
            {
                var r = new Reader { Data = bytes ?? new byte[0] };
                var m = new PluginPanelMessage { Kind = (PluginPanelKind)r.Byte() };
                wrong = m.ReadRest(r);
                if (wrong == null && r.At != r.Data.Length) wrong = "it goes on after its end";
                return wrong == null ? m : null;
            }
            catch (IOException) { wrong = "it is cut off"; return null; }
        }

        private string ReadRest(Reader r)
        {
            if (Kind == PluginPanelKind.StepsGone) return null;
            if (Kind < PluginPanelKind.Device || Kind > PluginPanelKind.PictureNote) return "kind " + (byte)Kind;
            if (Kind != PluginPanelKind.Steps) Device = r.Int();
            Title = r.Text();
            Text = r.Text();
            if (Title.Length > PluginPanelRules.MaxSent || Text.Length > PluginPanelRules.MaxSent) return "a text of over " + PluginPanelRules.MaxSent;
            if (Kind == PluginPanelKind.Steps)
            {
                Count = r.Byte();
                Done = r.Byte();
                if (Count < 1 || Count > PluginPanelRules.MaxSteps || Done > Count) return "step " + Done + " of " + Count;
            }
            if (Kind == PluginPanelKind.PictureNote)
            {
                Picture = new PluginNotePicture { Content = r.Text(), Index = r.Byte() << 8 | r.Byte(), Count = r.Byte(), Across = r.Byte() };
                if (!PluginEffectRules.IsContentId(Picture.Content) || Picture.Count < 1 || Picture.Count > PluginPanelRules.MaxCells || Picture.Across < 1 || Picture.Count % Picture.Across != 0) return "its picture is not sound";
            }
            if (Kind != PluginPanelKind.Device) return null;
            int n = r.Byte();
            if (n < 1 || n > PluginPanelRules.MaxButtons) return n + " buttons";
            var all = new List<PluginButton>(n);
            for (int i = 0; i < n; i++) all.Add(new PluginButton { Label = r.Text(), Open = r.Byte() != 0 });
            Buttons = all.ToArray();
            return null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
