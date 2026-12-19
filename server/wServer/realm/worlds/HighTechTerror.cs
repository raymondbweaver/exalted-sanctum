using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class HighTechTerror : World
    {
        public const string MAP = "wServer.realm.worlds.hightechterror.jm";

        internal static readonly (string Way, float X, float Y)[] Vats =
        {
            ("NW", 6.5f, 6.5f), ("N", 16.5f, 6.5f), ("NE", 26.5f, 6.5f), ("W", 6.5f, 16.5f),
            ("E", 26.5f, 16.5f), ("SW", 6.5f, 26.5f), ("S", 16.5f, 26.5f), ("SE", 26.5f, 26.5f)
        };

        internal static readonly (string Name, float X, float Y)[] Turrets =
        {
            ("HTT Turret TL", 11.5f, 11.5f), ("HTT Turret TR", 21.5f, 11.5f), ("HTT Turret BL", 11.5f, 21.5f), ("HTT Turret BR", 21.5f, 21.5f)
        };

        internal const float CentreX = 16.5f, CentreY = 16.5f;
        internal static readonly float[] Lanes = { 11.5f, 21.5f };

        internal const int WakeMs = 10000, PetMs = 6000, HideMs = 3000, HopMs = 9000, AegisSwapMs = 8000, TurretMs = 7000, MervRestMs = 5000;
        internal const float MervSpeed = 4f;

        internal enum Vat { Blue, Green, Covered }
        internal enum Stage { Dormant, Fight, Laser, Final, Wander, Done }

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(HighTechTerror));

        internal Entity Boss, MiddleSwitch, Merv;
        internal readonly Vat[] VatState = new Vat[8];
        internal readonly Entity[] Switches = new Entity[8], Tentacles = new Entity[8];
        internal readonly Entity[] Aegis = new Entity[2];
        private readonly int[] aegisOn = { -1, -1 };
        private readonly List<Entity> defenders = new List<Entity>();
        internal Stage Phase = Stage.Dormant;
        internal string BossMode = "Dormant";
        internal int Lasers;
        internal bool Empowered, TurretsOn, TurretWalls, MervEmpowered, AegisHunt;
        internal int ActiveTurret = -1;
        internal bool MervVertical, MervShock, MervBolts, MervTrail;
        internal int PetVat = -1;
        private long firstPlayerAt = -1, petUntil, hideUntil, nextHop, nextAegisSwap, nextTurret, mervNext;
        private float mervX, mervY, mervDx, mervDy;
        private bool mervMoving, aegisCalled;

        public HighTechTerror()
        {
            Name = "High Tech Terror";
            SetMusic("BOUNDARYBREAK");
            Background = 0;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            Boss = Place("F.E.R.A.L.", CentreX, CentreY);
            Place("HTT Vat Blue Bubbles", CentreX, CentreY);
            for (int i = 0; i < 8; i++)
            {
                Switches[i] = Place("HTT Vat Switch " + Vats[i].Way, Vats[i].X, Vats[i].Y);
                Tentacles[i] = Place("HTT Tentacle " + Vats[i].Way, Vats[i].X, Vats[i].Y);
                Place("HTT Vat Blue Bubbles", Vats[i].X, Vats[i].Y);
            }
            foreach (var t in Turrets) Place(t.Name, t.X, t.Y);
            Shield(Boss, true);
            foreach (var s in Switches) Shield(s, true);
        }

        private Entity Place(string id, float x, float y)
        {
            var e = Entity.Resolve(Manager, id);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new HighTechTerror());
        }

        internal int BlueLeft { get { return VatState.Count(v => v == Vat.Blue); } }

        internal static int VatOf(Entity e)
        {
            string id = e.ObjectDesc?.ObjectId ?? "";
            for (int i = 0; i < 8; i++)
                if (id.EndsWith(" " + Vats[i].Way, StringComparison.Ordinal)) return i;
            return -1;
        }

        internal bool GreenVat(Entity e)
        {
            int i = VatOf(e);
            return i >= 0 && VatState[i] == Vat.Green;
        }

        private bool Here(Entity e) { return e != null && e.Owner == this; }

        private static void Shield(Entity e, bool on)
        {
            if (e == null) return;
            e.ForceConditionEffect(ConditionEffectIndex.Invulnerable, on);
        }

        private static bool Broken(Entity e)
        {
            return e is Enemy en && en.Owner != null && en.HP <= 1;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            Step(time);
        }

        internal void Step(RealmTime time)
        {
            if (Boss == null) return;
            long now = time.tickTimes;
            if (firstPlayerAt < 0 && Players.Count > 0) firstPlayerAt = now;
            switch (Phase)
            {
                case Stage.Dormant:
                    if (firstPlayerAt >= 0 && now - firstPlayerAt >= WakeMs) Wake(now);
                    break;
                case Stage.Fight:
                    FightTick(time);
                    break;
                case Stage.Laser:
                    LaserTick(time);
                    break;
                case Stage.Final:
                    FinalTick(time);
                    break;
                case Stage.Wander:
                    if (Broken(Boss)) Finish(time);
                    break;
            }
            if (Phase != Stage.Dormant && Phase != Stage.Done)
            {
                MervTick(time);
                TurretTick(now);
            }
        }

        internal void Wake(long now)
        {
            if (Phase != Stage.Dormant) return;
            Phase = Stage.Fight;
            BossMode = "Centre";
            nextHop = now + HopMs;
            for (int i = 0; i < 8; i++) Shield(Switches[i], false);
            Log("F.E.R.A.L. surfaces");
        }

        private void FightTick(RealmTime time)
        {
            long now = time.tickTimes;
            for (int i = 0; i < 8; i++)
            {
                if (!Broken(Switches[i])) continue;
                if (VatState[i] == Vat.Blue && PetVat < 0) TurnGreen(i, now);
                else if (VatState[i] == Vat.Green) Cover(i);
            }
            if (PetVat >= 0)
            {
                if (now >= petUntil) EndPet(now);
            }
            else if (now >= nextHop)
            {
                Hop();
                nextHop = now + HopMs;
            }
            GuardSwitches(now);
        }

        private void TurnGreen(int i, long now)
        {
            VatState[i] = Vat.Green;
            Remove(Switches[i]);
            Paint(i, "HTT Lab Vat Green");
            foreach (var b in Enemies.Values.Cast<Entity>().Concat(StaticObjects.Values).Where(o => o.ObjectDesc?.ObjectId == "HTT Vat Blue Bubbles" && Math.Abs(o.X - Vats[i].X) < 0.1f && Math.Abs(o.Y - Vats[i].Y) < 0.1f).ToList())
                LeaveWorld(b);
            Place("HTT Vat Green Bubbles", Vats[i].X, Vats[i].Y);
            Switches[i] = Place("HTT Vat Switch " + Vats[i].Way, Vats[i].X, Vats[i].Y);
            if (!Here(Tentacles[i])) Tentacles[i] = Place("HTT Tentacle " + Vats[i].Way, Vats[i].X, Vats[i].Y);
            hideUntil = now + HideMs;
            PetVat = i;
            petUntil = now + PetMs;
            BossMode = "Pet";
            MoveBoss(Vats[i].X, Vats[i].Y);
            var en = Boss as Enemy;
            if (en != null) en.HpFloor = Floor(en, BlueLeft);
            Shield(Boss, false);
            Log("vat " + Vats[i].Way + " green; blue left " + BlueLeft);
        }

        private void EndPet(long now)
        {
            PetVat = -1;
            Shield(Boss, true);
            var en = Boss as Enemy;
            if (en != null)
            {
                en.HP = Floor(en, BlueLeft);
                en.HpFloor = 0;
                en.UpdateCount++;
            }
            MoveBoss(CentreX, CentreY);
            BossMode = "Centre";
            nextHop = now + HopMs;
            int blue = BlueLeft;
            if (!aegisCalled) SummonAegis(now);
            if (blue <= 6 && Merv == null && Lasers == 0) MervOn(now, false);
            if (blue == 0) BeginFinal();
            else if (blue <= 4 && Lasers == 0) BeginLaser(now);
            else if (blue <= 2 && Lasers == 1) BeginLaser(now);
        }

        internal static int Floor(Enemy en, int blue)
        {
            return (int)(en.MaxHP * (0.2 + 0.1 * blue));
        }

        private void Cover(int i)
        {
            VatState[i] = Vat.Covered;
            Remove(Switches[i]);
            Remove(Tentacles[i]);
            Switches[i] = null;
            Tentacles[i] = null;
            Paint(i, "HTT Lab Vat Green Covered");
            Log("vat " + Vats[i].Way + " covered");
            if (Phase == Stage.Final) AddDefender(i);
        }

        private void Hop()
        {
            var places = new List<int> { -1 };
            for (int i = 0; i < 8; i++) if (VatState[i] == Vat.Blue) places.Add(i);
            int pick = places[logic.Behavior.Random.Next(places.Count)];
            if (pick < 0) { MoveBoss(CentreX, CentreY); BossMode = "Centre"; return; }
            MoveBoss(Vats[pick].X, Vats[pick].Y);
            BossMode = Vats[pick].Way.Length == 2 ? "Corner" : "Cardinal";
        }

        private void MoveBoss(float x, float y)
        {
            Boss.Move(x, y);
            Boss.UpdateCount++;
        }

        private void SummonAegis(long now)
        {
            aegisCalled = true;
            for (int k = 0; k < 2; k++)
            {
                Aegis[k] = Place("A.E.G.I.S. " + (k + 1), CentreX, CentreY);
                Shield(Aegis[k], true);
            }
            nextAegisSwap = now;
            Log("two A.E.G.I.S. summoned");
        }

        private void GuardSwitches(long now)
        {
            if (Aegis[0] != null && now >= nextAegisSwap)
            {
                var blue = Enumerable.Range(0, 8).Where(i => VatState[i] == Vat.Blue && Here(Switches[i])).OrderBy(_ => logic.Behavior.Random.Next()).ToList();
                for (int k = 0; k < 2; k++) aegisOn[k] = k < blue.Count ? blue[k] : -1;
                nextAegisSwap = now + AegisSwapMs;
            }
            for (int k = 0; k < 2; k++)
            {
                if (!Here(Aegis[k]) || AegisHunt) continue;
                float cx = CentreX, cy = CentreY;
                if (aegisOn[k] >= 0) { cx = Vats[aegisOn[k]].X; cy = Vats[aegisOn[k]].Y; }
                double a = now / 1000.0 * 2 + k * Math.PI;
                Aegis[k].Move(cx + (float)Math.Cos(a) * 1.5f, cy + (float)Math.Sin(a) * 1.5f);
                Aegis[k].UpdateCount++;
            }
            for (int i = 0; i < 8; i++)
            {
                if (VatState[i] != Vat.Blue || !Here(Switches[i])) continue;
                bool guarded = now < hideUntil || Enumerable.Range(0, 2).Any(k => Here(Aegis[k]) && aegisOn[k] == i);
                Shield(Switches[i], guarded);
            }
        }

        private void BeginLaser(long now)
        {
            Lasers++;
            Phase = Stage.Laser;
            BossMode = "Laser";
            MoveBoss(CentreX, CentreY);
            for (int i = 0; i < 8; i++)
            {
                Remove(Switches[i]); Switches[i] = null;
                Remove(Tentacles[i]); Tentacles[i] = null;
            }
            if (Lasers == 1) MervOff();
            AegisHunt = true;
            for (int k = 0; k < 2; k++) Shield(Aegis[k], false);
            Log("laser phase " + Lasers);
        }

        private void LaserTick(RealmTime time)
        {
            for (int k = 0; k < 2; k++)
            {
                if (!Broken(Aegis[k])) continue;
                ((Enemy)Aegis[k]).Death(time);
                Aegis[k] = null;
                EndLaser(time.tickTimes);
                return;
            }
        }

        private void EndLaser(long now)
        {
            AegisHunt = false;
            for (int k = 0; k < 2; k++)
                if (Here(Aegis[k]) && Aegis[k] is Enemy en)
                {
                    Shield(en, true);
                    en.HP = en.MaxHP;
                    en.UpdateCount++;
                }
            Empowered = true;
            TurretsOn = true;
            if (Lasers == 2)
            {
                TurretWalls = true;
                MervOn(now, true);
            }
            for (int i = 0; i < 8; i++)
            {
                if (VatState[i] == Vat.Covered) continue;
                Switches[i] = Place("HTT Vat Switch " + Vats[i].Way, Vats[i].X, Vats[i].Y);
                Tentacles[i] = Place("HTT Tentacle " + Vats[i].Way, Vats[i].X, Vats[i].Y);
            }
            Phase = Stage.Fight;
            BossMode = "Centre";
            nextHop = now + HopMs;
            nextAegisSwap = now;
            Log("laser phase " + Lasers + " over");
        }

        private void BeginFinal()
        {
            Phase = Stage.Final;
            BossMode = "Final";
            MoveBoss(CentreX, CentreY);
            for (int i = 0; i < 8; i++) if (VatState[i] == Vat.Covered) AddDefender(i);
            MiddleSwitch = Place("HTT Vat Switch M", CentreX, CentreY);
            Log("final: " + defenders.Count + " tentacles guard the middle switch");
        }

        private void AddDefender(int i)
        {
            double a = Math.Atan2(Vats[i].Y - CentreY, Vats[i].X - CentreX);
            var t = Place("HTT Tentacle " + Vats[i].Way + " Defend", CentreX + (float)Math.Cos(a) * 2.5f, CentreY + (float)Math.Sin(a) * 2.5f);
            defenders.Add(t);
        }

        private void FinalTick(RealmTime time)
        {
            for (int i = 0; i < 8; i++)
                if (VatState[i] == Vat.Green && Broken(Switches[i])) Cover(i);
            foreach (var d in defenders.ToList())
                if (Broken(d)) { ((Enemy)d).Death(time); defenders.Remove(d); }
                else if (!Here(d)) defenders.Remove(d);
            Shield(MiddleSwitch, defenders.Count > 0);
            if (!Broken(MiddleSwitch)) return;
            Remove(MiddleSwitch);
            MiddleSwitch = null;
            PaintMiddle("HTT Lab Vat Green");
            Phase = Stage.Wander;
            BossMode = "Wander";
            var en = Boss as Enemy;
            if (en != null) en.HpFloor = 0;
            Shield(Boss, false);
            Log("the middle switch is down: F.E.R.A.L. wanders");
        }

        private void Finish(RealmTime time)
        {
            Phase = Stage.Done;
            BossMode = "Done";
            float x = Boss.X, y = Boss.Y;
            ((Enemy)Boss).Death(time);
            for (int i = 0; i < 8; i++)
            {
                if (VatState[i] != Vat.Covered) Paint(i, "HTT Lab Vat Green Covered");
                VatState[i] = Vat.Covered;
                Remove(Switches[i]); Remove(Tentacles[i]);
            }
            PaintMiddle("HTT Lab Vat Green Covered");
            foreach (var d in defenders) Remove(d);
            TurretsOn = false;
            ActiveTurret = -1;
            MervOff();
            Place("Realm Portal", x, y);
            Log("F.E.R.A.L. is dead");
        }

        private void MervOn(long now, bool empowered)
        {
            MervEmpowered = empowered;
            if (Merv == null) Merv = Place("M.E.R.V.", Lanes[0], 2.5f);
            mervMoving = false;
            mervNext = now;
            Log("M.E.R.V. on" + (empowered ? ", empowered" : ""));
        }

        private void MervOff()
        {
            Remove(Merv);
            Merv = null;
            mervMoving = false;
        }

        private void MervTick(RealmTime time)
        {
            if (!Here(Merv)) return;
            long now = time.tickTimes;
            if (!mervMoving)
            {
                if (now < mervNext) return;
                MervVertical = logic.Behavior.Random.Next(2) == 0;
                float lane = Lanes[logic.Behavior.Random.Next(2)];
                bool back = logic.Behavior.Random.Next(2) == 0;
                float from = back ? 30.5f : 2.5f, dir = back ? -1 : 1;
                if (MervVertical) { mervX = lane; mervY = from; mervDx = 0; mervDy = dir; }
                else { mervX = from; mervY = lane; mervDx = dir; mervDy = 0; }
                int skip = logic.Behavior.Random.Next(3);
                MervBolts = skip != 0; MervShock = skip != 1; MervTrail = skip != 2;
                mervMoving = true;
                Merv.Move(mervX, mervY);
                Merv.UpdateCount++;
                return;
            }
            float step = MervSpeed * time.thisTickTimes / 1000f;
            mervX += mervDx * step;
            mervY += mervDy * step;
            Merv.Move(mervX, mervY);
            Merv.UpdateCount++;
            if (mervX < 2 || mervX > 31 || mervY < 2 || mervY > 31)
            {
                mervMoving = false;
                MervBolts = MervShock = MervTrail = false;
                mervNext = now + MervRestMs;
            }
        }

        private void TurretTick(long now)
        {
            if (!TurretsOn) return;
            if (now < nextTurret) return;
            ActiveTurret = logic.Behavior.Random.Next(4);
            nextTurret = now + TurretMs;
        }

        private void Paint(int i, string ground)
        {
            PaintSquare((int)Vats[i].X - 3, (int)Vats[i].Y - 3, ground);
        }

        private void PaintMiddle(string ground)
        {
            PaintSquare((int)CentreX - 3, (int)CentreY - 3, ground);
        }

        private void PaintSquare(int x0, int y0, string ground)
        {
            var dat = Manager.GameData;
            if (!dat.IdToTileType.TryGetValue(ground, out var type)) return;
            ushort blue = dat.IdToTileType["HTT Lab Vat Blue"], green = dat.IdToTileType["HTT Lab Vat Green"];
            for (int x = x0; x < x0 + 7; x++)
                for (int y = y0; y < y0 + 7; y++)
                {
                    WmapTile tile = Map[x, y].Clone();
                    if (tile.TileId != blue && tile.TileId != green) continue;
                    tile.TileId = type;
                    Map[x, y] = tile;
                }
        }

        private void Remove(Entity e)
        {
            if (Here(e)) LeaveWorld(e);
        }

        internal string Info()
        {
            Func<Entity, string> hp = e => e == null ? "-" : e.Owner != this ? "dead" : e is Enemy en ? en.HP + "/" + en.MaxHP : "?";
            return "HTT phase=" + Phase + " mode=" + BossMode + " boss=" + hp(Boss)
                + " bossInv=" + (Boss != null && Boss.HasConditionEffect(ConditionEffects.Invulnerable) ? "yes" : "no")
                + " vats=" + string.Concat(VatState.Select(v => v == Vat.Blue ? 'B' : v == Vat.Green ? 'G' : 'C'))
                + " blue=" + BlueLeft
                + " switches=" + Switches.Count(Here)
                + " swhp=" + string.Join(",", Switches.Select(s => Here(s) && s is Enemy en ? (100L * en.HP / en.MaxHP).ToString() : "-"))
                + " tentacles=" + Tentacles.Count(Here)
                + " aegis=" + Aegis.Count(Here)
                + " lasers=" + Lasers
                + " merv=" + (Here(Merv) ? (MervEmpowered ? "empowered" : "on") : "off")
                + " turrets=" + (TurretsOn ? (TurretWalls ? "walls" : "on") : "off")
                + " empowered=" + (Empowered ? "yes" : "no")
                + " defenders=" + defenders.Count(Here)
                + " middle=" + hp(MiddleSwitch)
                + " pet=" + (PetVat >= 0 ? Vats[PetVat].Way : "-");
        }

        internal static void Log(string text)
        {
        }
    }
}
// Last modified by raymond at 3:31 PM EST December 19th, 2026
