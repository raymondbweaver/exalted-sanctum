using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public partial class TombAncients : World
    {
        public static readonly string[] Maps = { "wServer.realm.worlds.tomb1.jm", "wServer.realm.worlds.tomb2.jm", "wServer.realm.worlds.tomb3.jm" };
        internal const int WakeAt = 3;
        internal static readonly string[] Order = { "Tomb Support", "Tomb Attacker", "Tomb Defender" };
        internal static readonly int[] WakeDelay = { 0, 2000, 4000 };
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(TombAncients));

        internal int Layout = -1;
        internal int? Seed;
        internal bool? Treasure;
        internal TombAncientsMapGenerator.Summary Generated { get; private set; }
        internal int SarcophagiDead { get; private set; }
        internal int SarcophagiPlaced { get; private set; }
        internal long AwokeAt = -1;
        internal readonly Entity[] Ancients = new Entity[3];
        private readonly bool[] woke = new bool[3];
        internal Entity Anchor, Cowardice;
        internal bool Done { get; private set; }
        private readonly List<Tuple<wServer.realm.entities.Player, string>> marks = new List<Tuple<wServer.realm.entities.Player, string>>();

        internal void OwesMark(wServer.realm.entities.Player player, string mark)
        {
            if (!marks.Any(m => m.Item1 == player)) marks.Add(Tuple.Create(player, mark));
        }

        public TombAncients()
        {
            Name = "Tomb of the Ancients";
            SetMusic("Mirage");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(2 * 60 * 1000);
        }

        protected override void Init()
        {
            if (Layout >= 0 && Layout < Maps.Length)
            {
                LoadMap(Maps[Layout], MapType.Json);
                foreach (var line in Spawns[Layout])
                {
                    var parts = line.Split('|');
                    var xy = parts[1].Split(',');
                    Place(parts[0], float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture));
                }
                return;
            }
            Layout = -1;
            int seed = Seed ?? Guid.NewGuid().GetHashCode();
            var map = TombAncientsMapGenerator.Generate(seed, out var summary, out var things, Treasure);
            Generated = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
            foreach (var t in things) Place(t.Name, (float)t.X, (float)t.Y);
            Log("generated " + summary.Line());
        }

        private void Place(string name, float x, float y)
        {
            var e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            if (name == "Active Sarcophagus") SarcophagiPlaced++;
            else if (name == "Tomb Boss Anchor") Anchor = e;
            else if (name == "Tomb Portal of Cowardice") Cowardice = e;
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new TombAncients());
        }

        internal Entity Statue(int i)
        {
            string name = Order[i] + " Statue";
            return Enemies.Values.FirstOrDefault(e => e.ObjectDesc.ObjectId == name);
        }

        internal void SarcophagusDied(Entity sarcophagus, RealmTime time)
        {
            var counter = Entity.Resolve(Manager, "Tomb Sarc Counter");
            counter.Move(sarcophagus.X, sarcophagus.Y);
            EnterWorld(counter);
            SarcophagiDead++;
            Log("sarcophagus " + SarcophagiDead + " of " + SarcophagiPlaced + " dead at " + sarcophagus.X + "," + sarcophagus.Y);
            if (SarcophagiDead == WakeAt && AwokeAt < 0) AwokeAt = time.tickTimes;
        }

        internal void Wake(RealmTime time)
        {
            if (AwokeAt < 0) AwokeAt = time.tickTimes;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (AwokeAt >= 0)
                for (int i = 0; i < 3; i++)
                    if (!woke[i] && time.tickTimes - AwokeAt >= WakeDelay[i]) Rise(i);
            if (!Done && woke.All(w => w) && Ancients.All(a => a == null || a.Owner != this)) Finish();
        }

        private void Rise(int i)
        {
            woke[i] = true;
            var statue = Statue(i);
            float x = statue?.X ?? (Anchor?.X ?? 0), y = statue?.Y ?? (Anchor?.Y ?? 0);
            if (statue != null) LeaveWorld(statue);
            var e = Entity.Resolve(Manager, Order[i]);
            e.Move(x, y);
            EnterWorld(e);
            Ancients[i] = e;
            Log(Order[i] + " wakes at " + x + "," + y);
        }

        private void Finish()
        {
            Done = true;
            float x = Anchor?.X ?? 0, y = Anchor?.Y ?? 0;
            if (Cowardice != null && Cowardice.Owner == this) LeaveWorld(Cowardice);
            var portal = Entity.Resolve(Manager, "Realm Portal");
            portal.Move(x, y);
            EnterWorld(portal);
            foreach (var m in marks)
            {
                ushort type;
                if (m.Item1.Owner != this || !Manager.GameData.IdToObjectType.TryGetValue(m.Item2, out type)) continue;
                wServer.logic.loot.Loot.DropAt(this, x, y, m.Item1, Manager.GameData.Items[type]);
                Log("the mark of Geb drops at " + x + "," + y + " for " + m.Item1.Name);
            }
            marks.Clear();
            Log("the Ancients are down: Realm Portal at " + x + "," + y);
        }

        internal string Info()
        {
            Func<Entity, string> hp = e => e == null ? "-" : e.Owner != this ? "dead" : e is Enemy en ? en.HP + "/" + en.MaxHP : "?";
            var sarcs = Enemies.Values.Where(e => e.ObjectDesc.ObjectId == "Active Sarcophagus").ToList();
            return "TOMB layout=" + (Layout >= 0 ? (Layout + 1).ToString() : "gen " + Generated.Line()) + " placed=" + SarcophagiPlaced + " dead=" + SarcophagiDead + " alive=" + sarcs.Count
                + " treasure=" + Enemies.Values.Count(e => e.ObjectDesc.ObjectId == "Inactive Sarcophagus")
                + " counters=" + Enemies.Values.Count(e => e.ObjectDesc.ObjectId == "Tomb Sarc Counter")
                + " awake=" + (AwokeAt >= 0 ? "yes" : "no")
                + " statues=" + Enumerable.Range(0, 3).Count(i => Statue(i) != null)
                + " nut=" + hp(Ancients[0]) + ":" + Phase(Ancients[0])
                + " geb=" + hp(Ancients[1]) + ":" + Phase(Ancients[1])
                + " bes=" + hp(Ancients[2]) + ":" + Phase(Ancients[2])
                + " artifacts=" + Enemies.Values.Count(e => e.ObjectDesc.ObjectId.Contains(" Artifact "))
                + " cowardice=" + (Cowardice != null && Cowardice.Owner == this ? "yes" : "no")
                + " realm=" + (Done ? "yes" : "no");
        }

        internal string Reach()
        {
            var spawn = GetRandomTile(TileRegion.Spawn);
            int w = Map.Width, h = Map.Height;
            var seen = new bool[w, h];
            var queue = new Queue<IntPoint>();
            queue.Enqueue(spawn);
            seen[spawn.X, spawn.Y] = true;
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var d in new[] { new IntPoint(1, 0), new IntPoint(-1, 0), new IntPoint(0, 1), new IntPoint(0, -1) })
                {
                    int x = p.X + d.X, y = p.Y + d.Y;
                    if (x < 0 || y < 0 || x >= w || y >= h || seen[x, y]) continue;
                    seen[x, y] = true;
                    if (Walkable(x, y)) queue.Enqueue(new IntPoint(x, y));
                }
            }
            Func<Entity, bool> reached = e =>
            {
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        int x = (int)e.X + dx, y = (int)e.Y + dy;
                        if (x >= 0 && y >= 0 && x < w && y < h && seen[x, y] && Walkable(x, y)) return true;
                    }
                return false;
            };
            var sarcs = Enemies.Values.Where(e => e.ObjectDesc.ObjectId == "Active Sarcophagus").ToList();
            var statues = Enumerable.Range(0, 3).Select(Statue).Where(e => e != null).ToList();
            var treasure = Enemies.Values.Where(e => e.ObjectDesc.ObjectId == "Inactive Sarcophagus").ToList();
            return "sarcs=" + sarcs.Count(reached) + "/" + sarcs.Count + ",statues=" + statues.Count(reached) + "/" + statues.Count
                + ",treasure=" + treasure.Count(reached) + "/" + treasure.Count;
        }

        private bool Walkable(int x, int y)
        {
            var tile = Map[x, y];
            if (!Manager.GameData.Tiles.TryGetValue(tile.TileId, out var td) || td.NoWalk) return false;
            if (tile.ObjType == 0) return true;
            if (!Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out var desc)) return true;
            if (desc.Enemy && desc.MaxHP > 0) return true;
            return !(desc.OccupySquare || desc.FullOccupy || desc.EnemyOccupySquare);
        }

        private static string Phase(Entity e)
        {
            return e == null || e.Owner == null ? "-" : logic.behaviors.TombFight.Describe(e);
        }

        internal static void Log(string text)
        {
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
