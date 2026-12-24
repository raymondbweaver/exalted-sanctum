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
        public const string SOLO_MAP = "wServer.realm.worlds.kogbold-solo.jm";
        public const string A1_MAP = "wServer.realm.worlds.kogbold-a1.jm";
        public const string A2_MAP = "wServer.realm.worlds.kogbold-a2.jm";

        private sealed class Piece
        {
            public string Name, Kind;
            public bool Room;
            public int Map;
            public int Left, Top, Right, Bottom;
            public int SeedX, SeedY;
            public Doorway[] Doors;
            public int[] Cells;
            public int[] From;
            public BossTurn Turn;
        }

        private sealed class Doorway
        {
            public char Side;
            public int Line, Mid;
        }

        private static Piece P(int map, string name, string kind, bool room, int l, int t, int r, int b, int sx, int sy, params string[] doors)
        {
            return new Piece
            {
                Name = name, Kind = kind, Room = room, Map = map, Left = l, Top = t, Right = r, Bottom = b, SeedX = sx, SeedY = sy,
                Doors = doors.Select(d => d.Split(',')).Select(f => new Doorway { Side = f[0][0], Line = int.Parse(f[1]), Mid = int.Parse(f[2]) }).ToArray()
            };
        }

        private static readonly Piece[] Pieces =
        {
            P(0, "start", "start", true, 370, 255, 410, 292, 390, 278, "S,292,390"),
            P(0, "belts-south", "belts-south", false, 364, 293, 410, 330, 390, 300, "N,293,390", "W,364,318"),
            P(0, "x-room", "x-room", true, 316, 285, 363, 350, 339, 318, "E,363,318", "W,316,318"),
            P(0, "laser-way", "laser-way", false, 258, 305, 315, 330, 290, 318, "E,315,318", "W,258,318"),
            P(0, "cross-room", "cross-room", true, 200, 294, 257, 350, 243, 318, "E,257,318", "N,294,243"),
            P(0, "belts-north", "belts-north", false, 230, 255, 269, 293, 243, 280, "S,293,243", "E,269,269"),
            P(0, "circle-room", "circle-room", true, 270, 210, 330, 285, 299, 248, "W,270,269", "W,270,227"),
            P(0, "belts-west", "belts-west", false, 241, 218, 269, 236, 255, 227, "E,269,227", "W,241,227"),
            P(0, "l-room", "l-room", true, 205, 216, 240, 245, 225, 230, "E,240,227", "N,216,217"),
            P(0, "belts-bend", "belts-bend", false, 191, 180, 230, 215, 217, 200, "S,215,217", "W,191,191"),
            P(0, "machine", "machine", true, 100, 160, 190, 220, 131, 191, "E,190,191"),
            P(1, "start-east", "start", true, 85, 300, 122, 352, 109, 330, "E,122,331"),
            P(1, "green-room", "green-room", true, 152, 302, 215, 368, 180, 330, "W,152,331", "N,302,181"),
            P(1, "dark-room", "dark-room", true, 208, 248, 237, 301, 220, 277, "W,208,277", "E,237,277"),
            P(1, "belts-maze", "belts-maze", false, 238, 262, 255, 292, 245, 277, "W,238,277", "E,255,277"),
            P(1, "cross-room-2", "cross-room", true, 256, 246, 285, 306, 270, 277, "W,256,277", "E,285,277"),
            P(1, "laser-long", "laser-long", false, 286, 262, 388, 292, 330, 277, "W,286,277", "E,388,277"),
            P(1, "l-room-2", "l-room", true, 389, 260, 424, 292, 400, 264, "W,389,277", "N,260,393"),
            P(1, "belts-up", "belts-up", false, 380, 233, 406, 259, 393, 245, "S,259,393", "N,233,393"),
            P(2, "start-west", "start", true, 457, 249, 490, 301, 470, 279, "W,457,280"),
            P(2, "green-room-3", "green-room", true, 342, 251, 398, 317, 370, 279, "E,398,280", "N,251,371"),
            P(2, "belt-hall", "belt-hall", true, 308, 212, 344, 240, 326, 226, "W,308,226", "E,344,226"),
            P(2, "belts-long", "belts-long", false, 242, 212, 307, 240, 270, 226, "W,242,226", "E,307,226"),
            P(2, "vent-round", "vent-round", true, 141, 205, 182, 248, 160, 226, "W,141,226", "E,182,226"),
            P(2, "belts-gate", "belts-gate", false, 110, 205, 140, 248, 125, 226, "W,110,226", "E,140,226"),
            P(3, "circle-room-3", "circle-room", true, 218, 198, 278, 265, 247, 228, "N,198,267", "W,218,249"),
            P(3, "x-room-3", "x-room", true, 152, 216, 199, 273, 175, 249, "E,199,249", "S,273,175"),
            P(3, "belts-down", "belts-down", false, 169, 274, 183, 299, 176, 286, "N,274,175", "S,299,175"),
            P(3, "ring-room", "ring-room", true, 146, 300, 201, 356, 175, 315, "N,300,175", "E,201,327"),
            P(3, "u-room", "u-room", true, 231, 315, 252, 356, 240, 327, "W,231,327", "E,252,327"),
            P(3, "belts-east", "belts-east", false, 253, 318, 282, 336, 268, 327, "W,253,327", "E,282,327"),
        };

        private static readonly int[][] StartSpots = { new[] { 390, 278 }, new[] { 109, 330 }, new[] { 470, 279 }, new[] { 227, 172 } };
        private const int Size = 512, Rooms = 4, Ways = 5;

        private static readonly object cutLock = new object();
        private static JArray dict;
        private static ushort[][] idx;
        private static int emptyIdx;
        private static Piece machinePiece;

        internal string[] RoomOrder { get; private set; }
        private readonly Dictionary<string, IntPoint> moves = new Dictionary<string, IntPoint>();
        private int tries;

        internal int OrderPick = -1;

        internal readonly HashSet<string> Prefer = new HashSet<string>();

        private static void Cut()
        {
            lock (cutLock)
            {
                if (dict != null) return;
                var merged = new JArray();
                var at = new Dictionary<string, int>();
                var maps = new[] { MAP, SOLO_MAP, A1_MAP, A2_MAP };
                var all = new ushort[maps.Length][];
                var filled = new List<bool>();
                for (int m = 0; m < maps.Length; m++)
                {
                    string json;
                    using (var s = typeof(RealmManager).Assembly.GetManifestResourceStream(maps[m]))
                    using (var r = new StreamReader(s)) json = r.ReadToEnd();
                    var o = JObject.Parse(json);
                    var kinds = (JArray)o["dict"];
                    var to = new int[kinds.Count];
                    for (int k = 0; k < kinds.Count; k++)
                    {
                        string key = kinds[k].ToString(Formatting.None);
                        int i;
                        if (!at.TryGetValue(key, out i))
                        {
                            i = merged.Count;
                            at[key] = i;
                            merged.Add(kinds[k]);
                            filled.Add(kinds[k] is JObject && !string.IsNullOrEmpty((string)kinds[k]["ground"]));
                        }
                        to[k] = i;
                    }
                    byte[] raw = db.Zlib.Decompress(Convert.FromBase64String((string)o["data"]));
                    all[m] = new ushort[Size * Size];
                    for (int i = 0; i < Size * Size; i++) all[m][i] = (ushort)to[(raw[2 * i] << 8) | raw[2 * i + 1]];
                }
                emptyIdx = filled.FindIndex(f => !f);
                foreach (var p in Pieces)
                {
                    var map = all[p.Map];
                    var seen = new HashSet<int> { p.SeedX + p.SeedY * Size };
                    var queue = new Queue<int>(seen);
                    while (queue.Count > 0)
                    {
                        int c = queue.Dequeue(), x = c % Size, y = c / Size;
                        foreach (var d in new[] { 1, -1, Size, -Size })
                        {
                            int n = c + d, nx = n % Size, ny = n / Size;
                            if (Math.Abs(nx - x) + Math.Abs(ny - y) != 1) continue;
                            if (nx < p.Left || nx > p.Right || ny < p.Top || ny > p.Bottom || !filled[map[n]] || !seen.Add(n)) continue;
                            queue.Enqueue(n);
                        }
                    }
                    p.Cells = seen.ToArray();
                }
                machinePiece = Pieces.First(p => p.Name == "machine");
                foreach (var t in Turns)
                {
                    t.Tiles = new Dictionary<ushort, ushort>();
                    foreach (ushort k in machinePiece.Cells.Select(c => all[0][c]).Distinct())
                    {
                        var kind = merged[k] as JObject;
                        string to;
                        if (kind == null || (string)kind["ground"] == null || !t.Decor.TryGetValue((string)kind["ground"], out to)) continue;
                        var turned = (JObject)kind.DeepClone();
                        turned["ground"] = to;
                        string key = turned.ToString(Formatting.None);
                        int i;
                        if (!at.TryGetValue(key, out i))
                        {
                            i = merged.Count;
                            at[key] = i;
                            merged.Add(turned);
                            filled.Add(true);
                        }
                        t.Tiles[k] = (ushort)i;
                    }
                }
                idx = all;
                dict = merged;
            }
        }

        private static char Opposite(char side)
        {
            switch (side) { case 'N': return 'S'; case 'S': return 'N'; case 'E': return 'W'; case 'W': return 'E'; default: return '?'; }
        }

        private static IntPoint At(Doorway d)
        {
            return d.Side == 'E' || d.Side == 'W' ? new IntPoint(d.Line, d.Mid) : new IntPoint(d.Mid, d.Line);
        }

        private static IntPoint Step(char side)
        {
            switch (side) { case 'N': return new IntPoint(0, -1); case 'S': return new IntPoint(0, 1); case 'E': return new IntPoint(1, 0); default: return new IntPoint(-1, 0); }
        }

        private sealed class Placed
        {
            public Piece Piece;
            public Doorway In;
            public IntPoint Move;
        }

        private List<Placed> Chain(Random rnd, IList<Piece> fixedOrder)
        {
            Cut();
            var owner = new int[Size * Size];
            var back = new List<Placed>();
            var boss = TurnedMachine(turn);
            var machine = new Placed { Piece = boss, In = boss.Doors[0], Move = new IntPoint(0, 0) };
            if (Claim(owner, machine, 1) == null) return null;
            back.Add(machine);
            tries = 0;
            return Extend(rnd, owner, back, fixedOrder) ? Enumerable.Reverse(back).ToList() : null;
        }

        private bool Extend(Random rnd, int[] owner, List<Placed> back, IList<Piece> fixedOrder)
        {
            int placed = back.Count - 1;
            if (placed == Rooms + Ways + 1) return true;
            if (++tries > 4000) return false;
            bool wantStart = placed == Rooms + Ways, wantRoom = placed % 2 == 1;
            var next = back[back.Count - 1];
            var used = new HashSet<string>(back.Select(b => b.Piece.Room ? b.Piece.Kind : b.Piece.Name));
            IEnumerable<Piece> pool;
            if (fixedOrder != null) pool = new[] { fixedOrder[fixedOrder.Count - 2 - placed] };
            else
                pool = Pieces.Where(p => p != machinePiece && (wantStart ? p.Kind == "start" : p.Kind != "start" && p.Room == wantRoom)
                        && !used.Contains(p.Room ? p.Kind : p.Name))
                    .OrderBy(p => (Prefer.Contains(p.Name) ? 0 : 1) * 1000.0 + rnd.NextDouble()).ToList();
            foreach (var p in pool)
            {
                foreach (var outDoor in p.Doors.Where(d => d.Side == Opposite(next.In.Side)).OrderBy(d => rnd.Next()))
                {
                    Doorway inDoor = p.Kind == "start" ? null : p.Doors.FirstOrDefault(d => d != outDoor);
                    if (p.Kind != "start" && inDoor == null) continue;
                    var into = At(next.In);
                    var from = At(outDoor);
                    var step = Step(outDoor.Side);
                    var cand = new Placed
                    {
                        Piece = p, In = inDoor,
                        Move = new IntPoint(into.X + next.Move.X - step.X - from.X, into.Y + next.Move.Y - step.Y - from.Y)
                    };
                    var took = Claim(owner, cand, back.Count + 1);
                    if (took == null) continue;
                    back.Add(cand);
                    if (Extend(rnd, owner, back, fixedOrder)) return true;
                    back.RemoveAt(back.Count - 1);
                    foreach (int c in took) owner[c] = 0;
                }
            }
            return false;
        }

        private static List<int> Claim(int[] owner, Placed p, int me)
        {
            var took = new List<int>(p.Piece.Cells.Length);
            foreach (int c in p.Piece.Cells)
            {
                int x = c % Size + p.Move.X, y = c / Size + p.Move.Y;
                bool ok = x >= 1 && y >= 1 && x < Size - 1 && y < Size - 1;
                for (int dx = -1; dx <= 1 && ok; dx++)
                    for (int dy = -1; dy <= 1 && ok; dy++)
                    {
                        int o = owner[x + dx + (y + dy) * Size];
                        ok = o == 0 || o == me || (o == me - 1 && (dx != 0 || dy != 0));
                    }
                if (!ok)
                {
                    foreach (int t in took) owner[t] = 0;
                    return null;
                }
                owner[x + y * Size] = me;
                took.Add(x + y * Size);
            }
            return took;
        }

        private string LayMap()
        {
            Cut();
            int seed = OrderPick >= 0 ? OrderPick : wServer.logic.Behavior.Random.Next();
            List<Placed> chain = null;
#pragma warning disable S2245
            turn = OrderPick == -2 ? Turns[0] : PickTurn(new Random(seed));
            if (OrderPick != -2)
                for (int attempt = 0; attempt < 20 && chain == null; attempt++) chain = Chain(new Random(seed + attempt * 7919), null);
            if (chain == null)
            {
                if (OrderPick != -2) log.Error("Kogbold Steamworks: no layout for seed " + seed + " (" + turn.Name + "); the party walk's");
                turn = Turns[0];
                chain = Chain(new Random(0), Pieces.Where(p => p.Map == 0).ToList());
#pragma warning restore S2245
            }
            RoomOrder = chain.Select(c => c.Piece.Name).ToArray();
            moves.Clear();
            foreach (var c in chain) moves[c.Piece.Name] = c.Move;
            var start = chain[0];
            SpawnX = StartSpots[start.Piece.Map][0] + start.Move.X + 0.5f;
            SpawnY = StartSpots[start.Piece.Map][1] + start.Move.Y + 0.5f;
            var data = new byte[Size * Size * 2];
            for (int i = 0; i < Size * Size; i++) { data[2 * i] = (byte)(emptyIdx >> 8); data[2 * i + 1] = (byte)emptyIdx; }
            foreach (var c in chain)
                for (int n = 0; n < c.Piece.Cells.Length; n++)
                {
                    int cell = c.Piece.Cells[n], to = cell + c.Move.X + c.Move.Y * Size;
                    ushort k = idx[c.Piece.Map][c.Piece.From != null ? c.Piece.From[n] : cell], turned;
                    if (c.Piece.Turn != null && c.Piece.Turn.Tiles.TryGetValue(k, out turned)) k = turned;
                    data[2 * to] = (byte)(k >> 8);
                    data[2 * to + 1] = (byte)k;
                }
            return JsonConvert.SerializeObject(new { width = Size, height = Size, dict, data = db.Zlib.Compress(data) });
        }

        internal bool Moved(int map, ref float x, ref float y)
        {
            int tx = (int)x, ty = (int)y, c = tx + ty * Size;
            var p = Pieces.FirstOrDefault(q => q.Map == map && Array.IndexOf(q.Cells, c) >= 0)
                ?? Pieces.FirstOrDefault(q => q.Map == map && tx >= q.Left && tx <= q.Right && ty >= q.Top && ty <= q.Bottom);
            IntPoint m;
            if (p != null && p == machinePiece)
            {
                ToWorld(ref x, ref y);
                return true;
            }
            if (p == null || !moves.TryGetValue(p.Name, out m)) return false;
            x += m.X;
            y += m.Y;
            return true;
        }

        internal bool Moved(ref float x, ref float y)
        {
            return Moved(0, ref x, ref y);
        }

        internal string Layout()
        {
            return RoomOrder == null ? "-" : string.Join(",", RoomOrder.Select(n => n + ":" + moves[n].X + ":" + moves[n].Y));
        }

        internal string Fits()
        {
            Cut();
            return Pieces.Length + "/" + tries;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
