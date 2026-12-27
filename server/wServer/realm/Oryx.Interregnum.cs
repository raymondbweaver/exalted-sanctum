using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public const string InterregnumPortal = "Interregnum Realm Portal";
        public const int InterregnumGap = 5;
        public static readonly IntPoint[] InterregnumCross =
        {
            new IntPoint(0, 0), new IntPoint(-InterregnumGap, 0), new IntPoint(InterregnumGap, 0), new IntPoint(0, -InterregnumGap), new IntPoint(0, InterregnumGap)
        };

        private sealed class InterregnumSpawner
        {
            public string Name, Line;
            public double Mark;
            public bool Done;
        }
        private readonly InterregnumSpawner[] interregnumSpawners =
        {
            new InterregnumSpawner { Name = "Interregnum Spawner 1", Mark = 0.33, Line = "Interregnum appears in the Haunted Hallows..." },
            new InterregnumSpawner { Name = "Interregnum Spawner 2", Mark = 0.66, Line = "Interregnum appears in the Shipwreck Cove..." },
        };

        private void InterregnumTick(RealmTime time)
        {
            if (RealmMap.Configured == null || RealmClosed || time.tickCount % world.Manager.Logic.TicksFor(1000) != 0) return;
            foreach (InterregnumSpawner s in interregnumSpawners)
            {
                if (s.Done || Score < ScoreGoal * s.Mark) continue;
                s.Done = true;
                Enemy at = world.Enemies.Values.FirstOrDefault(e => e.ObjectDesc?.ObjectId == s.Name);
                if (at == null) continue;
                ushort type = world.Manager.GameData.IdToObjectType[InterregnumPortal];
                foreach (IntPoint p in InterregnumCross)
                {
                    var portal = new Portal(world.Manager, type, null);
                    portal.Move(at.X + p.X, at.Y + p.Y);
                    world.EnterWorld(portal);
                    world.SeenEverywhere.Add(portal);
                }
                world.BroadcastPacket(new TextPacket
                {
                    Name = "#Vindication Announcer", ObjectId = at.Id, Stars = -1, BubbleTime = 0, Recipient = "", CleanText = "", Text = s.Line
                }, null);
                log.InfoFormat("Interregnum portals at {0:0},{1:0} in realm {2}", at.X, at.Y, world.Id);
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
