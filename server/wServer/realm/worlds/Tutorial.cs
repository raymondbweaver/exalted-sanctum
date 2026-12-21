using System.Linq;
using wServer.networking;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class Tutorial : World
    {
        public override bool TakesModifiers { get { return false; } }

        internal const string MAP = "wServer.realm.worlds.tutorial.jm";
        internal const float SpawnX = 127.5f, SpawnY = 232.5f;
        internal const float PortalX = 128.5f, PortalY = 24.5f;
        internal const float GodX = 128.5f, GodY = 58.5f;
        internal const float GodWakeRange = 8;
        internal const float AggregateWakeX = 125.3f;
        internal const int DoorRowNorth = 56, DoorRowSouth = 70;
        private const int OpenAfterMs = 200;

        private bool clustersPlaced, roomShut, roomOpen;

        public Tutorial(bool isLimbo)
        {
            Id = TUT_ID;
            Name = "Tutorial";
            Background = 0;
            Difficulty = 0;
            IsLimbo = isLimbo;
            SetMusic("Overworld");
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            if (!IsLimbo)
                LoadMap(MAP, MapType.Json);
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new Tutorial(false));
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Players.Count == 0) return;
            if (!clustersPlaced && Players.Values.Any(p => p.Y > 128.5f && p.Y < 132f && p.X <= AggregateWakeX))
                PlaceClusters();
            if (!roomShut && Players.Values.Any(p => (p.X - GodX) * (p.X - GodX) + (p.Y - GodY) * (p.Y - GodY) <= GodWakeRange * GodWakeRange))
                ShutRoom();
            if (roomShut && !roomOpen && !Enemies.Values.Any(e => e.ObjectDesc.ObjectId == "Evil Chicken God"))
            {
                roomOpen = true;
                Timers.Add(new WorldTimer(OpenAfterMs, (w, t) => OpenRoom()));
            }
        }

        private void PlaceClusters()
        {
            clustersPlaced = true;
            foreach (var placer in Enemies.Values.Where(e => e.ObjectDesc.ObjectId == "Tutorial Aggregate Placer").ToList())
            {
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        Add(dx == 0 && dy == 0 ? "Tutorial Aggregate Gun" :
                            dx == 0 || dy == 0 ? "Tutorial Straight Aggregate Gun" : "Tutorial Diagonal Aggregate Gun",
                            placer.X + dx, placer.Y + dy);
                LeaveWorld(placer);
            }
        }

        private void ShutRoom()
        {
            roomShut = true;
            for (int x = 127; x <= 129; x++) Add("Grey Wall", x + 0.5f, DoorRowSouth + 0.5f);
        }

        private void OpenRoom()
        {
            foreach (var wall in StaticObjects.Values.Where(s => s.ObjectDesc != null && s.ObjectDesc.ObjectId == "Grey Wall" &&
                                                                  ((int)s.Y == DoorRowNorth || (int)s.Y == DoorRowSouth)).ToList())
            {
                var tile = Map[(int)wall.X, (int)wall.Y];
                if (tile.ObjType == wall.ObjectType)
                {
                    var open = tile.Clone();
                    open.ObjType = 0;
                    Map[(int)wall.X, (int)wall.Y] = open;
                }
                LeaveWorld(wall);
            }
            ushort grey;
            if (!Manager.GameData.IdToObjectType.TryGetValue("Grey Wall", out grey)) return;
            foreach (int y in new[] { DoorRowNorth, DoorRowSouth })
                for (int x = 127; x <= 129; x++)
                {
                    var tile = Map[x, y];
                    if (tile.ObjType != grey) continue;
                    var open = tile.Clone();
                    open.ObjType = 0;
                    open.ObjectDesc = null;
                    Map[x, y] = open;
                }
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal static bool Required
        {
            get
            {
                string v;
                if (!Program.Settings.TryGetValue("tutorialRequired", out v) || v == null) return true;
                v = v.Trim().ToLowerInvariant();
                return v != "false" && v != "off" && v != "0";
            }
        }

        internal static bool Holds(db.Account acc, World world)
        {
            return acc.TutorialStage < Player.StageTutorial && !(world is Tutorial) && !(world is Kitchen) && !(world is Test) && Required;
        }
    }
}
// Last modified by raymond at 2:02 AM EST December 21st, 2026
