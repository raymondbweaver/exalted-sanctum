using System;
using System.Collections.Generic;
using System.Globalization;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class InnerWorkings
    {
        private sealed class ChatterEv
        {
            public char Kind;
            public int Ms;
            public string Ref;
            public int Name;
            public float X, Y, X2, Y2, Dur;
            public string Text;
        }

        private static Dictionary<string, List<ChatterEv>> chatterScript;
        private static string[] chatterNames;
        private static readonly object chatterLock = new object();

        private static Dictionary<string, List<ChatterEv>> ChatterScript()
        {
            lock (chatterLock)
            {
                if (chatterScript != null) return chatterScript;
                var all = new Dictionary<string, List<ChatterEv>>();
                var names = new List<string>();
                List<ChatterEv> cur = null;
                using (var s = typeof(InnerWorkings).Assembly.GetManifestResourceStream("wServer.realm.worlds.innerworkings.chatter.txt"))
                using (var r = new System.IO.StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        if (line.Length < 2) continue;
                        if (line[0] == 'N') { names.Add(line.Split(new[] { ' ' }, 3)[2]); continue; }
                        if (line[0] == '#')
                        {
                            var h = line.Substring(2);
                            all[h.Substring(0, h.LastIndexOf(' '))] = cur = new List<ChatterEv>();
                            continue;
                        }
                        if (cur == null) continue;
                        char kind = line[0];
                        var p = line.Substring(2).Split(new[] { ' ' }, kind == 'L' ? 3 : 8);
                        var ev = new ChatterEv { Kind = kind, Ms = int.Parse(p[0]) };
                        switch (kind)
                        {
                            case 'A': ev.Ref = p[1]; ev.Name = int.Parse(p[2]); ev.X = F(p[3]); ev.Y = F(p[4]); break;
                            case 'M': ev.Ref = p[1]; ev.X = F(p[2]); ev.Y = F(p[3]); break;
                            case 'R': ev.Ref = p[1]; break;
                            case 'V': ev.X = F(p[1]); ev.Y = F(p[2]); ev.Text = p[3]; break;
                            case 'L': ev.Ref = p[1]; ev.Text = p.Length > 2 ? p[2] : ""; break;
                            case 'B': ev.Ref = p[1]; ev.X = F(p[2]); ev.Y = F(p[3]); ev.X2 = F(p[4]); ev.Y2 = F(p[5]); ev.Dur = F(p[6]); break;
                            default: continue;
                        }
                        cur.Add(ev);
                    }
                }
                chatterNames = names.ToArray();
                return chatterScript = all;
            }
        }

        private static float F(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        internal static int ChatterCount(string stage, char kind)
        {
            List<ChatterEv> evs;
            if (!ChatterScript().TryGetValue(stage, out evs)) return 0;
            int n = 0;
            foreach (var e in evs) if (e.Kind == kind) n++;
            return n;
        }

        private readonly Dictionary<string, Entity> chatterParts = new Dictionary<string, Entity>();
        private readonly Dictionary<string, int> chatterPartName = new Dictionary<string, int>();
        private readonly HashSet<string> sceneryGone = new HashSet<string>(), sceneryMoved = new HashSet<string>();
        private int chatterRun;
        internal int ChatterLines, ChatterBeams, ChatterMade, ChatterBits, ChatterStages;

        private void Chatter(Stage s, string stage, bool capturesInput)
        {
            List<ChatterEv> evs;
            if (!capturesInput || !ChatterScript().TryGetValue(stage, out evs) || evs.Count == 0) return;
            ChatterStages++;
            int run = chatterRun;
            foreach (var ev in evs)
            {
                var e = ev;
                At(s, e.Ms, () => { if (run == chatterRun) Play(e); });
            }
        }

        private void ChatterAfterReset(bool capturesInput)
        {
            List<ChatterEv> evs;
            int run = chatterRun, last = 0;
            if (capturesInput && ChatterScript().TryGetValue("reset", out evs))
                foreach (var ev in evs)
                {
                    var e = ev;
                    last = Math.Max(last, e.Ms);
                    After(e.Ms, () => { if (run == chatterRun) Play(e); });
                }
            After(last + 100, () => { if (run == chatterRun) ChatterTidy(); });
        }

        private void Play(ChatterEv e)
        {
            switch (e.Kind)
            {
                case 'A':
                    if (e.Ref[0] == 'd')
                    {
                        if (!chatterParts.ContainsKey(e.Ref))
                        {
                            chatterParts[e.Ref] = Add(chatterNames[e.Name], e.X, e.Y);
                            chatterPartName[e.Ref] = e.Name;
                            ChatterMade++;
                        }
                    }
                    else ShowScenery(e.Ref, e.X, e.Y);
                    break;
                case 'M':
                {
                    var who = Resolve(e.Ref);
                    if (who == null) break;
                    who.Move(e.X, e.Y);
                    who.UpdateCount++;
                    if (e.Ref[0] == 's') sceneryMoved.Add(e.Ref);
                    break;
                }
                case 'R':
                    if (e.Ref[0] == 'd')
                    {
                        Entity part;
                        if (chatterParts.TryGetValue(e.Ref, out part)) { Remove(part); chatterParts.Remove(e.Ref); }
                    }
                    else
                    {
                        var part = Resolve(e.Ref);
                        if (part != null) { Remove(part); sceneryGone.Add(e.Ref); }
                    }
                    break;
                case 'V':
                    SetBit(e.X, e.Y, e.Text == "T");
                    ChatterBits++;
                    break;
                case 'L':
                {
                    var who = Resolve(e.Ref);
                    if (who != null) Say(who, e.Text);
                    else SayUnseen(SpeakerName(e.Ref), e.Text);
                    ChatterLines++;
                    break;
                }
                case 'B':
                {
                    var who = Resolve(e.Ref);
                    BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Throw, TargetId = who == null ? -1 : who.Id, PosA = new Position { X = e.X, Y = e.Y },
                        PosB = new Position { X = e.X2, Y = e.Y2 }, Color = new ARGB(0xFFFFC600), Duration = e.Dur
                    }, null);
                    ChatterBeams++;
                    break;
                }
            }
        }

        private Entity Resolve(string r)
        {
            Entity e;
            if (r[0] == 'd') return chatterParts.TryGetValue(r, out e) && e.Owner == this ? e : null;
            if (r[0] != 's') return null;
            int at = r.IndexOf('@'), comma = r.IndexOf(',', at);
            string name = chatterNames[int.Parse(r.Substring(1, at - 1))];
            float x = F(r.Substring(at + 1, comma - at - 1)), y = F(r.Substring(comma + 1));
            e = Part(name, x, y);
            if ((e == null || e.Owner != this) && (name == BitTrue || name == BitFalse)) e = Part(name == BitTrue ? BitFalse : BitTrue, x, y);
            return e != null && e.Owner == this ? e : null;
        }

        private string SpeakerName(string r)
        {
            int k;
            if (r[0] == 'c') return chatterNames[int.Parse(r.Substring(1))];
            if (r[0] == 'd' && chatterPartName.TryGetValue(r, out k)) return DisplayName(chatterNames[k]);
            if (r[0] == 's') return DisplayName(chatterNames[int.Parse(r.Substring(1, r.IndexOf('@') - 1))]);
            return null;
        }

        private string DisplayName(string id)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return id;
            ObjectDesc desc;
            return Manager.GameData.ObjectDescs.TryGetValue(type, out desc) ? desc.DisplayId ?? desc.ObjectId : id;
        }

        private void SayUnseen(string name, string text)
        {
            if (name == null) return;
            BroadcastPacket(new TextPacket { Name = "#" + name, ObjectId = -1, Stars = -1, BubbleTime = 10, Recipient = "", Text = text, CleanText = "" }, null);
        }

        private void ShowScenery(string r, float x, float y)
        {
            var e = Resolve(r);
            if (e == null)
            {
                int at = r.IndexOf('@'), comma = r.IndexOf(',', at);
                e = Lay(chatterNames[int.Parse(r.Substring(1, at - 1))], F(r.Substring(at + 1, comma - at - 1)), F(r.Substring(comma + 1)));
                sceneryGone.Remove(r);
            }
            if (Math.Abs(e.X - x) > 0.001f || Math.Abs(e.Y - y) > 0.001f) { e.Move(x, y); e.UpdateCount++; sceneryMoved.Add(r); }
        }

        internal void ChatterTidy()
        {
            chatterRun++;
            foreach (var e in chatterParts.Values) Remove(e);
            chatterParts.Clear();
            chatterPartName.Clear();
            foreach (var r in new List<string>(sceneryGone)) ShowScenery(r, Home(r).Key, Home(r).Value);
            foreach (var r in sceneryMoved)
            {
                var e = Resolve(r);
                var h = Home(r);
                if (e != null && (Math.Abs(e.X - h.Key) > 0.001f || Math.Abs(e.Y - h.Value) > 0.001f)) { e.Move(h.Key, h.Value); e.UpdateCount++; }
            }
            sceneryGone.Clear();
            sceneryMoved.Clear();
        }

        private static KeyValuePair<float, float> Home(string r)
        {
            int at = r.IndexOf('@'), comma = r.IndexOf(',', at);
            return new KeyValuePair<float, float>(F(r.Substring(at + 1, comma - at - 1)), F(r.Substring(comma + 1)));
        }

        internal string ChatterText()
        {
            int standing = 0;
            foreach (var e in chatterParts.Values) if (e.Owner == this) standing++;
            return "chatter=" + ChatterStages + "/" + ChatterLines + "/" + ChatterBeams + "/" + ChatterMade + "/" + ChatterBits + " chatterparts=" + standing
                + " scenerygone=" + sceneryGone.Count;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
