using System;
using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.plugins;

namespace wServer.logic.plugins
{
    internal sealed class ShowPluginEffect : Behavior
    {
        private sealed class Told
        {
            public int Left;
            public bool Over;
            public readonly List<int> Ids = new List<int>();
        }

        private readonly PluginEffect effect;
        private readonly string name, at, end;
        private readonly bool attached, aim, keep;
        private readonly float range;
        private readonly Cooldown coolDown;
        private readonly int offset;

        public ShowPluginEffect(PluginEffect effect, string name, string at, string end, bool attached, bool aim, double range, bool keep, Cooldown coolDown, int offset)
        {
            this.effect = effect;
            this.name = name;
            this.at = at;
            this.end = end;
            this.attached = attached;
            this.aim = aim;
            this.range = (float)range;
            this.keep = keep;
            this.coolDown = coolDown;
            this.offset = offset;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { state = new Told { Left = Cooldown.OnEntry(offset, time) }; }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var told = state as Told;
            if (told == null || told.Over || !Cooldown.Elapse(ref told.Left, time)) return;
            int id = Show(host);
            if (id < 0) return;
            if (id > 0 && !keep)
            {
                if (told.Ids.Count >= PluginEffectRules.MaxAlive) told.Ids.RemoveAt(0);
                told.Ids.Add(id);
            }
            told.Over = coolDown.CoolDown == 0;
            told.Left = Cooldown.Rearm(told.Left, coolDown.Next(Random), time);
        }

        protected override void OnStateExit(Entity host, RealmTime time, ref object state)
        {
            var told = state as Told;
            if (told != null && host.Owner != null)
                foreach (int id in told.Ids) host.Owner.PluginEffects.Cancel(id);
            state = null;
        }

        private int Show(Entity host)
        {
            if (host.Owner == null) return -1;
            Entity player = null;
            if (aim || at == "player" || end == "player")
            {
                player = host.GetNearestEntity(range, null);
                if (player == null) return -1;
            }
            float turn = aim ? (float)(Math.Atan2(player.Y - host.Y, player.X - host.X) * 180 / Math.PI) : 0;
            return host.Owner.PluginEffects.Show(effect, Place(at, host, player), end == null ? (EffectPlace?)null : Place(end, host, player), host, name, turn);
        }

        private EffectPlace Place(string where, Entity host, Entity player)
        {
            var enemy = host as Enemy;
            if (where == "spawn" && enemy != null) return EffectPlace.At(enemy.SpawnPoint.X, enemy.SpawnPoint.Y);
            return EffectPlace.Of(where == "player" ? player : host, attached);
        }
    }

    internal sealed class CancelPluginEffect : Behavior
    {
        private readonly string name;
        public CancelPluginEffect(string name) { this.name = name; }
        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
        protected override void OnStateEntry(Entity host, RealmTime time, ref object state) { if (host.Owner != null) host.Owner.PluginEffects.Cancel(host, name); }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
