using System;
using System.Collections.Generic;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    internal class PentaractHeart : Behavior
    {
        private const double Radius = 15;
        private const int BeamMs = 200, ReviveMs = 15000;
        private const float SendRange = 30;
        private const uint Red = 0xFF0000, Yellow = 0xFFFF00;

        private readonly ushort tower, corpse;

        private sealed class Heart
        {
            public Position[] Spots;
            public Entity[] Towers;
            public Entity[] Corpses;
            public int Beam, Since = -1;
            public bool Done;
        }

        public PentaractHeart(string tower, string corpse)
        {
            this.tower = BehaviorDb.InitGameData.IdToObjectType[tower];
            this.corpse = BehaviorDb.InitGameData.IdToObjectType[corpse];
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var h = new Heart { Spots = new Position[5], Towers = new Entity[5] };
            for (int i = 0; i < 5; i++)
            {
                double a = i * 72 * Math.PI / 180;
                h.Spots[i] = new Position { X = host.X + (float)(Radius * Math.Cos(a)), Y = host.Y + (float)(Radius * Math.Sin(a)) };
                h.Towers[i] = Make(host, tower, h.Spots[i]);
            }
            state = h;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var h = state as Heart;
            if (h == null || h.Done || host.Owner == null) return;
            if (h.Corpses != null)
            {
                h.Done = true;
                foreach (Entity c in h.Corpses)
                    if (c.Owner != null) c.Owner.LeaveWorld(c);
                var enemy = host as Enemy;
                if (enemy != null) enemy.Death(time);
                return;
            }
            int up = 0;
            for (int i = 0; i < 5; i++)
                if (Alive(h.Towers[i])) up++;
            if (up == 0)
            {
                h.Corpses = new Entity[5];
                for (int i = 0; i < 5; i++) h.Corpses[i] = Make(host, corpse, h.Spots[i]);
                return;
            }
            if (up < 5)
            {
                h.Since = h.Since < 0 ? 0 : h.Since + time.thisTickTimes;
                if (h.Since >= ReviveMs)
                {
                    for (int i = 0; i < 5; i++)
                        if (!Alive(h.Towers[i])) h.Towers[i] = Make(host, tower, h.Spots[i]);
                    h.Since = -1;
                    up = 5;
                }
            }
            h.Beam -= time.thisTickTimes;
            if (h.Beam > 0) return;
            h.Beam += BeamMs;
            if (h.Beam <= 0) h.Beam = BeamMs;
            var beams = new List<Packet>();
            for (int i = 0; i < 5; i++)
            {
                Entity t = h.Towers[i];
                if (!Alive(t)) continue;
                int j = Random.Next(4);
                if (j >= i) j++;
                beams.Add(new ShowEffectPacket
                {
                    EffectType = EffectType.Stream, TargetId = 0, PosA = new Position { X = t.X, Y = t.Y }, PosB = h.Spots[j],
                    Color = new ARGB(up == 5 ? Red : Yellow)
                });
            }
            foreach (Player p in host.Owner.Players.Values)
            {
                float dx = p.X - host.X, dy = p.Y - host.Y;
                if (dx * dx + dy * dy <= SendRange * SendRange) p.Client.SendPackets(beams);
            }
        }

        private static bool Alive(Entity e)
        {
            return e != null && e.Owner != null;
        }

        private static Entity Make(Entity host, ushort kind, Position at)
        {
            Entity e = Entity.Resolve(host.Manager, kind);
            e.Move(at.X, at.Y);
            host.Owner.EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
