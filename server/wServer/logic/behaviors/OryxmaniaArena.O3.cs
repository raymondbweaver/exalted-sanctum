using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using wServer.logic.loot;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.worlds;
using db;

namespace wServer.logic.behaviors
{

    internal class FormOrder : Behavior
    {
        private readonly ushort children;
        private readonly double range;
        private readonly string targetStateName;
        private State targetState;

        public FormOrder(double range, string children, string targetState)
        {
            this.range = range;
            this.children = BehaviorDb.InitGameData.IdToObjectType[children];
            targetStateName = targetState;
        }

        internal static State StateOf(RealmManager manager, ushort type, string name)
        {
            var form = OryxmaniaForms.For(type);
            if (form != null) return form.Find(name);
            Tuple<State, Loot> def;
            return manager.Behaviors.Definitions.TryGetValue(type, out def) ? def.Item1.Find(name) : null;
        }

        internal static State StateIn(World w, ushort type, string name)
        {
            if (w is OryxmaniaSanctuary || w is OryxmaniaArenaWorld) return StateOf(w.Manager, type, name);
            Tuple<State, Loot> def;
            return w.Manager.Behaviors.Definitions.TryGetValue(type, out def) ? def.Item1.Find(name) : null;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            if (targetState == null) targetState = StateOf(host.Manager, children, targetStateName);
            if (targetState == null) return;
            foreach (Entity i in host.GetNearestEntities(range, children))
                if (!i.CurrentState.Is(targetState) && Order.Obeys(i, host, range))
                {
                    i.ExitState(time);
                    i.SwitchTo(targetState);
                }
        }
    }

    internal class ManiaHealthScale : Behavior
    {
        private readonly int percent, sharePct, pastPlayers;
        private readonly bool halfUp;

        public ManiaHealthScale(int percent, int sharePct, int pastPlayers, bool halfUp)
        {
            this.percent = percent;
            this.sharePct = sharePct;
            this.pastPlayers = pastPlayers;
            this.halfUp = halfUp;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var enemy = host as Enemy;
            if (enemy == null || host.Owner == null) return;
            host.StateStorage[HeroicHealthScale.Key] = true;
            int players = Math.Max(1, host.Owner.Players.Count);
            if (state != null && (int)state == players) return;
            state = players;
            long baseHp = (long)enemy.BaseMaxHP * percent / 100;
            long extra = baseHp * sharePct * Math.Max(0, players - pastPlayers);
            int max = (int)(baseHp + (halfUp ? (extra + 50) / 100 : extra / 100));
            if (max == enemy.MaxHP || enemy.MaxHP <= 0) return;
            enemy.HP = (int)Math.Max(1, (long)enemy.HP * max / enemy.MaxHP);
            enemy.MaxHP = max;
            enemy.UpdateCount++;
        }
    }

    internal class ManiaEvent : Behavior
    {
        private readonly string name;

        public ManiaEvent(string name)
        {
            this.name = name;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var w = host.Owner as OryxmaniaSanctuary;
            if (w != null) w.OnFightEvent(name, host);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    internal class OriginalLoot : Behavior
    {
        protected internal override void Resolve(State parent)
        {
            parent.Death += (sender, e) =>
            {
                var enemy = e.Host as Enemy;
                Tuple<State, Loot> def;
                if (enemy != null && e.Host.Manager.Behaviors.Definitions.TryGetValue(e.Host.ObjectType, out def) && def.Item2 != null)
                    def.Item2.Handle(enemy, e.Time);
            };
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
