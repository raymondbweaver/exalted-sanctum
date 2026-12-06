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
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId),
                ObjectId = host.Id,
                Stars = -1,
                BubbleTime = bubble,
                Recipient = "",
                Text = text,
                CleanText = ""
            }, null);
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
            object o;
            var player = host.StateStorage.TryGetValue(ChatTransition.SpeakerKey, out o) ? o as Player : null;
            if (player == null || player.Owner != host.Owner) return;
            var at = new Position { X = player.X, Y = player.Y };
            host.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.BeachBall,
                TargetId = host.Id,
                PosA = at,
                PosB = new Position { X = host.X, Y = host.Y },
                Color = new ARGB(gift),
                Duration = 1.6f
            }, null);
            host.Owner.Timers.Add(new WorldTimer(1630, (world, t) =>
            {
                var g = Entity.Resolve(world.Manager, gift);
                g.Move(at.X, at.Y);
                world.EnterWorld(g);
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
