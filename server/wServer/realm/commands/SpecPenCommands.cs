using System;
using System.Globalization;
using System.Linq;
using System.Text;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SpecPenCommand : Command
    {
        public SpecPenCommand() : base("specpen", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var pen = new SpectralPenitentiary();
            var words = (args ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int seed;
            if (words.Length > 0 && int.TryParse(words[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out seed)) pen.LayoutSeed = seed;
            if (words.Length > 1) pen.LayoutSlot = SpecPenLayout.SlotNamed(words[1]);
            var world = player.Manager.AddWorld(pen);
            player.SendInfo("SPECPENLAYOUT " + pen.Layout);
            CastleCommand.Go(player, world);
            return true;
        }
    }

    internal class SpecPenInfoCommand : Command
    {
        public SpecPenInfoCommand() : base("specpeninfo", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var pen = player.Owner as SpectralPenitentiary;
            if (pen == null)
            {
                player.SendError("Not in a Spectral Penitentiary.");
                return false;
            }
            string arg = (args ?? "").Trim();
            var sw = pen.Enemies.Values.Where(pen.IsDoorSwitch)
                .OrderBy(e => (e.X - player.X) * (e.X - player.X) + (e.Y - player.Y) * (e.Y - player.Y)).FirstOrDefault();
            if (arg == "hurt" && sw != null) sw.HP = 1;
            if (arg == "hard") pen.SetHard();
            int limit;
            if (arg.StartsWith("limit ", StringComparison.Ordinal) && int.TryParse(arg.Substring(6), NumberStyles.Integer, CultureInfo.InvariantCulture, out limit)) pen.ShortLimit = limit;
            if (arg == "killboss") pen.KillBoss();
            var cell = pen.Enemies.Values.Where(e => e.ObjectDesc?.ObjectId == logic.behaviors.SpecPenCells.SwitchId)
                .OrderBy(e => (e.X - player.X) * (e.X - player.X) + (e.Y - player.Y) * (e.Y - player.Y)).FirstOrDefault();
            if (arg == "hurtcell" && cell != null) cell.HP = 1;
            if (arg == "cleared") ((logic.behaviors.ISpecPenCells)pen).CellsCleared(time);
            SpectralPenitentiary.Branch drawn;
            if (arg.StartsWith("draw ", StringComparison.Ordinal) && Enum.TryParse(arg.Substring(5).Trim(), out drawn)) pen.Draw = drawn;
            var grave = pen.Enemies.Values.Where(e => e.ObjectDesc != null && (logic.behaviors.SpecPenGraves.IsGrave(e.ObjectDesc.ObjectId, true) ||
                    logic.behaviors.SpecPenGraves.IsGrave(e.ObjectDesc.ObjectId, false)))
                .OrderBy(e => (e.X - player.X) * (e.X - player.X) + (e.Y - player.Y) * (e.Y - player.Y)).FirstOrDefault();
            if (arg == "hurtgrave" && grave != null) { grave.Death(time); grave = null; }
            if (arg == "dig")
                foreach (var g in pen.Enemies.Values.Where(e => e.ObjectDesc != null && logic.behaviors.SpecPenGraves.IsGrave(e.ObjectDesc.ObjectId, false)).ToList())
                    g.Death(time);
            if (arg == "tutorial") pen.PylonAccepted(true);
            if (arg == "pylons")
            {
                for (int i = logic.behaviors.SpecPenTorture.Points(pen); i < logic.behaviors.SpecPenTorture.Required; i++)
                    logic.behaviors.SpecPenTorture.Spawn(player, "SpecPen Torture Counter", player.X, player.Y);
                logic.behaviors.SpecPenTortureBar.Points(pen);
                pen.PylonAccepted(false);
            }
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("SPECPEN");
            b.AppendFormat(c, " layout={0}", pen.Layout == null ? "none" : pen.Layout.BossName + ":" + string.Join("", pen.Layout.Inner));
            if (arg.StartsWith("layouts ", StringComparison.Ordinal) && pen.CapturedEast != null) b.Append(Layouts(pen, int.Parse(arg.Substring(8).Trim(), c)));
            if (arg.StartsWith("render ", StringComparison.Ordinal) && pen.CapturedEast != null)
            {
                var w = arg.Substring(7).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var l = w[0] == "first" ? SpecPenLayout.FirstRun() : SpecPenLayout.Draw(int.Parse(w[0], c), pen.CapturedEast, SpectralPenitentiary.Branches[1].Spots, player.Manager.GameData,
                    w.Length > 1 ? SpecPenLayout.SlotNamed(w[1]) : null);
                log4net.LogManager.GetLogger(typeof(SpecPenInfoCommand)).Info("SPECPEN RENDER " + l + "\n" + l.Render(pen.CapturedEast, player.Manager.GameData));
                b.Append(" rendered=" + l.ToString().Replace(' ', '/'));
            }
            b.AppendFormat(c, " size={0},{1} npc={2}", pen.Map.Width, pen.Map.Height, Where(pen, SpectralPenitentiary.Npc));
            b.AppendFormat(c, " waiting={0} branch={1} done={2} dots={3} everywhere={4} boss={5} office={6}", pen.Waiting ? 1 : 0,
                pen.Current == null ? "none" : pen.Current.Branch.ToString(), pen.BranchesDone, pen.Dots, pen.SeenEverywhere.Count,
                pen.Boss == null ? "none" : pen.Boss.Owner == pen ? pen.Boss.X.ToString("0.0", c) + "," + pen.Boss.Y.ToString("0.0", c) : "dead",
                pen.OfficeOpen ? 1 : 0);
            b.AppendFormat(c, " npcstate={0} welcome={1}", pen.NpcNow, pen.InWelcome ? 1 : 0);
            b.AppendFormat(c, " hard={0} scolded={1} limitleft={2} hardbranches={3} bossmax={4}", pen.Hard ? 1 : 0, pen.Scolded ? 1 : 0, pen.LimitLeft,
                pen.HardBranches, pen.Boss is Enemy && pen.Boss.Owner == pen ? ((Enemy)pen.Boss).MaxHP : 0);
            b.AppendFormat(c, " limits={0},{1},{2},{3} hardhp={4}", SpectralPenitentiary.LimitMs(SpectralPenitentiary.Branch.West, 1),
                SpectralPenitentiary.LimitMs(SpectralPenitentiary.Branch.East, 1), SpectralPenitentiary.LimitMs(SpectralPenitentiary.Branch.South, 1),
                SpectralPenitentiary.LimitMs(SpectralPenitentiary.Branch.East, 23), logic.behaviors.SpecPenHealth.HardHp(150000, 24));
            b.AppendFormat(c, " hpscale={0},{1}", logic.behaviors.SpecPenHealth.MinionHp(10000, 24), logic.BehaviorMath.ScaledMaxHp(10000, 0.5, 23));
            b.AppendFormat(c, " npclook={0} tplook={1} fill={2}", pen.NpcLook, pen.TpLook, pen.FloorFillSight ? 1 : 0);
            b.AppendFormat(c, " points={0} bar={1}/{2}", logic.behaviors.SpecPenTorture.Points(pen), logic.behaviors.SpecPenTortureBar.MaxOf(pen),
                logic.behaviors.SpecPenTortureBar.ValueOf(pen));
            b.AppendFormat(c, " graves={0}/{1} gravesleft={2} tutorialleft={3} gardendone={4} gretchwoken={5}", logic.behaviors.SpecPenGraves.MaxOf(pen),
                logic.behaviors.SpecPenGraves.ValueOf(pen), logic.behaviors.SpecPenGraves.Standing(pen, false),
                logic.behaviors.SpecPenGraves.Standing(pen, true), pen.GardenDone ? 1 : 0, pen.GretchWoken ? 1 : 0);
            if (grave != null)
                b.AppendFormat(c, " grave={0:0.0},{1:0.0} graveinv={2}", grave.X, grave.Y, grave.HasConditionEffect(db.ConditionEffects.Invulnerable) ? 1 : 0);
            var floor = pen.Enemies.Values.Cast<Entity>().Concat(pen.StaticObjects.Values).Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("SpecPen TortureBranch Floor Switch ", StringComparison.Ordinal))
                .OrderBy(e => (e.X - player.X) * (e.X - player.X) + (e.Y - player.Y) * (e.Y - player.Y)).FirstOrDefault();
            if (floor != null) b.AppendFormat(c, " floor={0:0.0},{1:0.0} floorbars={2}", floor.X, floor.Y, logic.behaviors.SpecPenTorture.BarsBeside(floor).Count);
            if (sw != null)
            {
                bool inv = sw.HasConditionEffect(db.ConditionEffects.Invulnerable);
                b.AppendFormat(c, " switch={0:0.0},{1:0.0} dist={2:0.0} inv={3} off={4} hp={5} bars={6} partneroff={7}", sw.X, sw.Y,
                    Math.Sqrt((sw.X - player.X) * (sw.X - player.X) + (sw.Y - player.Y) * (sw.Y - player.Y)), inv ? 1 : 0, pen.IsOff(sw) ? 1 : 0,
                    sw.HP, pen.BarsAt(sw), pen.Enemies.Values.Count(e => e != sw && pen.IsDoorSwitch(e) && pen.IsOff(e) &&
                        Math.Abs(Math.Sqrt((e.X - sw.X) * (e.X - sw.X) + (e.Y - sw.Y) * (e.Y - sw.Y)) - SpectralPenitentiary.PartnerAt) < 0.6));
            }
            if (cell != null)
            {
                var near = pen.Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("SpecPen Shackled", StringComparison.Ordinal) &&
                    Math.Abs(e.X - player.X) <= 12 && Math.Abs(e.Y - player.Y) <= 12).ToList();
                int caged = near.Count(e => logic.behaviors.SpecPenCells.Shut(e));
                b.AppendFormat(c, " cell={0:0.0},{1:0.0} cellinv={2} gates={3} caged={4} free={5}", cell.X, cell.Y,
                    cell.HasConditionEffect(db.ConditionEffects.Invincible) ? 1 : 0, pen.GatesNear(player.X, player.Y, 12), caged, near.Count - caged);
            }
            player.SendInfo(b.ToString());
            return true;
        }

        private static string Layouts(SpectralPenitentiary pen, int n)
        {
            var dat = pen.Manager.GameData;
            var spots = SpectralPenitentiary.Branches[1].Spots;
            int walk = 0, arrival = 0, arena = 0, perm = 0;
            var slots = new int[SpecPenLayout.BossSlots.Length];
            string fail = "-";
            for (int seed = 1; seed <= n; seed++)
            {
                var l = SpecPenLayout.Roll(seed);
                string why = l.Check(pen.CapturedEast, spots, dat);
                if (why == null) walk++; else if (fail == "-") fail = seed + ":" + why.Replace(' ', '_');
                var g = l.Apply(pen.CapturedEast, dat);
                if (SpecPenLayout.ArrivalKept(pen.CapturedEast, g)) arrival++;
                if (l.OneArena(g, dat)) arena++;
                slots[l.BossSlot]++;
                if (l.Allowed) perm++;
            }
            Func<SpecPenLayout, int> ok = l => l.Allowed && l.Check(pen.CapturedEast, spots, dat) == null &&
                l.OneArena(l.Apply(pen.CapturedEast, dat), dat) ? 1 : 0;
            return string.Format(CultureInfo.InvariantCulture, " layouts={0} walkable={1} arrival={2} arena={3} allowed={4} slots={5} first={6} second={7} fail={8}",
                n, walk, arrival, arena, perm, string.Join(",", slots), ok(SpecPenLayout.FirstRun()), ok(SpecPenLayout.SecondRun()), fail);
        }

        private static string Where(World w, string name)
        {
            var e = w.StaticObjects.Values.Cast<Entity>().Concat(w.Enemies.Values)
                .FirstOrDefault(i => i.ObjectDesc != null && i.ObjectDesc.ObjectId == name);
            return e == null ? "none" : e.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + e.Y.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }

    internal class SpecPenHardCommand : Command
    {
        public SpecPenHardCommand() : base("specpenhard", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var boss = player.Owner?.Enemies.Values.Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId == "SpecPen Overseer Oculon" ||
                    e.ObjectDesc.ObjectId == SpectralPenitentiary.Murcian || SpectralPenitentiary.Branches.Any(b => b.Boss == e.ObjectDesc.ObjectId)))
                .OrderBy(e => (e.X - player.X) * (e.X - player.X) + (e.Y - player.Y) * (e.Y - player.Y)).FirstOrDefault();
            if (boss == null) { player.SendError("specpenhard: no overseer or Murcian here"); return false; }
            logic.behaviors.SpecPenHard.Mark(boss);
            player.SendInfo("specpenhard: " + boss.ObjectDesc.ObjectId);
            return true;
        }
    }

    internal class SpecPenPickCommand : Command
    {
        public SpecPenPickCommand() : base("specpenpick", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var names = (args ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var zole = player.Owner?.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == "SpecPen Griefkeeper Zole");
            var murcian = player.Owner?.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == "SpecPen Soulwarden Murcian");
            if (zole != null && names.Length > 0)
            {
                var order = new System.Collections.Generic.List<logic.behaviors.ZoleFight.Stage>();
                foreach (var n in names)
                {
                    logic.behaviors.ZoleFight.Stage s;
                    if (!Enum.TryParse(n, true, out s)) { player.SendError("specpenpick: no stage " + n); return false; }
                    order.Add(s);
                }
                logic.behaviors.ZoleFight.Force(zole, order);
                player.SendInfo("specpenpick: zole " + string.Join(",", order));
                return true;
            }
            if (murcian != null && names.Length == 1)
            {
                string group = logic.BehaviorDb.McUpper.Contains(names[0]) ? logic.BehaviorDb.McUpperPick
                    : logic.BehaviorDb.McLower.Contains(names[0]) ? logic.BehaviorDb.McLowerPick : null;
                if (group == null) { player.SendError("specpenpick: no phase " + names[0]); return false; }
                var pool = group == logic.BehaviorDb.McUpperPick ? logic.BehaviorDb.McUpper : logic.BehaviorDb.McLower;
                murcian.StateStorage["PickUnused:" + group] = new System.Collections.Generic.HashSet<string>(pool.Where(p => p != names[0]));
                player.SendInfo("specpenpick: murcian " + names[0]);
                return true;
            }
            player.SendError("specpenpick: no Zole or Murcian here, or no name");
            return false;
        }
    }
}
#endif
// Last modified by raymond at 7:45 AM EST December 27th, 2026
