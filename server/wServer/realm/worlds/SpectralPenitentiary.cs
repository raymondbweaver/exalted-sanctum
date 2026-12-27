using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public partial class SpectralPenitentiary : World, ISpecPenCells, ISpecPenGarden
    {
        public const string MAP = "wServer.realm.worlds.spectralpenitentiary.jm";

        internal struct Spot
        {
            public readonly string Name;
            public readonly float X, Y;
            public Spot(string name, float x, float y) { Name = name; X = x; Y = y; }
        }

        public enum Branch { West, East, South }

        internal const string Npc = "SpecPen Murcian NPC", Cowardice = "Portal of Cowardice";
        internal const float NpcX = 257.5f, NpcY = 286.5f, CowardiceX = 257.5f, CowardiceY = 284.5f;
        internal const string TortureTp = "SpecPen Torture TP", CellTp = "SpecPen Cell TP", GardenTp = "SpecPen Garden TP",
            ReturnTp = "SpecPen Return TP", OfficeTp = "SpecPen Warden Office TP", DoorSwitch = "SpecPen Door Switch";
        internal const float CourtX = 257.5f, CourtY = 286.5f, OfficeX = 257.5f, OfficeY = 207.5f, OfficeTpX = 257.5f, OfficeTpY = 289.5f;
        internal const string Murcian = "SpecPen Soulwarden Murcian", MurcianAnchor = "SpecPen Murcian Anchor";

        internal class BranchInfo
        {
            public Branch Branch;
            public string Tp, Boss;
            public float TpX, TpY, ArriveX, ArriveY, BossX, BossY, DoorX, DoorY, ReturnX, ReturnY;
            public int ReturnMs, SecondMs;
            public Spot[] Spots;
        }

        internal static readonly BranchInfo[] Branches =
        {
            new BranchInfo { Branch = Branch.West, Tp = TortureTp, TpX = 250.5f, TpY = 286.5f, ArriveX = 156.5f, ArriveY = 250.5f,
                Boss = "SpecPen Doctor Lobotomik", BossX = 48.5f, BossY = 288.5f, DoorX = 69.5f, DoorY = 288.5f,
                ReturnX = 48.0f, ReturnY = 288.5f, ReturnMs = 4100, SecondMs = 9000, Spots = SpectralPenitentiarySpots.West },
            new BranchInfo { Branch = Branch.East, Tp = CellTp, TpX = 264.5f, TpY = 286.5f, ArriveX = 357.5f, ArriveY = 250.5f,
                Boss = "SpecPen Griefkeeper Zole", BossX = 428.5f, BossY = 176.5f, DoorX = 428.5f, DoorY = 197.5f,
                ReturnX = 428.0f, ReturnY = 176.5f, ReturnMs = 4800, SecondMs = 9000, Spots = SpectralPenitentiarySpots.East },
            new BranchInfo { Branch = Branch.South, Tp = GardenTp, TpX = 257.5f, TpY = 293.5f, ArriveX = 257.5f, ArriveY = 351.5f,
                Boss = "SpecPen Groundskeeper Gretch", BossX = 183.5f, BossY = 388.5f, DoorX = 204.5f, DoorY = 388.5f,
                ReturnX = 183.5f, ReturnY = 390.5f, ReturnMs = 4010, SecondMs = 6620, Spots = SpectralPenitentiarySouthSpots.South },
        };

        internal const int BranchesNeeded = 2;
        private static readonly int[] RoomXs = { 50, 84, 122, 156, 356, 390, 428, 462 }, RoomYs = { 178, 212, 250, 288, 322 };
        private static readonly int[] SouthXs = { 185, 219, 257, 295, 329 }, SouthYs = { 354, 388, 426, 460 };
        private const float SouthFrom = 336;
        internal const int OfficeMs = 1060, RealmPortalMs = 600;
        internal const double BossReach = 15;
        internal const int GretchLineMs = 410;
        private static readonly float[][] Stands = { new[] { 43.5f, 283.5f }, new[] { 53.5f, 283.5f }, new[] { 43.5f, 293.5f }, new[] { 53.5f, 293.5f } };

        public SpectralPenitentiary()
        {
            Name = "Spectral Penitentiary";
            SetMusic("Spectral_Penitentiary");
            Background = 0;
            Difficulty = 8;
            AllowTeleport = false;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            DrawEast();
            npc = Place(Npc, NpcX, NpcY);
            npc.SetPresentationStyle("Invis", default(RealmTime));
            Timers.Add(new WorldTimer(WelcomeMs - MaterializeMs, (w, t) => { if (current == null) Materialize(t); }));
            Timers.Add(new WorldTimer(WelcomeMs, (w, t) => { if (current == null) NpcStyle("", t); }));
            Timers.Add(new WorldTimer(LaughMs, (w, t) => { if (current == null) NpcStyle("SetLaugh", t); }));
            Place(Cowardice, CowardiceX, CowardiceY);
        }

        internal const int WelcomeMs = 8560, LaughMs = 14660, MaterializeMs = 970, VanishMs = 3050, GrowMs = 250, ReturnMatMs = 100;
        internal const int TpLoopMs = 1400;

        private void NpcStyle(string style, RealmTime t)
        {
            if (npc != null && npc.Owner == this) npc.SetPresentationStyle(style, t);
        }

        private void Materialize(RealmTime t)
        {
            if (npc == null || npc.Owner != this) return;
            npc.SetPresentationStyle("SetMat", t);
            npc.Size = 60;
            npc.UpdateCount++;
            Timers.Add(new WorldTimer(GrowMs, (w, t2) => { if (npc.Owner == this) { npc.Size = 120; npc.UpdateCount++; } }));
        }

        private void LaughAndVanish(RealmTime t)
        {
            NpcStyle("SetLaugh", t);
            Timers.Add(new WorldTimer(VanishMs, (w, t2) => NpcStyle("SetVan", t2)));
        }

        internal Entity Teleporter(string id, float x, float y, RealmTime t)
        {
            var tp = Place(id, x, y);
            tp.Name = "Teleporter";
            tp.SetPresentationStyle("SetAppear", t);
            lastTp = tp;
            Timers.Add(new WorldTimer(TpLoopMs, (w, t2) => { if (tp.Owner == this) tp.SetPresentationStyle("SetLoop", t2); }));
            return tp;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new SpectralPenitentiary());
        }

        private BranchInfo[] branches = Branches;
        internal int? LayoutSeed { get; set; }
        internal int? LayoutSlot { get; set; }
        internal SpecPenLayout Layout { get; private set; }
        internal SpecPenLayout.Grid CapturedEast { get; private set; }

        private void DrawEast()
        {
            var dat = Manager.GameData;
            var east = Branches[1];
            if (MapName == null || !MapName.EndsWith("spectralpenitentiary.jm", StringComparison.Ordinal))
            {
                Layout = SpecPenLayout.FirstRun();
                return;
            }
            CapturedEast = SpecPenLayout.Grid.Of(Map);
            Layout = SpecPenLayout.Draw(LayoutSeed ?? logic.Behavior.Random.Next(), CapturedEast, east.Spots, dat, LayoutSlot);
            var g = Layout.Apply(CapturedEast, dat);
            for (int y = SpecPenLayout.Y0; y < SpecPenLayout.Y1; y++)
                for (int x = SpecPenLayout.X0; x < SpecPenLayout.X1; x++)
                {
                    WmapTile was = CapturedEast[x, y], t = g[x, y];
                    if (was.TileId == t.TileId && was.ObjType == t.ObjType && was.ObjId == t.ObjId) continue;
                    t.ObjId = t.ObjType == 0 ? 0 : GetNextEntityId();
                    Map[x, y] = t;
                }
            var mine = StaticObjects.Values.Cast<Entity>().Concat(Enemies.Values)
                .Where(e => e.X >= SpecPenLayout.X0 && e.X < SpecPenLayout.X1 && e.Y >= SpecPenLayout.Y0 && e.Y < SpecPenLayout.Y1).ToList();
            foreach (var e in mine)
            {
                string id = e.ObjectDesc == null ? null : e.ObjectDesc.ObjectId;
                var places = Layout.Places(id, e.X, e.Y).ToList();
                if (places.Count == 0) { LeaveWorld(e); continue; }
                e.Move(places[0].Key, places[0].Value);
                foreach (var p in places.Skip(1)) if (id != null) Place(id, p.Key, p.Value);
            }
            var drawn = new BranchInfo
            {
                Branch = east.Branch, Tp = east.Tp, TpX = east.TpX, TpY = east.TpY, ArriveX = east.ArriveX, ArriveY = east.ArriveY,
                Boss = east.Boss, BossX = Layout.BossX, BossY = Layout.BossY, DoorX = Layout.DoorX, DoorY = Layout.DoorY,
                ReturnX = Layout.ReturnX, ReturnY = Layout.BossY, ReturnMs = east.ReturnMs, SecondMs = east.SecondMs,
                Spots = Layout.Spots(east.Spots)
            };
            branches = new[] { Branches[0], drawn, Branches[2] };
        }

        private readonly List<BranchInfo> done = new List<BranchInfo>();
        private BranchInfo current;
        private Entity branchTp, boss, murcian, npc, lastTp;
        private readonly List<Entity> dots = new List<Entity>();
        private bool waiting = true, bossDead, officeOpen, realmPortal, tortureDone, gardenDone;
        private int checkMs;
        private string npcState;
        private RealmTime now;

        internal BranchInfo Current { get { return current; } }
        internal int BranchesDone { get { return done.Count; } }
        internal bool Waiting { get { return waiting; } }
        internal bool OfficeOpen { get { return officeOpen; } }
        internal Entity Boss { get { return boss; } }
        internal string NpcNow { get { return npc == null ? "none" : npc.Owner != this ? "gone" : npc.CurrentState == null ? "-" : npc.CurrentState.Name; } }
        internal int Dots { get { return dots.Count(d => d.Owner == this); } }
        internal string NpcLook { get { return npc == null || npc.Owner != this ? "gone" : string.IsNullOrEmpty(npc.PresentationStyle) ? "-" : npc.PresentationStyle; } }
        internal string TpLook { get { return lastTp == null || lastTp.Owner != this ? "none" : lastTp.Name + "/" + lastTp.PresentationStyle; } }

        internal void Hear(Player player, string text)
        {
            if (!waiting || text == null || !string.Equals(text.Trim().TrimEnd('!', '.'), "ready", StringComparison.OrdinalIgnoreCase)) return;
            var left = branches.Where(b => !done.Contains(b)).ToList();
            if (left.Count == 0) return;
            var drawn = left.FirstOrDefault(b => b.Branch == Draw) ?? left[left.Count == 1 ? 0 : logic.Behavior.Random.Next(left.Count)];
            Draw = null;
            if (done.Count == 0 && ageMs < WelcomeEndMs)
            {
                waiting = false;
                npcState = "eager";
                Timers.Add(new WorldTimer(EagerMs, (w, t) => { waiting = true; StartBranch(drawn); }));
                return;
            }
            StartBranch(drawn);
        }

        internal const int WelcomeEndMs = 42730, EagerMs = 2230;
        private int ageMs;
        internal bool InWelcome => ageMs < WelcomeEndMs;

        internal Branch? Draw { get; set; }

        internal void StartBranch(BranchInfo b)
        {
            if (!waiting || done.Contains(b)) return;
            waiting = false;
            current = b;
            npcState = b.Branch == Branch.West ? "west branch" : b.Branch == Branch.East ? "east branch" : "south branch";
            boss = null;
            bossDead = false;
            HardModeReset();
            branchTp = Teleporter(b.Tp, b.TpX, b.TpY, now);
            LaughAndVanish(now);
            dots.Clear();
            foreach (var s in b.Spots)
            {
                var e = Place(s.Name, s.X, s.Y);
                if (s.Name.EndsWith(" Minimap Dot", StringComparison.Ordinal))
                {
                    dots.Add(e);
                    SeenEverywhere.Add(e);
                }
            }
        }

        public override void Tick(RealmTime time)
        {
            now = time;
            if (ageMs < WelcomeEndMs) ageMs += time.thisTickTimes;
            base.Tick(time);
            SpecPenHealth.Tick(this, time);
            HardModeTick(time);
            if (npcState != null)
            {
                if (npc != null && npc.Owner == this) ThicketStates.Force(npc, npcState, time);
                npcState = null;
            }
            if (current == null) return;
            if (zoleAwake && boss != null && boss.Owner == this && !bossDead && !PlayerWithin(boss.X, boss.Y, ActiveRadius + 0.5)) boss.Tick(time);
            if (current.Branch == Branch.South) SpecPenGraves.Tick(this, time);
            checkMs -= time.thisTickTimes;
            if (checkMs > 0) return;
            checkMs = 200;
            if (boss == null && (current.Branch != Branch.West || tortureDone) && current.Branch != Branch.South &&
                (SwitchOffAt(current.DoorX, current.DoorY) || PlayerWithin(current.BossX, current.BossY, BossReach)))
                PlaceBoss();
            if (boss != null && !bossDead && boss.Owner != this) BossDied();
            if (current.Branch == Branch.South && boss != null && !bossDead && !GretchWoken && PlayerIn(GretchRoom)) WakeGretch();
            if (murcian != null && !realmPortal && murcian.Owner != this)
            {
                realmPortal = true;
                Timers.Add(new WorldTimer(RealmPortalMs, (w, t) => Place("Realm Portal", OfficeX, OfficeY)));
            }
        }

        private void PlaceBoss()
        {
            boss = Place(current.Boss, current.BossX, current.BossY);
            if (hard) SpecPenHard.Mark(boss);
            if (current.Branch == Branch.South) boss.SetPresentationStyle("Invisible", now);
            if (current.Branch == Branch.West)
                for (int i = 0; i < Stands.Length; i++) Place("SpecPen Lobotomik Potion Stand " + (i + 1), Stands[i][0], Stands[i][1]);
            var dot = dots.Where(d => d.Owner == this).OrderBy(d => Dist(d.X, d.Y, current.BossX, current.BossY)).FirstOrDefault();
            if (dot != null && Dist(dot.X, dot.Y, current.BossX, current.BossY) < 10) Remove(dot);
        }

        private static readonly float[] GretchRoom = { 171, 376, 196, 401 };
        internal bool GretchWoken { get; private set; }

        private void WakeGretch()
        {
            GretchWoken = true;
            GretchFight.Wake(boss);
        }

        private bool PlayerIn(float[] box) =>
            Players.Values.Any(p => p.X >= box[0] && p.X <= box[2] && p.Y >= box[1] && p.Y <= box[3]);

        private void BossDied()
        {
            bossDead = true;
            if (hard) hardBranches++;
            foreach (var d in dots.ToList()) Remove(d);
            dots.Clear();
            if (branchTp != null && branchTp.Owner == this) LeaveWorld(branchTp);
            var b = current;
            Timers.Add(new WorldTimer(b.ReturnMs, (w, t) => Teleporter(ReturnTp, b.ReturnX, b.ReturnY, t)));
            if (done.Count + 1 < BranchesNeeded)
            {
                Timers.Add(new WorldTimer(b.SecondMs - MaterializeMs, (w, t) => Materialize(t)));
                Timers.Add(new WorldTimer(b.SecondMs, (w, t) => { npcState = "second"; NpcStyle("", t); }));
            }
        }

        internal const string GateHor = "SpecPen Cell Wall Hor", GateVer = "SpecPen Cell Wall Ver";
        private const int CellMost = 120;
        private int gatesTaken;

        private sealed class CellSeen { public int X, Y, Version = -1; public bool Caged; }
        private readonly System.Runtime.CompilerServices.ConditionalWeakTable<Entity, CellSeen> cellsSeen =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Entity, CellSeen>();

        bool ISpecPenCells.Caged(Entity prisoner)
        {
            int px = (int)prisoner.X, py = (int)prisoner.Y;
            var seen = cellsSeen.GetValue(prisoner, _ => new CellSeen());
            if (seen.Version == gatesTaken && seen.X == px && seen.Y == py) return seen.Caged;
            seen.X = px; seen.Y = py; seen.Version = gatesTaken;
            seen.Caged = false;
            var open = new Queue<int[]>();
            var done = new HashSet<long>();
            bool gate = false;
            open.Enqueue(new[] { px, py });
            done.Add(((long)px << 32) | (uint)py);
            while (open.Count > 0)
            {
                var t = open.Dequeue();
                foreach (var d in Steps)
                {
                    int x = t[0] + d[0], y = t[1] + d[1];
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !done.Add(((long)x << 32) | (uint)y)) continue;
                    if (IsGate(x, y)) { gate = true; continue; }
                    if (Map[x, y].TileId == 0xff || !IsPassable(x, y, false)) continue;
                    if (done.Count > CellMost) return false;
                    open.Enqueue(new[] { x, y });
                }
            }
            return seen.Caged = gate;
        }

        private static readonly int[][] Steps = { new[] { 1, 0 }, new[] { -1, 0 }, new[] { 0, 1 }, new[] { 0, -1 } };

        int ISpecPenCells.OpenCells(Entity cellSwitch)
        {
            int rx = Nearest(RoomXs, cellSwitch.X), ry = Nearest(RoomYs, cellSwitch.Y), removed = 0;
            var mates = Enemies.Values.Where(e => e != cellSwitch && e.ObjectDesc?.ObjectId == SpecPenCells.SwitchId &&
                Nearest(RoomXs, e.X) == rx && Nearest(RoomYs, e.Y) == ry).ToList();
            for (int x = rx - 24; x <= rx + 24; x++)
                for (int y = ry - 24; y <= ry + 24; y++)
                {
                    if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height || !IsGate(x, y)) continue;
                    if (Nearest(RoomXs, x + 0.5f) != rx || Nearest(RoomYs, y + 0.5f) != ry) continue;
                    double mine = Dist(x + 0.5, y + 0.5, cellSwitch.X, cellSwitch.Y);
                    if (mates.Any(m => Dist(x + 0.5, y + 0.5, m.X, m.Y) < mine)) continue;
                    if (RemoveObject(x, y)) removed++;
                }
            if (removed > 0) gatesTaken++;
            return removed;
        }

        internal int GatesNear(float x, float y, int reach)
        {
            int n = 0;
            for (int i = (int)x - reach; i <= (int)x + reach; i++)
                for (int j = (int)y - reach; j <= (int)y + reach; j++)
                    if (i >= 0 && j >= 0 && i < Map.Width && j < Map.Height && IsGate(i, j)) n++;
            return n;
        }

        private bool IsGate(int x, int y)
        {
            ushort t = Map[x, y].ObjType;
            string id;
            return t != 0 && Manager.GameData.ObjectTypeToId.TryGetValue(t, out id) && (id == GateHor || id == GateVer);
        }

        private static int Nearest(int[] centres, float v) { return centres.OrderBy(c => Math.Abs(c - v)).First(); }

        void ISpecPenCells.CellsCleared(RealmTime time)
        {
            if (current == null || current.Branch != Branch.East || bossDead) return;
            ObjectiveDone();
            if (boss == null) PlaceBoss();
            ZoleFight.Wake(boss);
            zoleAwake = true;
        }

        private bool zoleAwake;

        internal void PylonAccepted(bool tutorial)
        {
            if (current == null || current.Branch != Branch.West || bossDead) return;
            if (tutorial) { Lobotomik("Hey, hands off the machinery!"); LimitStarts(); return; }
            if (tortureDone || SpecPenTorture.Points(this) < SpecPenTorture.Required) return;
            tortureDone = true;
            ObjectiveDone();
            Lobotomik("HEY HEY HEY! Those took a lot of work to put up!");
            if (boss == null) PlaceBoss();
        }

        private void Lobotomik(string text) { Voice("#Doctor Lobotomik", text); }

        private void Voice(string name, string text)
        {
            BroadcastPacket(new TextPacket
            {
                Name = name, ObjectId = boss != null && boss.Owner == this ? boss.Id : -1, Stars = -1, BubbleTime = 0,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        void ISpecPenCells.CellsTutorialDone()
        {
            Timers.Add(new WorldTimer(200, (w, t) =>
            {
                if (current == null || current.Branch != Branch.East || bossDead) return;
                Voice("#Griefkeeper Zole", "Pick cells that aren't already taken you imbeciles!");
                LimitStarts();
            }));
        }

        void ISpecPenGarden.GardenTutorialDone(RealmTime time)
        {
            if (current == null || current.Branch != Branch.South || bossDead) return;
            Voice("#Groundskeeper Gretch", "Patience, souls! Make your way forward into the garden, your new graves await...");
            LimitStarts();
        }

        void ISpecPenGarden.GardenCleared(RealmTime time)
        {
            if (current == null || current.Branch != Branch.South || bossDead || gardenDone) return;
            gardenDone = true;
            ObjectiveDone();
            if (boss == null) PlaceBoss();
            Timers.Add(new WorldTimer(GretchLineMs, (w, t) =>
                Voice("#Groundskeeper Gretch", "Calm yourselves, new souls! Come hither, and I will make sure your restlessness is properly handled...")));
        }

        internal bool GardenDone { get { return gardenDone; } }

        internal void KillBoss()
        {
            if (boss == null) PlaceBoss();
            if (boss != null && boss.Owner == this) LeaveWorld(boss);
        }

        private void Remove(Entity e)
        {
            SeenEverywhere.Remove(e);
            if (e.Owner == this) LeaveWorld(e);
        }

        internal bool Teleport(Entity teleporter, out float x, out float y)
        {
            x = y = 0;
            string id;
            if (!Manager.GameData.ObjectTypeToId.TryGetValue(teleporter.ObjectType, out id)) return false;
            if (id == TortureTp || id == CellTp || id == GardenTp)
            {
                var b = branches.First(i => i.Tp == id);
                x = b.ArriveX; y = b.ArriveY;
                if (b.Branch == Branch.South) SpecPenGraves.Arrived(this);
                return true;
            }
            if (id == ReturnTp)
            {
                x = CourtX; y = CourtY;
                if (current != null && bossDead && !done.Contains(current))
                {
                    done.Add(current);
                    if (done.Count < BranchesNeeded) waiting = true;
                    else
                    {
                        npcState = "office";
                        Timers.Add(new WorldTimer(ReturnMatMs, (w, t) => Materialize(t)));
                        Timers.Add(new WorldTimer(OfficeMs, (w, t) => OpenOffice()));
                    }
                }
                return true;
            }
            if (id == OfficeTp)
            {
                x = OfficeX; y = OfficeY;
                if (murcian == null)
                {
                    murcian = Place(Murcian, OfficeX, OfficeY);
                    if (hardBranches >= BranchesNeeded) SpecPenHard.Mark(murcian);
                }
                return true;
            }
            return false;
        }

        internal void OpenOffice()
        {
            if (officeOpen) return;
            officeOpen = true;
            Teleporter(OfficeTp, OfficeTpX, OfficeTpY, now);
            LaughAndVanish(now);
        }

        internal const string BarsVer = "SpecPen CW Ver Bs", BarsHor = "SpecPen CW Hor Bs";
        internal const double BarsFrom = 1.5, BarsTo = 6.5, BarsAcross = 2.5, PartnerAt = 8;

        private readonly HashSet<Entity> switchedOff = new HashSet<Entity>();

        internal bool IsOff(Entity sw) { return switchedOff.Contains(sw); }

        internal int SwitchOff(Enemy sw)
        {
            if (sw == null || sw.Owner != this || !switchedOff.Add(sw)) return 0;
            SetOff(sw);
            int ax, sign;
            Away(sw, out ax, out sign);
            int removed = 0;
            foreach (var t in Hallway(sw.X, sw.Y, ax, sign)) if (RemoveBar(t[0], t[1])) removed++;
            float px = ax == 0 ? sw.X + sign * (float)PartnerAt : sw.X, py = ax == 1 ? sw.Y + sign * (float)PartnerAt : sw.Y;
            var partner = Enemies.Values.FirstOrDefault(e => e != sw && IsDoorSwitch(e) && Dist(e.X, e.Y, px, py) < 0.6);
            if (partner != null && switchedOff.Add(partner)) SetOff(partner);
            return removed;
        }

        private static void SetOff(Enemy sw)
        {
            sw.AltTextureIndex = 1;
            sw.HP = Math.Max(1, Math.Min(sw.HP, 1));
            sw.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Invulnerable, DurationMS = -1 });
            sw.UpdateCount++;
        }

        internal bool IsDoorSwitch(Entity e)
        {
            return e.ObjectDesc != null && e.ObjectDesc.ObjectId == DoorSwitch;
        }

        private static void Away(Entity sw, out int ax, out int sign)
        {
            bool south = sw.Y > SouthFrom;
            int rx = Nearest(south ? SouthXs : RoomXs, sw.X), ry = Nearest(south ? SouthYs : RoomYs, sw.Y);
            ax = Math.Abs(sw.X - rx) > Math.Abs(sw.Y - ry) ? 0 : 1;
            sign = (ax == 0 ? sw.X - rx : sw.Y - ry) > 0 ? 1 : -1;
        }

        private IEnumerable<int[]> Hallway(float sx, float sy, int ax, int sign)
        {
            for (double a = BarsFrom; a <= BarsTo; a += 1)
                for (double c = -BarsAcross; c <= BarsAcross; c += 1)
                {
                    double x = ax == 0 ? sx + sign * a : sx + c, y = ax == 1 ? sy + sign * a : sy + c;
                    int tx = (int)Math.Floor(x), ty = (int)Math.Floor(y);
                    if (tx >= 0 && ty >= 0 && tx < Map.Width && ty < Map.Height && IsBar(tx, ty)) yield return new[] { tx, ty };
                }
        }

        internal int BarsAt(Entity sw)
        {
            int ax, sign;
            Away(sw, out ax, out sign);
            return Hallway(sw.X, sw.Y, ax, sign).Count();
        }

        private bool IsBar(int x, int y)
        {
            ushort t = Map[x, y].ObjType;
            if (t == 0) return false;
            string id;
            return Manager.GameData.ObjectTypeToId.TryGetValue(t, out id) && (id == BarsVer || id == BarsHor);
        }

        private bool RemoveBar(int x, int y)
        {
            return IsBar(x, y) && RemoveObject(x, y);
        }

        private bool RemoveObject(int x, int y)
        {
            var open = Map[x, y].Clone();
            open.ObjType = 0;
            open.ObjectDesc = null;
            Map[x, y] = open;
            return true;
        }

        private bool SwitchOffAt(float x, float y)
        {
            return switchedOff.Any(s => Dist(s.X, s.Y, x, y) < 0.6);
        }

        internal bool PlayerWithin(double x, double y, double reach)
        {
            foreach (var p in Players.Values)
                if (Dist(p.X, p.Y, x, y) <= reach) return true;
            return false;
        }

        private static double Dist(double ax, double ay, double bx, double by)
        {
            return Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
        }

        internal Entity Place(string name, double x, double y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move((float)x, (float)y);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
