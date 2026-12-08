using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks
    {
        private sealed class Piece
        {
            public string Name;
            public bool Room;
            public int Left, Top, Right, Bottom;
            public int SeedX, SeedY;
            public char In, Out;
            public int InLine, InMid, OutLine, OutMid;
            public int[] Cells;
        }

        private static Piece P(string name, bool room, int l, int t, int r, int b, int sx, int sy, string inDoor, string outDoor)
        {
            var p = new Piece { Name = name, Room = room, Left = l, Top = t, Right = r, Bottom = b, SeedX = sx, SeedY = sy, In = '-', Out = '-' };
            if (inDoor != null) { var f = inDoor.Split(','); p.In = f[0][0]; p.InLine = int.Parse(f[1]); p.InMid = int.Parse(f[2]); }
            if (outDoor != null) { var f = outDoor.Split(','); p.Out = f[0][0]; p.OutLine = int.Parse(f[1]); p.OutMid = int.Parse(f[2]); }
            return p;
        }

        private static readonly Piece[] Pieces =
        {
            P("start", true, 370, 255, 410, 292, 390, 278, null, "S,292,390"),
            P("belts-south", false, 364, 293, 410, 330, 390, 300, "N,293,390", "W,364,318"),
            P("x-room", true, 316, 285, 363, 350, 339, 318, "E,363,318", "W,316,318"),
            P("laser-way", false, 258, 305, 315, 330, 290, 318, "E,315,318", "W,258,318"),
            P("cross-room", true, 200, 294, 257, 350, 243, 318, "E,257,318", "N,294,243"),
            P("belts-north", false, 230, 255, 269, 293, 243, 280, "S,293,243", "E,269,269"),
            P("circle-room", true, 270, 210, 330, 285, 299, 248, "W,270,269", "W,270,227"),
            P("belts-west", false, 241, 218, 269, 236, 255, 227, "E,269,227", "W,241,227"),
            P("l-room", true, 205, 216, 240, 245, 225, 230, "E,240,227", "N,216,217"),
            P("belts-bend", false, 191, 180, 230, 215, 217, 200, "S,215,217", "W,191,191"),
            P("machine", true, 100, 160, 190, 220, 131, 191, "E,190,191", null),
        };

        private const int Size = 512;

        private static readonly object cutLock = new object();
        private static JArray walkDict;
        private static ushort[] walkIdx;
        private static int emptyIdx;
        private static List<Piece[]> fits;
        internal static int Orders { get; private set; }

        internal string[] RoomOrder { get; private set; }
        private readonly Dictionary<string, IntPoint> moves = new Dictionary<string, IntPoint>();

        internal int OrderPick = -1;

        private static void Cut()
        {
            lock (cutLock)
            {
                if (fits != null) return;
                string json;
                using (var s = typeof(RealmManager).Assembly.GetManifestResourceStream(MAP))
                using (var r = new StreamReader(s)) json = r.ReadToEnd();
                var o = JObject.Parse(json);
                walkDict = (JArray)o["dict"];
                byte[] raw = db.Zlib.Decompress(Convert.FromBase64String((string)o["data"]));
                walkIdx = new ushort[Size * Size];
                for (int i = 0; i < walkIdx.Length; i++) walkIdx[i] = (ushort)((raw[2 * i] << 8) | raw[2 * i + 1]);
                var filled = walkDict.Select(e => e is JObject && !string.IsNullOrEmpty((string)e["ground"])).ToArray();
                emptyIdx = Array.FindIndex(filled, f => !f);
                foreach (var p in Pieces)
                {
                    var seen = new HashSet<int> { p.SeedX + p.SeedY * Size };
                    var queue = new Queue<int>(seen);
                    while (queue.Count > 0)
                    {
                        int c = queue.Dequeue(), x = c % Size, y = c / Size;
                        foreach (var d in new[] { 1, -1, Size, -Size })
                        {
                            int n = c + d, nx = n % Size, ny = n / Size;
                            if (Math.Abs(nx - x) + Math.Abs(ny - y) != 1) continue;
                            if (nx < p.Left || nx > p.Right || ny < p.Top || ny > p.Bottom || !filled[walkIdx[n]] || !seen.Add(n)) continue;
                            queue.Enqueue(n);
                        }
                    }
                    p.Cells = seen.ToArray();
                }
                var all = new List<Piece[]>();
                var rooms = Pieces.Where(p => p.Room && p.Name != "start" && p.Name != "machine").ToArray();
                var ways = Pieces.Where(p => !p.Room).ToArray();
                foreach (var ro in Permute(rooms))
                    foreach (var wo in Permute(ways))
                    {
                        var seq = new List<Piece> { Pieces[0] };
                        for (int i = 0; i < ways.Length; i++) { seq.Add(wo[i]); if (i < ro.Length) seq.Add(ro[i]); }
                        seq.Add(Pieces[Pieces.Length - 1]);
                        bool facing = true;
                        for (int i = 0; i + 1 < seq.Count && facing; i++) facing = Opposite(seq[i].Out) == seq[i + 1].In;
                        if (facing) all.Add(seq.ToArray());
                    }
                Orders = all.Count;
                fits = all.Where(s => Place(s) != null).ToList();
            }
        }

        private static IEnumerable<Piece[]> Permute(Piece[] items)
        {
            if (items.Length <= 1) { yield return items; yield break; }
            for (int i = 0; i < items.Length; i++)
                foreach (var rest in Permute(items.Where((_, j) => j != i).ToArray()))
                    yield return new[] { items[i] }.Concat(rest).ToArray();
        }

        private static char Opposite(char side)
        {
            switch (side) { case 'N': return 'S'; case 'S': return 'N'; case 'E': return 'W'; case 'W': return 'E'; default: return '?'; }
        }

        private static IntPoint Door(char side, int line, int mid)
        {
            return side == 'E' || side == 'W' ? new IntPoint(line, mid) : new IntPoint(mid, line);
        }

        private static IntPoint Step(char side)
        {
            switch (side) { case 'N': return new IntPoint(0, -1); case 'S': return new IntPoint(0, 1); case 'E': return new IntPoint(1, 0); default: return new IntPoint(-1, 0); }
        }

        private static IntPoint[] Place(Piece[] seq)
        {
            var move = new IntPoint[seq.Length];
            move[seq.Length - 1] = new IntPoint(0, 0);
            for (int i = seq.Length - 2; i >= 0; i--)
            {
                var next = seq[i + 1];
                var into = Door(next.In, next.InLine, next.InMid);
                var outOf = Door(seq[i].Out, seq[i].OutLine, seq[i].OutMid);
                var step = Step(seq[i].Out);
                move[i] = new IntPoint(into.X + move[i + 1].X - step.X - outOf.X, into.Y + move[i + 1].Y - step.Y - outOf.Y);
            }
            var owner = new Dictionary<int, int>();
            for (int i = 0; i < seq.Length; i++)
                foreach (int c in seq[i].Cells)
                {
                    int x = c % Size + move[i].X, y = c / Size + move[i].Y;
                    if (x < 1 || y < 1 || x >= Size - 1 || y >= Size - 1) return null;
                    owner[x + y * Size] = i;
                }
            foreach (var kv in owner)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int j;
                        if (owner.TryGetValue(kv.Key + dx + dy * Size, out j) && Math.Abs(j - kv.Value) > 1) return null;
                    }
            return move;
        }

        private string LayMap()
        {
            Cut();
            Piece[] seq;
            if (OrderPick == -2) seq = fits.First(s => s.SequenceEqual(Pieces));
            else if (OrderPick >= 0) seq = fits[OrderPick % fits.Count];
            else seq = fits[new Random().Next(fits.Count)];
            var move = Place(seq);
            RoomOrder = seq.Select(p => p.Name).ToArray();
            moves.Clear();
            for (int i = 0; i < seq.Length; i++) moves[seq[i].Name] = move[i];
            if (move[0].X != 0 || move[0].Y != 0) log.Error("Kogbold Steamworks: the start room moved by " + move[0].X + "," + move[0].Y);
            var data = new byte[Size * Size * 2];
            for (int i = 0; i < Size * Size; i++) { data[2 * i] = (byte)(emptyIdx >> 8); data[2 * i + 1] = (byte)emptyIdx; }
            for (int i = 0; i < seq.Length; i++)
                foreach (int c in seq[i].Cells)
                {
                    int to = c + move[i].X + move[i].Y * Size;
                    data[2 * to] = (byte)(walkIdx[c] >> 8);
                    data[2 * to + 1] = (byte)walkIdx[c];
                }
            return JsonConvert.SerializeObject(new { width = Size, height = Size, dict = walkDict, data = db.Zlib.Compress(data) });
        }

        internal void Moved(ref float x, ref float y)
        {
            int tx = (int)x, ty = (int)y, c = tx + ty * Size;
            var p = Pieces.FirstOrDefault(q => Array.IndexOf(q.Cells, c) >= 0)
                ?? Pieces.FirstOrDefault(q => tx >= q.Left && tx <= q.Right && ty >= q.Top && ty <= q.Bottom);
            IntPoint m;
            if (p == null || !moves.TryGetValue(p.Name, out m)) return;
            x += m.X;
            y += m.Y;
        }

        internal string Layout()
        {
            return RoomOrder == null ? "-" : string.Join(",", RoomOrder.Select(n => n + ":" + moves[n].X + ":" + moves[n].Y));
        }

        internal string Fits()
        {
            Cut();
            int at = RoomOrder == null ? -1 : fits.FindIndex(s => s.Select(p => p.Name).SequenceEqual(RoomOrder));
            return fits.Count + "/" + Orders + "@" + at;
        }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
