using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class InnerWorkings
    {

        private double clock;
        private readonly List<KeyValuePair<double, Action>> later = new List<KeyValuePair<double, Action>>();

        internal void After(double ms, Action a) { later.Add(new KeyValuePair<double, Action>(clock + ms, a)); }

        private sealed class Stage
        {
            public string Name;
            public float X, Y;
            public double R;
            public Entity Dot;
            public string BorderKind;
            public Rect Border;
            public readonly List<Entity> BorderParts = new List<Entity>();
            public double Length;
            public readonly List<KeyValuePair<double, Action>> Events = new List<KeyValuePair<double, Action>>();
            public bool Proceeded;
            public double Clock;
            public int Next;
            public bool HasBorder { get { return BorderKind != null; } }
        }

        private readonly List<Stage> stages = new List<Stage>();

        internal bool Running;
        internal string LastStage = "idle";
        private readonly List<KeyValuePair<Entity, int>> resetDots = new List<KeyValuePair<Entity, int>>();

        private Entity Bp(string name, float x, float y) { return Part("TM Location Breakpoint " + name, x, y); }

        private Entity bpReadA, bpReadB, bpDecimal, bpCopy, bpBinary, masterA, masterB, convertOverseer, negHandler, choiceOverseer,
            transferOverseer, enableOverseer, copyOverseer, base2Overseer, resetOverseer, outputSign;

        private void FindSpeakers()
        {
            bpReadA = Bp("Display Read A", 66.5f, 53.5f);
            bpReadB = Bp("Display Read B", 104.5f, 53.5f);
            bpDecimal = Bp("Decimal Transfer", 85.5f, 41.5f);
            bpCopy = Bp("Isolated Module Copy", 85.5f, 27.5f);
            bpBinary = Bp("Binary Conversion", 66.5f, 18.5f);
            masterA = Part("TM Base10 Conversion Master", 83.5f, 40.5f);
            masterB = Part("TM Base10 Conversion Master", 121.5f, 40.5f);
            convertOverseer = Part("TM Base10 Convert Overseer", 85.5f, 53.5f);
            negHandler = Part("TM Negativity Input Handler", 85.5f, 51.5f);
            choiceOverseer = Part("TM Arithmetic Operation Choice Overseer", 85.5f, 52.5f);
            transferOverseer = Part("TM Global Register Transfer Conversion To Arithmetic Module Overseer", 85.5f, 39.5f);
            enableOverseer = Part("TM Arithmetic Enable Overseer", 85.5f, 38.5f);
            copyOverseer = Part("TM Isolated Module Copy Overseer", 85.5f, 30.5f);
            base2Overseer = Part("TM Base2 To Base10 Overseer", 85.5f, 22.5f);
            resetOverseer = Part("TM Calculation Reset Overseer", 85.5f, 21.5f);
            outputSign = Part("TM DispSeg N", 52.5f, 10.5f);
        }

        private static string ModuleOf(Op op) { return op == Op.Add || op == Op.Subtract ? "Isolated Module AddSub" : op == Op.Multiply ? "Isolated Module Mul" : "Isolated Module DivMod"; }
        private static float[] ModuleSpot(Op op) { return op == Op.Add || op == Op.Subtract ? new[] { 104.5f, 23.5f } : op == Op.Multiply ? new[] { 66.5f, 33.5f } : new[] { 104.5f, 33.5f }; }
        private static string Label(Op op) { return new[] { "Add", "Sub", "Mul", "Div", "Mod" }[(int)op]; }
        private static int SideOf(Op op) { return op == Op.Multiply ? 0 : 1; }
        private static float[] RowsOf(Op op) { return op == Op.Add || op == Op.Subtract ? new[] { 21.5f, 25.5f } : op == Op.Multiply ? new[] { 30.5f, 34.5f } : new[] { 29.5f, 33.5f }; }

        private int a, b, result;
        private Op op;
        private bool oneConverted;

        internal bool TryStart()
        {
            if (Running || resetDots.Count > 0) return false;
            int? na = Operand(0), nb = Operand(1);
            if (na == null || nb == null) return false;
            int r;
            if (Compute(na.Value, Operator, nb.Value, out r) != null) return false;
            op = Operator;
            a = na.Value; b = nb.Value; result = r;
            ChatterTidy();
            ChatterStages = ChatterLines = ChatterBeams = ChatterMade = ChatterBits = 0;
            Running = true;
            oneConverted = false;
            LastStage = "start";
            for (int i = 0; i < 13; i++) Locked[i] = true;
            After(130, () =>
            {
                for (int i = 0; i < 12; i++) Say(Blockers[i], "Blocking");
                Say(bpReadB, "Listening for player nearby!");
                Open(ReadB());
            });
            After(340, () =>
            {
                Say(Blockers[12], "Blocking");
                Say(bpReadA, "Listening for player nearby!");
                Open(ReadA());
            });
            After(540, () => Say(startSignal, "Awaiting Reset!"));
            return true;
        }

        internal static string Compute(long oa, Op op, long ob, out int result)
        {
            result = 0;
            bool addSub = op == Op.Add || op == Op.Subtract;
            long lo = addSub ? -32768 : -65536, hi = addSub ? 32767 : 65535;
            if (oa < lo || oa > hi || ob < lo || ob > hi) return "range";
            if ((op == Op.Divide || op == Op.Remainder) && ob == 0) return "zero";
            long r = op == Op.Add ? oa + ob : op == Op.Subtract ? oa - ob : op == Op.Multiply ? oa * ob : op == Op.Divide ? oa / ob : oa % ob;
            if (r < lo || r > hi) return "range";
            result = (int)r;
            return null;
        }

        private Stage NewStage(string name, float x, float y, double r, string border, Rect rect, double length)
        {
            return new Stage { Name = name, X = x, Y = y, R = r, BorderKind = border, Border = rect, Length = length };
        }

        private static void At(Stage s, double ms, Action a) { s.Events.Add(new KeyValuePair<double, Action>(ms, a)); }

        private void Open(Stage s)
        {
            s.Dot = Add("TM Location Waypoint", s.X, s.Y);
            Say(s.Dot, "Require player nearby to complete module operation!");
            s.Events.Sort((p, q) => p.Key.CompareTo(q.Key));
            stages.Add(s);
        }

        private void DotOff(Stage s) { Remove(s.Dot); }

        private void BorderOn(Stage s)
        {
            var r = s.Border;
            for (float x = r.X0; x <= r.X1; x++) { s.BorderParts.Add(Add(s.BorderKind, x, r.Y0)); s.BorderParts.Add(Add(s.BorderKind, x, r.Y1)); }
            for (float y = r.Y0 + 1; y < r.Y1; y++) { s.BorderParts.Add(Add(s.BorderKind, r.X0, y)); s.BorderParts.Add(Add(s.BorderKind, r.X1, y)); }
        }

        private void BorderOff(Stage s)
        {
            foreach (var e in s.BorderParts) Remove(e);
            s.BorderParts.Clear();
        }

        internal void SetRow(int side, float y, int value)
        {
            float x0 = side == 0 ? 81.5f : 119.5f;
            for (int i = 0; i < 16; i++) SetBit(x0 - 2 * i, y, ((value >> i) & 1) != 0);
        }

        internal void SetBit(float x, float y, bool on)
        {
            if (on && Part(BitTrue, x, y) == null) { Unlay(BitFalse, x, y); Lay(BitTrue, x, y); }
            if (!on && Part(BitFalse, x, y) == null) { Unlay(BitTrue, x, y); Lay(BitFalse, x, y); }
        }

        private const string BitTrue = "TM Generic Bit Visual True", BitFalse = "TM Generic Bit Visual False";

        private void Unlay(string name, float x, float y)
        {
            var e = Part(name, x, y);
            if (e == null) return;
            Remove(e);
            laid[name].Remove(Key(x, y));
        }

        private void DigitOutput(int value, float x, float y)
        {
            var digits = Math.Abs(value).ToString();
            var who = Add("TM Digit Output Data Messenger", x, y);
            for (int k = 0; k < digits.Length; k++)
            {
                int d = digits[k] - '0';
                double t0 = k * 1000;
                After(t0, () => Say(who, "Waiting..."));
                for (int bit = 4; bit >= 1; bit--)
                {
                    int bb = bit;
                    After(t0 + 210 + (4 - bit) * 200, () => Say(who, bb + (((d >> (bb - 1)) & 1) != 0 ? "T" : "F")));
                }
            }
            After(digits.Length * 1000 + 200, () => Remove(who));
        }

        private Stage ReadA()
        {
            var s = NewStage("read A", 66.5f, 53.5f, 4.5, "TM Boundary Indicator Conversion Module A", new Rect(47.5f, 39.5f, 84.5f, 66.5f), 157750);
            At(s, 0, () => BorderOn(s));
            At(s, 200, () => Say(bpReadA, "Awaiting Reset!"));
            At(s, 1000, () => DotOff(s));
            At(s, 20330, () => DigitOutput(a, 81.5f, 66.5f));
            At(s, 23970, () => SetRow(0, 63.5f, Math.Abs(a) % 10));
            At(s, 35130, () => { Say(masterA, "FinalDigit"); Say(masterA, "Final Digit!"); });
            At(s, 35330, () => Say(masterA, "Waiting for copy completion..."));
            At(s, 141650, () => SetRow(0, 56.5f, a));
            At(s, 154310, () => { Say(masterA, "DigitModuleDone"); Say(masterA, "Value has been loaded!"); });
            At(s, 157750, () => { BorderOff(s); Converted(); });
            Chatter(s, "read A", a == 3);
            return s;
        }

        private Stage ReadB()
        {
            var s = NewStage("read B", 104.5f, 53.5f, 4.5, "TM Boundary Indicator Conversion Module B", new Rect(85.5f, 39.5f, 122.5f, 66.5f), 118900);
            At(s, 0, () => BorderOn(s));
            At(s, 200, () => Say(bpReadB, "Awaiting Reset!"));
            At(s, 920, () => DotOff(s));
            At(s, 18340, () => DigitOutput(b, 119.5f, 66.5f));
            At(s, 24310, () => SetRow(1, 63.5f, Math.Abs(b) % 10));
            At(s, 32810, () => { Say(masterB, "FinalDigit"); Say(masterB, "Final Digit!"); });
            At(s, 33010, () => Say(masterB, "Waiting for copy completion..."));
            At(s, 57970, () => { Say(masterB, "CopyDone"); Say(masterB, "Resetting base10 module registers, starting digit module final multiply"); });
            At(s, 58170, () => Say(masterB, "Waiting for multiply completion"));
            At(s, 102920, () => SetRow(1, 56.5f, b));
            At(s, 115470, () => { Say(masterB, "DigitModuleDone"); Say(masterB, "Value has been loaded!"); });
            At(s, 118900, () => { BorderOff(s); Converted(); });
            Chatter(s, "read B", b == 2);
            return s;
        }

        private void Converted()
        {
            if (!oneConverted) { oneConverted = true; Say(convertOverseer, "One Base10 Conversion Done"); return; }
            After(200, () => Say(convertOverseer, "BothDone"));
            After(1410, () => { Say(convertOverseer, "Awaiting negativity handler"); Open(Negativity()); });
        }

        private Stage Negativity()
        {
            var s = NewStage("negativity", 85.5f, 51.5f, 2.8, null, default(Rect), 0);
            At(s, 0, () => { Say(negHandler, "Awaiting Reset!"); DotOff(s); });
            At(s, 610, () =>
            {
                Say(convertOverseer, "Awaiting Reset!");
                foreach (var bl in Blockers) Say(bl, "Awaiting Reset");
            });
            At(s, 810, () => Say(choiceOverseer, Label(op)));
            At(s, 1020, () => { Say(bpDecimal, "Require player nearby to proceed"); Open(Decimal()); });
            At(s, 1420, () => Say(choiceOverseer, "Awaiting Reset!"));
            return s;
        }

        private Stage Decimal()
        {
            var s = NewStage("decimal transfer", 85.5f, 41.5f, 4.5, "TM Boundary Indicator Global Copy", new Rect(83.5f, 39.5f, 87.5f, 43.5f), 16310);
            var rows = RowsOf(op);
            At(s, 0, () => { BorderOn(s); Say(bpDecimal, "Proceed!"); });
            At(s, 200, () => { Say(transferOverseer, "Enable Global Copy from conversion registers!"); Say(bpDecimal, "Awaiting Reset!"); });
            At(s, 1000, () => DotOff(s));
            At(s, 1300, () => Say(transferOverseer, "Awaiting Copy Complete!"));
            At(s, 1410, () => SetRow(SideOf(op), rows[0], a));
            At(s, 2130, () => SetRow(SideOf(op), rows[1], b));
            At(s, 16310, () => { Say(transferOverseer, "Conversion Register Copy Completed. Proceed with Aritmetic"); BorderOff(s); });
            At(s, 16510, () => Say(enableOverseer, "Enabled Arithmetic Overseer!"));
            At(s, 16710, () => Say(transferOverseer, "Awaiting Reset!"));
            At(s, 17320, () =>
            {
                SetRow(0, 56.5f, 0);
                SetRow(1, 56.5f, 0);
                var spot = ModuleSpot(op);
                Say(Bp(ModuleOf(op), spot[0], spot[1]), "Require player nearby to proceed");
                Open(Module());
            });
            At(s, 17720, () => Say(enableOverseer, "Awaiting Reset!"));
            Chatter(s, "decimal", CapturesRun);
            return s;
        }

        private Stage Module()
        {
            var spot = ModuleSpot(op);
            var bp = Bp(ModuleOf(op), spot[0], spot[1]);
            var s = NewStage(ModuleOf(op), spot[0], spot[1], 4.5, "TM Boundary Indicator Generic",
                new Rect(spot[0] - 18, spot[1] - 4, spot[0] + 18, spot[1] + 4), 28030);
            At(s, 0, () => { BorderOn(s); Say(bp, "Proceed"); });
            At(s, 200, () => Say(bp, "Awaiting Reset!"));
            At(s, 1000, () => DotOff(s));
            At(s, 4670, () => SetRow(SideOf(op), RowsOf(op)[0], result));
            At(s, 28030, () => BorderOff(s));
            At(s, 28230, () => { Say(bpCopy, "Require player nearby to proceed"); Open(Copy()); });
            Chatter(s, "module", CapturesRun);
            return s;
        }

        private Stage Copy()
        {
            var s = NewStage("module copy", 85.5f, 27.5f, 4.5, "TM Boundary Indicator Global Copy", new Rect(83.5f, 25.5f, 87.5f, 29.5f), 16950);
            At(s, 0, () => { BorderOn(s); Say(bpCopy, "Proceed"); Say(copyOverseer, "Active"); });
            At(s, 200, () => Say(bpCopy, "Awaiting Reset!"));
            At(s, 1000, () => { DotOff(s); Say(copyOverseer, "Awaiting Copy Complete"); });
            At(s, 2020, () => SetRow(0, 16.5f, result));
            At(s, 16950, () => { BorderOff(s); Say(copyOverseer, "Enabling Binary Conversion!"); });
            At(s, 17150, () =>
            {
                Say(bpBinary, "Require player nearby to proceed");
                Say(copyOverseer, "Awaiting Reset!");
                Open(Binary());
            });
            Chatter(s, "copy", CapturesRun);
            return s;
        }

        private const double FirstDivision = 31560, Division = 29220;

        private Stage Binary()
        {
            var digits = Math.Abs(result).ToString();
            int n = digits.Length;
            double last = FirstDivision + (n - 1) * Division;
            var s = NewStage("binary conversion", 66.5f, 18.5f, 4.5, "TM Boundary Indicator Generic", new Rect(48.5f, 5.5f, 84.5f, 25.5f), last + 22620);
            Entity carriage = null, enabler = null;
            At(s, 0, () => { BorderOn(s); Say(bpBinary, "Proceed"); Say(base2Overseer, result < 0 ? "True" : "False"); });
            At(s, 200, () => Say(bpBinary, "Awaiting Reset!"));
            At(s, 400, () => { carriage = Add("TM Division Enabler Carriage", 80.5f, 22.5f); Say(carriage, "BaseTen"); });
            At(s, 1000, () => DotOff(s));
            At(s, 2140, () => Say(base2Overseer, "Awaiting reset!"));
            At(s, 2340, () =>
            {
                enabler = Add("TM Division Enabler", 81.5f, 21.5f);
                Say(enabler, "Context?"); Say(enabler, "BaseTen"); Say(enabler, "Throwing Zero MSNGR");
            });
            double[] zeroAt = { 4570, 5790, 7000, 8320, 9430 };
            for (int k = 0; k < 5; k++)
            {
                int kk = k, d = 4 - k;
                Entity writer = null;
                At(s, zeroAt[k] - 810, () => writer = Add("TM Display Digit Zero Writer", 56.5f + 5 * d, 10.5f));
                At(s, zeroAt[k], () =>
                {
                    WriteDigit(2, d, 0);
                    if (kk == 0) SetMinus(2, false);
                    Say(Readonly[d], "Zero"); Say(Readonly[d], "Zero");
                });
                At(s, zeroAt[k] + 810, () => { Say(Readonly[d], "Idle"); if (kk < 4) Remove(writer); });
                if (k == 4) At(s, 9830, () => { Say(writer, "Stop"); Remove(writer); });
            }
            for (int k = 0; k < n; k++)
            {
                int d = 4 - k, value = digits[n - 1 - k] - '0';
                double at = FirstDivision + k * Division;
                Entity writer = null;
                At(s, at, () => Say(enabler, "DivDone"));
                At(s, at + 210, () => Say(enabler, "TestZero"));
                At(s, at + 2240, () => { writer = Add("TM Display Digit Writer", 56.5f + 5 * d, 10.5f); Say(writer, "Context?"); });
                At(s, at + 2640, () => Say(writer, DigitNames[value]));
                At(s, at + 3250, () => Say(writer, DigitNames[value]));
                At(s, at + 3460, () =>
                {
                    WriteDigit(2, d, value);
                    if (result < 0) SetMinus(2, true);
                    Say(Readonly[d], DigitNames[value]); Say(Readonly[d], DigitNames[value]);
                });
                At(s, at + 4260, () => { Say(Readonly[d], "Idle"); Remove(writer); });
            }
            At(s, FirstDivision + 1630, () => SetRow(0, 16.5f, 0));
            At(s, last + 8320, () => { Say(enabler, "Zero"); Say(enabler, "Done"); });
            At(s, last + 22420, () => { Say(enabler, "CopyDone"); Say(enabler, "CopyDone"); });
            At(s, last + 22620, () => { BorderOff(s); Remove(carriage); Remove(enabler); Reset(); });
            Chatter(s, "binary", result == 1);
            return s;
        }

        private static readonly float[][] ResetSpots =
        {
            new[] { 56.5f, 10.5f }, new[] { 61.5f, 10.5f }, new[] { 66.5f, 10.5f }, new[] { 71.5f, 10.5f }, new[] { 76.5f, 10.5f },
            new[] { 84.5f, 10.5f }, new[] { 85.5f, 22.5f }, new[] { 85.5f, 30.5f }, new[] { 85.5f, 38.5f }, new[] { 85.5f, 39.5f },
            new[] { 85.5f, 51.5f }, new[] { 85.5f, 52.5f }, new[] { 85.5f, 53.5f }, new[] { 83.5f, 54.5f }, new[] { 119.5f, 19.5f },
            new[] { 121.5f, 26.5f }, new[] { 121.5f, 54.5f }, new[] { 86.5f, 75.5f }
        };

        private void Reset()
        {
            LastStage = "reset";
            Running = false;
            Say(resetOverseer, "Calculation complete: Reset Signal Sent!");
            for (int i = 0; i < ResetSpots.Length; i++) ResetDot(ResetSpots[i][0], ResetSpots[i][1], -1);
            for (int i = 0; i < 13; i++) ResetDot(BlockerSpots[i][0], BlockerSpots[i][1], i);
            After(610, () => Say(outputSign, Minus[2] ? "True" : "False"));
            After(2040, () => { Say(copyOverseer, "Idle"); Say(transferOverseer, "Idle"); });
            ChatterAfterReset(result == 1);
        }

        private bool CapturesRun { get { return a == 3 && b == 2 && op == Op.Subtract; } }

        private void ResetDot(float x, float y, int blocker)
        {
            var dot = Add("TM Location Waypoint", x, y);
            Say(dot, "Require player nearby to complete module operation!");
            resetDots.Add(new KeyValuePair<Entity, int>(dot, blocker));
        }

        private void StepRun(int dt)
        {
            double step = dt * Speed;
            clock += step;
            for (int i = 0; i < later.Count; i++)
                if (later[i].Key <= clock)
                {
                    var act = later[i].Value;
                    later.RemoveAt(i--);
                    act();
                }
            for (int k = 0, open = stages.Count; k < open; k++)
            {
                var s = stages[k];
                if (!s.Proceeded)
                {
                    if (!AnyPlayerNear(s.X, s.Y, s.R)) continue;
                    s.Proceeded = true;
                    LastStage = s.Name;
                }
                else if (s.Clock >= s.Length || !s.HasBorder || AnyPlayerInside(s.Border)) s.Clock += step;
                while (s.Next < s.Events.Count && s.Events[s.Next].Key <= s.Clock) s.Events[s.Next++].Value();
                if (s.Next >= s.Events.Count) { stages.RemoveAt(k--); open--; }
            }
            for (int i = 0; i < resetDots.Count; i++)
            {
                var dot = resetDots[i].Key;
                if (!AnyPlayerNear(dot.X, dot.Y, 1.0)) continue;
                Remove(dot);
                int bl = resetDots[i].Value;
                if (bl >= 0) { Locked[bl] = false; Say(Blockers[bl], "Idle"); }
                resetDots.RemoveAt(i--);
                if (resetDots.Count == 0) LastStage = "idle";
            }
        }

        internal string RunText()
        {
            var open = string.Join(";", stages.Select(s => s.Name + (s.Proceeded ? "@" + (int)s.Clock : "?") + (s.BorderParts.Count > 0 ? "+border" : "")));
            return "stage=" + LastStage.Replace(' ', '_') + " running=" + Running + " open=" + (open.Length > 0 ? open.Replace(' ', '_') : "-")
                + " resetdots=" + resetDots.Count + " locked=" + Locked.Count(l => l);
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
