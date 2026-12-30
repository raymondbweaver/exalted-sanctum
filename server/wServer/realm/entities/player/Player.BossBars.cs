using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private const int MaxBossBars = 5;
        private const double BossBarRange = 100;

        private int toldQuest = -1;
        private int[] toldBars;

        private int[] BossBars()
        {
            var near = new List<Enemy>();
            foreach (var kv in Owner.BarBosses)
                if (this.DistSqr(kv.Value) <= BossBarRange * BossBarRange && !Withheld(kv.Value)) near.Add(kv.Value);
            IEnumerable<Enemy> shown = near.Count > MaxBossBars ? near.OrderBy(e => this.DistSqr(e)).Take(MaxBossBars) : near;
            return shown.Select(e => e.Id).OrderBy(id => id).ToArray();
        }

        private void TellQuest()
        {
            int quest = questEntity == null || Withheld(questEntity) ? -1 : questEntity.Id;
            int[] bars = BossBars();
            bool first = toldBars == null;
            if (!first && quest == toldQuest && bars.SequenceEqual(toldBars)) return;
            toldQuest = quest;
            toldBars = bars;
            if (first && quest == -1 && bars.Length == 0) return;
            Owner.Timers.Add(new WorldTimer(100, (w, t) => client.SendPacket(new QuestObjIdPacket { ObjectID = quest, Bars = bars })));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
