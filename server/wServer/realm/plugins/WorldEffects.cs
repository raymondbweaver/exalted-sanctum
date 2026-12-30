using System;
using System.Collections.Generic;
using System.Linq;
using ExaltedSanctum.Protocol;
using log4net;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    public struct EffectPlace
    {
        public float X, Y;
        public Entity On;
        public static EffectPlace At(float x, float y) { return new EffectPlace { X = x, Y = y }; }
        public static EffectPlace Of(Entity e, bool attached) { return new EffectPlace { X = e.X, Y = e.Y, On = attached ? e : null }; }
    }

    public sealed class WorldEffects
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(WorldEffects));

        private sealed class Running
        {
            public PluginEffect Effect;
            public Entity Owner, On, EndOn;
            public string Name;
            public long Began;
            public HashSet<int> To;
            public bool Thrown;
            public bool Hidden;
        }

        private readonly World world;
        private readonly List<Running> alive = new List<Running>();
        private readonly HashSet<int> met = new HashSet<int>();
        private readonly Dictionary<byte, int> fights = new Dictionary<byte, int>();
        private double spare = PluginEffectRules.MaxAlive;
        private long filled = Now;
        private readonly HashSet<string> said = new HashSet<string>();
        private int lastId;

        internal WorldEffects(World world) { this.world = world; }

        private static long Now { get { return Environment.TickCount64; } }
        public int Count { get { return alive.Count; } }

        public int Show(PluginEffect what, EffectPlace at, EffectPlace? end = null, Entity owner = null, string name = null, float turn = 0, int room = -1, IEnumerable<Player> to = null)
        {
            Meet();
            var e = what.Copy();
            var old = name == null ? null : alive.FirstOrDefault(r => r.Owner == owner && r.Name == name);
            e.X = at.X; e.Y = at.Y; e.On = at.On == null ? 0 : at.On.Id;
            if (end != null) { e.EndX = end.Value.X; e.EndY = end.Value.Y; e.EndOn = end.Value.On == null ? 0 : end.Value.On.Id; }
            if (e.Kind.IndexOf("angle") >= 0) e["angle"] = (e["angle"] + turn) % 360f;
            e.Room = (byte)(room >= 0 ? room : world.EffectRoom(at.X, at.Y));
            int fight;
            fights.TryGetValue(e.Room, out fight);
            e.Fight = fight;
            e.Id = lastId + 1;
            string wrong = e.Wrong(), called = e.Kind.Name + (name == null ? "" : " \"" + name + "\"") + " is not shown";
            if (wrong != null) { Complain(called + ": " + wrong); return 0; }
            if (!Room(e, old, called)) return 0;

            bool hidden = InHidden(e, at.On, end == null ? null : end.Value.On);
            if (hidden && owner != null) return 0;
            anyHidden |= hidden;
            lastId++;
            var run = new Running { Effect = e, Owner = owner, On = at.On, EndOn = end == null ? null : end.Value.On, Name = name, Began = Now, To = to == null ? null : new HashSet<int>(to.Select(p => p.Id)), Hidden = hidden };
            spare--;
            if (old != null)
            {
                alive.Remove(old);
                if (old.To == null && run.To == null && !(hidden && !old.Hidden)) e.Id = old.Effect.Id;
                else Send(Ending(new[] { old }), null);
            }
            alive.Add(run);
            if (!hidden) Send(Showing(run, run.Began), run.To);
            return e.Id;
        }

        internal int Throw(Position from, Position to, int ms, uint colour)
        {
            var e = new PluginEffect(PluginEffectRules.Find(PluginEffectRules.Throw)) { Ms = ms };
            e["color"] = colour & 0xFFFFFF;
            int id = Show(e, EffectPlace.At(from.X, from.Y), EffectPlace.At(to.X, to.Y), room: 0);
            if (id != 0) alive[alive.Count - 1].Thrown = true;
            return id;
        }

        private bool Room(PluginEffect e, Running old, string called)
        {
            long now = Now;
            spare = Math.Min(PluginEffectRules.MaxAlive, spare + (now - filled) * PluginEffectRules.MaxPerSecond / 1000.0);
            filled = now;
            var peaks = world.PluginPeaks;
            if (spare < 1) { peaks.Dropped(PluginPeaks.Fresh, PluginEffectRules.MaxAlive, called + ": there are more than " + PluginEffectRules.MaxPerSecond + " a second"); return false; }
            int running = alive.Count - (old == null ? 0 : 1);
            if (running >= PluginEffectRules.MaxAlive) { peaks.Dropped(PluginPeaks.Effects, PluginEffectRules.MaxAlive, called + ": " + PluginEffectRules.MaxAlive + " are running"); return false; }
            int pictures = alive.Where(r => r != old).Sum(r => r.Effect.Pictures) + e.Pictures;
            if (pictures > PluginEffectRules.MaxPictures) { peaks.Dropped(PluginPeaks.Pictures, PluginEffectRules.MaxPictures, called + ": all together would draw " + pictures + " pictures, and " + PluginEffectRules.MaxPictures + " are the most"); return false; }
            peaks.Used(PluginPeaks.Fresh, (int)Math.Ceiling(PluginEffectRules.MaxAlive - spare) + 1, PluginEffectRules.MaxAlive);
            peaks.Used(PluginPeaks.Effects, running + 1, PluginEffectRules.MaxAlive);
            peaks.Used(PluginPeaks.Pictures, pictures, PluginEffectRules.MaxPictures);
            return true;
        }

        private void Complain(string what)
        {
            if (said.Add(what)) log.WarnFormat("Plugin effects of {0} ({1}): {2}", world.Name, world.Id, what);
        }

        public void Cancel(int id) { End(r => r.Effect.Id == id); }

        public void Cancel(Entity owner, string name) { End(r => r.Owner == owner && !r.Thrown && (name == "*" || r.Name == name)); }

        private void End(Predicate<Running> which)
        {
            var over = alive.FindAll(which);
            if (over.Count == 0) return;
            alive.RemoveAll(which);
            over.RemoveAll(r => r.Hidden);
            if (over.Count > 0) Send(Ending(over), null);
        }

        public void NewFight(int room)
        {
            Meet();
            byte r = (byte)room;
            int fight;
            fights.TryGetValue(r, out fight);
            fights[r] = fight + 1;
            alive.RemoveAll(e => e.Effect.Room == r);
            Send(FightOf(r), null);
        }

        internal void Tick()
        {
            long now = Now;
            alive.RemoveAll(r => now - r.Began >= r.Effect.Ms);
            End(r => Gone(r.Owner) || Gone(r.On) || Gone(r.EndOn));
            HiddenChanged();
            Meet();
        }

        private bool InHidden(PluginEffect e, Entity on, Entity endOn)
        {
            var hidden = world.Hidden;
            if (hidden == null || !e.Kind.Placed) return false;
            return (on == null ? hidden.At(e.X, e.Y) : hidden.At(on.X, on.Y)) || e.Kind.Ends && (endOn == null ? hidden.At(e.EndX, e.EndY) : hidden.At(endOn.X, endOn.Y));
        }

        internal void HiddenChanged()
        {
            if (world.Hidden == null && !anyHidden) return;
            anyHidden = false;
            long now = Now;
            foreach (var r in alive)
            {
                bool hidden = InHidden(r.Effect, r.On, r.EndOn);
                anyHidden |= hidden;
                if (hidden == r.Hidden) continue;
                r.Hidden = hidden;
                Send(hidden ? Ending(new[] { r }) : Showing(r, now), r.To);
            }
        }
        private bool anyHidden;

        private bool Gone(Entity e)
        {
            var enemy = e as Enemy;
            return e != null && (e.Owner != world || enemy != null && enemy.isDead);
        }

        private void Meet()
        {
            foreach (var p in world.Players.Values)
            {
                if (p.Owner != world || !met.Add(p.Id)) continue;
                foreach (var f in fights) p.Client.SendPacket(FightOf(f.Key));
                long now = Now;
                foreach (var r in alive)
                    if (!r.Hidden && (r.To == null || r.To.Contains(p.Id)) && now - r.Began < r.Effect.Ms) p.Client.SendPacket(Showing(r, now));
            }
        }

        private void Send(PluginEffectPacket packet, HashSet<int> to)
        {
            foreach (var p in world.Players.Values)
                if (p.Owner == world && (to == null || to.Contains(p.Id))) p.Client.SendPacket(packet);
        }

        private PluginEffectPacket Showing(Running r, long now)
        {
            r.Effect.AgeMs = (int)Math.Max(0, now - r.Began);
            return new PluginEffectPacket(new PluginEffectMessage { Kind = PluginEffectMessage.Kinds.Show, World = world.Id, Effect = r.Effect });
        }

        private PluginEffectPacket Ending(IEnumerable<Running> which)
        {
            return new PluginEffectPacket(new PluginEffectMessage { Kind = PluginEffectMessage.Kinds.Cancel, World = world.Id, Ids = which.Select(r => r.Effect.Id).ToList() });
        }

        private PluginEffectPacket FightOf(byte room)
        {
            return new PluginEffectPacket(new PluginEffectMessage { Kind = PluginEffectMessage.Kinds.Fight, World = world.Id, Room = room, Fight = fights[room] });
        }
    }
}

namespace wServer.realm
{
    public abstract partial class World
    {
        private plugins.WorldEffects pluginEffects;

        public plugins.WorldEffects PluginEffects { get { return pluginEffects ?? (pluginEffects = new plugins.WorldEffects(this)); } }

        private void TickPluginEffects() { if (pluginEffects != null) pluginEffects.Tick(); }

        internal virtual int EffectRoom(float x, float y) { return 0; }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
