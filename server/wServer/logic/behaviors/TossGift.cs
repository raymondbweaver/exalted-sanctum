using wServer.logic.loot;
using wServer.logic.transitions;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.behaviors
{
    public class Speak : Behavior
    {
        private readonly string text;
        private readonly byte bubble;

        public Speak(string text, byte bubble = 5)
        {
            this.text = text;
            this.bubble = bubble;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            Fx.Say(host, text, bubble);
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }

    public class TossGift : Behavior
    {
        private readonly ushort gift, bag;
        private readonly int bags;

        public TossGift(string gift, string bag, int bags)
        {
            this.gift = BehaviorDb.InitGameData.IdToObjectType[gift];
            this.bag = BehaviorDb.InitGameData.IdToObjectType[bag];
            this.bags = bags;
        }

        private static readonly float[,] BagOffsets = { { -0.06f, -0.05f }, { -0.07f, 0.07f } };

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            var player = Foe.Held<Player>(host, ChatTransition.SpeakerKey);
            if (player == null || player.Owner != host.Owner) return;
            var at = new Position { X = player.X, Y = player.Y };
            Fx.ThrowObject(host, at, 1.6f, gift);
            host.Owner.Timers.Add(new WorldTimer(1630, (world, t) =>
            {
                var g = Bring.In(world, gift, at.X, at.Y);
                world.Timers.Add(new WorldTimer(1220, (w2, t2) =>
                {
                    for (int i = 0; i < bags; i++)
                    {
                        var c = new Container(w2.Manager, bag, LootBagPolicy.LifetimeMs(0), true);
                        int k = i % BagOffsets.GetLength(0);
                        c.Move(at.X + BagOffsets[k, 0], at.Y + BagOffsets[k, 1]);
                        w2.EnterWorld(c);
                    }
                    w2.Timers.Add(new WorldTimer(200, (w3, t3) => { if (g.Owner != null) w3.LeaveWorld(g); }));
                }));
            }));
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state) { }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
