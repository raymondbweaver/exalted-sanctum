using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class InnerWorkings
    {
        internal enum Op { Add, Subtract, Multiply, Divide, Remainder }

        internal static readonly string[] SegNames = { "T", "TL", "TR", "M", "BL", "BR", "B" };

        private static readonly int[][] SegTiles =
        {
            new[] { 1, 0, 2, 0 }, new[] { 0, 1, 0, 2 }, new[] { 3, 1, 3, 2 }, new[] { 1, 3, 2, 3 }, new[] { 0, 4, 0, 5 }, new[] { 3, 4, 3, 5 },
            new[] { 1, 6, 2, 6 }
        };

        internal static readonly bool[][] Glyphs =
        {
            G("T TL TR BL BR B"), G("TR BR"), G("T TR M BL B"), G("T TR M BR B"), G("TL TR M BR"), G("T TL M BR B"), G("T TL M BL BR B"),
            G("T TR BR"), G("T TL TR M BL BR B"), G("T TL TR M BR B")
        };

        internal static readonly string[] DigitNames = { "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };

        private static bool[] G(string lit)
        {
            var on = lit.Split(' ');
            return SegNames.Select(n => on.Contains(n)).ToArray();
        }

        internal static int BoxX(int operand, int digit) { return operand == 0 ? 56 + 6 * digit : operand == 1 ? 94 + 6 * digit : 55 + 5 * digit; }
        internal static int BoxY(int operand) { return operand == 2 ? 7 : 68; }

        private static readonly int[][] SignTiles = { new[] { 52, 71 }, new[] { 90, 71 }, new[] { 51, 10 } };

        internal const int OpX = 85, OpY = 70;
        internal const float ChooserX = 86.5f, ChooserY = 71.5f, StartX = 86.5f, StartY = 75.5f;

        private static readonly string[] OpGlyphs = { ".#.###.#.", "...###...", "#.#.#.#.#", ".u.###.d.", "l.#.#.#.r" };

        private ushort lit, black, floorTile;
        private readonly Dictionary<char, ushort> opPieces = new Dictionary<char, ushort>();

        internal readonly bool[,,] Seg = new bool[3, 5, 7];
        internal readonly bool[] Minus = new bool[3];
        internal Op Operator = Op.Add;

        private sealed class Hittable
        {
            public Entity E;
            public int Hits;
            public long FlashUntil;
            public Action Flip;
            public int Blocker;
        }

        private readonly List<Hittable> hittables = new List<Hittable>();

        internal static readonly float[][] BlockerSpots = Enumerable.Range(0, 5).Select(i => new[] { 57.5f + 6 * i, 71.5f })
            .Concat(Enumerable.Range(0, 5).Select(i => new[] { 95.5f + 6 * i, 71.5f }))
            .Concat(new[] { new[] { 53.5f, 72.5f }, new[] { 91.5f, 72.5f }, new[] { 86.5f, 72.5f } }).ToArray();
        internal new readonly Entity[] Blockers = new Entity[13];
        internal readonly bool[] Locked = new bool[13];

        private Entity negA, negB, chooser, startSignal;
        internal readonly Entity[] Readonly = new Entity[5];

        private void ReadTiles()
        {
            var tiles = Manager.GameData.IdToTileType;
            lit = tiles["Machine Surge Server Tile"];
            black = tiles["Black"];
            floorTile = tiles["Machine Server Tile"];
            opPieces['#'] = lit;
            opPieces['.'] = floorTile;
            opPieces['u'] = tiles["TM Surge Half Up Tile"];
            opPieces['d'] = tiles["TM Surge Half Down Tile"];
            opPieces['r'] = tiles["TM Surge Half Diagonal LR Tile"];
            opPieces['l'] = tiles["TM Surge Half Diagonal UL Tile"];
            for (int o = 0; o < 3; o++)
            {
                for (int d = 0; d < 5; d++)
                    for (int s = 0; s < 7; s++)
                        Seg[o, d, s] = Map[BoxX(o, d) + SegTiles[s][0], BoxY(o) + SegTiles[s][1]].TileId == lit;
                Minus[o] = Map[SignTiles[o][0], SignTiles[o][1]].TileId == lit;
            }
        }

        private void FindParts()
        {
            for (int b = 0; b < 13; b++) Blockers[b] = Part("TM DispSeg Input Blocker", BlockerSpots[b][0], BlockerSpots[b][1]);
            for (int o = 0; o < 2; o++)
                for (int d = 0; d < 5; d++)
                    for (int s = 0; s < 7; s++)
                    {
                        int oo = o, dd = d, ss = s;
                        var e = Part("TM DispSeg " + SegNames[s], BoxX(o, d) + SegTiles[s][2] + 0.5f, BoxY(o) + SegTiles[s][3] + 0.5f);
                        if (e != null) hittables.Add(new Hittable { E = e, Flip = () => FlipSegment(oo, dd, ss), Blocker = o * 5 + d });
                    }
            negA = Part("TM Negative Select Context Object A", 53.5f, 70.5f);
            negB = Part("TM Negative Select Context Object B", 91.5f, 70.5f);
            var signA = Part("TM DispSeg N", 53.5f, 71.5f);
            var signB = Part("TM DispSeg N", 91.5f, 71.5f);
            if (signA != null) hittables.Add(new Hittable { E = signA, Flip = () => FlipSign(0), Blocker = 10 });
            if (signB != null) hittables.Add(new Hittable { E = signB, Flip = () => FlipSign(1), Blocker = 11 });
            chooser = Part("TM Arithmetic Operation Chooser", ChooserX, ChooserY);
            if (chooser != null) hittables.Add(new Hittable { E = chooser, Flip = NextOperator, Blocker = 12 });
            startSignal = Part("TM Calculation Start Signal", StartX, StartY);
            for (int d = 0; d < 5; d++) Readonly[d] = Part("TM DispSeg Readonly", 56.5f + 5 * d, 10.5f);
            foreach (var h in hittables)
                if (h.E is Enemy) h.Hits = ((Enemy)h.E).HitsTaken;
            FindSpeakers();
        }

        private void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

        internal void SetSegment(int o, int d, int s, bool on)
        {
            Seg[o, d, s] = on;
            int x = BoxX(o, d), y = BoxY(o);
            SetGround(x + SegTiles[s][0], y + SegTiles[s][1], on ? lit : black);
            SetGround(x + SegTiles[s][2], y + SegTiles[s][3], on ? lit : black);
        }

        internal void SetMinus(int o, bool on)
        {
            Minus[o] = on;
            for (int i = 0; i < 3; i++) SetGround(SignTiles[o][0] + i, SignTiles[o][1], on ? lit : black);
        }

        internal void WriteDigit(int o, int d, int value)
        {
            for (int s = 0; s < 7; s++) SetSegment(o, d, s, Glyphs[value][s]);
        }

        private void FlipSegment(int o, int d, int s) { SetSegment(o, d, s, !Seg[o, d, s]); }

        private void FlipSign(int o)
        {
            SetMinus(o, !Minus[o]);
            var who = o == 0 ? negA : negB;
            string text = Minus[o] ? "Negative" : "Positive";
            After(200, () => Say(who, text));
        }

        private void NextOperator()
        {
            Operator = (Op)(((int)Operator + 1) % 5);
            DrawOperator();
            Say(chooser, Operator.ToString());
        }

        internal void DrawOperator()
        {
            string g = OpGlyphs[(int)Operator];
            for (int i = 0; i < 9; i++) SetGround(OpX + i % 3, OpY + i / 3, opPieces[g[i]]);
        }

        private void StepPanel(RealmTime time)
        {
            long now = time.tickTimes;
            foreach (var h in hittables)
            {
                var en = h.E as Enemy;
                if (en == null || en.Owner != this || en.HitsTaken == h.Hits) continue;
                h.Hits = en.HitsTaken;
                if (en.HP < en.MaxHP) { en.HP = en.MaxHP; en.UpdateCount++; }
                if (Locked[h.Blocker] || now < h.FlashUntil) continue;
                h.FlashUntil = now + 600;
                en.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = 600 });
                h.Flip();
            }
        }

        internal int DigitAt(int o, int d)
        {
            for (int v = 0; v < 10; v++)
            {
                bool same = true;
                for (int s = 0; s < 7 && same; s++) same = Seg[o, d, s] == Glyphs[v][s];
                if (same) return v;
            }
            return -1;
        }

        internal int? Operand(int o)
        {
            int v = 0;
            for (int d = 0; d < 5; d++)
            {
                int g = DigitAt(o, d);
                if (g < 0) return null;
                v = v * 10 + g;
            }
            return Minus[o] ? -v : v;
        }

        internal string PanelText()
        {
            Func<int, string> show = o => (Minus[o] ? "-" : "+") + string.Concat(Enumerable.Range(0, 5).Select(d => DigitAt(o, d) < 0 ? "?" : DigitAt(o, d).ToString()));
            return "A=" + show(0) + " op=" + Operator + " B=" + show(1) + " out=" + show(2);
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
