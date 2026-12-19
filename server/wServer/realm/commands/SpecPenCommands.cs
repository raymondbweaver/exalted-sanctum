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
            CastleCommand.Go(player, player.Manager.AddWorld(new SpectralPenitentiary()));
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
            if (arg == "pylons")
            {
                for (int i = logic.behaviors.SpecPenTorture.Points(pen); i < logic.behaviors.SpecPenTorture.Required; i++)
                    logic.behaviors.SpecPenTorture.Spawn(player, "SpecPen Torture Counter", player.X, player.Y);
                logic.behaviors.SpecPenTortureBar.Points(pen);
                pen.PylonAccepted(false);
            }
            var c = CultureInfo.InvariantCulture;
            var b = new StringBuilder("SPECPEN");
            b.AppendFormat(c, " size={0},{1} npc={2}", pen.Map.Width, pen.Map.Height, Where(pen, SpectralPenitentiary.Npc));
            b.AppendFormat(c, " waiting={0} branch={1} done={2} dots={3} everywhere={4} boss={5} office={6}", pen.Waiting ? 1 : 0,
                pen.Current == null ? "none" : pen.Current.Branch.ToString(), pen.BranchesDone, pen.Dots, pen.SeenEverywhere.Count,
                pen.Boss == null ? "none" : pen.Boss.Owner == pen ? pen.Boss.X.ToString("0.0", c) + "," + pen.Boss.Y.ToString("0.0", c) : "dead",
                pen.OfficeOpen ? 1 : 0);
            b.AppendFormat(c, " npcstate={0} welcome={1}", pen.NpcNow, pen.InWelcome ? 1 : 0);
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

        private static string Where(World w, string name)
        {
            var e = w.StaticObjects.Values.Cast<Entity>().Concat(w.Enemies.Values)
                .FirstOrDefault(i => i.ObjectDesc != null && i.ObjectDesc.ObjectId == name);
            return e == null ? "none" : e.X.ToString("0.0", CultureInfo.InvariantCulture) + "," + e.Y.ToString("0.0", CultureInfo.InvariantCulture);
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
// Last modified by raymond at 3:31 PM EST December 19th, 2026
