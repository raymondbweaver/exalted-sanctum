using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using log4net;
using db;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.plugins
{
    public sealed partial class PluginWorld : FolderDungeon
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(PluginWorld));

        private sealed class Guest
        {
            public readonly Dictionary<string, int> Vars;
            public readonly HashSet<string> Inside = new HashSet<string>();
            public readonly HashSet<PluginRule> Done = new HashSet<PluginRule>();
            public readonly Dictionary<int, byte[]> Panels = new Dictionary<int, byte[]>();
            public readonly Dictionary<string, long> Timers = new Dictionary<string, long>(), Prompts = new Dictionary<string, long>();
            public string StepsOf, NoteOf, NoteTitle;
            public int PlayerId;
            public Guest(Dictionary<string, int> vars) { Vars = new Dictionary<string, int>(vars); }
        }

        private readonly PluginWorldDef def;
        private readonly byte[] map;
        private readonly Dictionary<string, int> vars;
        private readonly Dictionary<int, Guest> guests = new Dictionary<int, Guest>();
        private readonly ConcurrentQueue<string> died = new ConcurrentQueue<string>();
        private readonly Dictionary<PluginRule, long> due = new Dictionary<PluginRule, long>();
        private readonly Dictionary<string, long> timers = new Dictionary<string, long>();
        private long clock;
        private bool started;

        internal PluginWorld(PluginWorldDef def, FolderWorlds.Live entry, byte[] map) : base(entry)
        {
            this.def = def;
            this.map = map;
            vars = new Dictionary<string, int>(def.Vars);
            Difficulty = def.Difficulty;
            AllowTeleport = def.AllowTeleport;
            FloorFillSight = def.Walls;
            RescanOnMapChange = true;
            if (def.Music != null) SetMusic(def.Music);
        }

        protected override void Init()
        {
            FromWorldMap(new MemoryStream(map));
            foreach (var t in def.Tiles) tileStates[t.Key] = t.Value.Start;
            HideAtStart();
            PrepareControls();
            foreach (var g in def.Gatherings) rooms.Add(new Room { Name = g.Key, Def = g.Value });
            PlaceDevices();
        }

        internal override string EntryRefusal(Player player) { return PluginDungeons.EntryRefusal(def, player); }

        public override void LeaveWorld(Entity entity)
        {
            var enemy = entity as Enemy;
            if (enemy != null && enemy.isDead && enemy.Owner == this && enemy.ObjectDesc != null) died.Enqueue(enemy.ObjectDesc.ObjectId);
            base.LeaveWorld(entity);
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Quarantined || Players == null || Map == null) return;
            clock += time.thisTickTimes;
            NewBudget();
            if (!started) Begin();
            string name;
            for (int n = died.Count; n > 0 && died.TryDequeue(out name); n--) Fire(PluginEvent.Died, name, null);
            for (int n = fromFights.Count; n > 0; n--) fromFights.Dequeue()();
            RunTimers();
            TickGuests();
            var here = Players.Values.ToList();
            foreach (var p in here) Follow(p);
            foreach (var room in rooms) TickRoom(room);
            TickBoards();
            TickStamps();
            TickLooks();
            TickBeneath();
            TickTrails();
            TickMusic();
            foreach (var p in here) TellPanels(p);
            NoteChanges();
        }

        private void Begin()
        {
            started = true;
            foreach (var r in def.Rules.Where(r => r.When == PluginEvent.After || r.When == PluginEvent.Every)) due[r] = r.Ms;
            Fire(PluginEvent.Start, null, null);
        }

        private void RunTimers()
        {
            if (due.Count > 0)
                foreach (var d in due.Where(d => d.Value <= clock).ToList())
                {
                    if (d.Key.When == PluginEvent.After) due.Remove(d.Key);
                    else due[d.Key] = Math.Max(d.Value + d.Key.Ms, clock + 1);
                    Run(d.Key, null);
                }
            if (timers.Count > 0)
                foreach (var t in timers.Where(t => t.Value <= clock).ToList())
                {
                    long now;
                    if (!timers.TryGetValue(t.Key, out now) || now != t.Value) continue;
                    timers.Remove(t.Key);
                    Fire(PluginEvent.Timer, t.Key, null);
                }
        }

        private void Follow(Player p)
        {
            if (p.Owner != this) return;
            var guest = GuestOf(p);
            if (guest.PlayerId != p.Id)
            {
                guest.PlayerId = p.Id;
                guest.Inside.Clear();
                guest.Panels.Clear();
                if (EntryRefusal(p) != null) { SendAway(p); return; }
                TellSteps(new[] { p });
                Fire(PluginEvent.Arrived, null, p);
            }
            LeaveHidden(p);
            foreach (var a in def.Areas)
            {
                bool inside = a.Value.Contains(p.X, p.Y);
                if (inside == guest.Inside.Contains(a.Key)) continue;
                if (inside) guest.Inside.Add(a.Key); else guest.Inside.Remove(a.Key);
                Fire(inside ? PluginEvent.Enter : PluginEvent.Leave, a.Key, p);
            }
        }

        private static void SendAway(Player p)
        {
            p.SendError("You cannot be here.");
            p.Client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array });
        }

        private Guest GuestOf(Player p)
        {
            Guest g;
            if (!guests.TryGetValue(p.AccountId, out g)) guests[p.AccountId] = g = new Guest(def.PlayerVars);
            return g;
        }

        private readonly Queue<Action> fromFights = new Queue<Action>();

        internal void Tell(PluginEvent what, string subject) 
        {
            fromFights.Enqueue(() =>
            {
                if (what == PluginEvent.FightLost) FightOver(subject);
                Fire(what, subject, null);
            });
        }

        internal int? Var(string name)
        {
            int n;
            return vars.TryGetValue(name, out n) ? n : (int?)null;
        }

        internal void ChangeVar(string name, int n, bool add)
        {
            if (!vars.ContainsKey(name)) Complain("a boss changes the variable \"" + name + "\", which this world does not have");
            else fromFights.Enqueue(() => SetVar(name, add ? (long)vars[name] + n : n));
        }

        internal void ChangeTiles(string name, string state)
        {
            PluginTiles t;
            if (!def.Tiles.TryGetValue(name, out t) || !t.States.ContainsKey(state)) Complain("a boss changes the tiles \"" + name + "\" to \"" + state + "\", which this world does not have");
            else fromFights.Enqueue(() => SetTiles(name, state));
        }

        private List<Player> Within(string area)
        {
            var a = def.Areas[area];
            return Players.Values.Where(p => p.Owner == this && a.Contains(p.X, p.Y)).ToList();
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
