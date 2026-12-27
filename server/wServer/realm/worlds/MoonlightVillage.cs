using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class MoonlightVillage : World
    {
        public const string MAP = "wServer.realm.worlds.moonlightvillage.jm";

        internal const float CentreX = 122.5f, CentreY = 113.5f, GatherX = 122.5f, GatherY = 117.5f;

        internal const float ArenaLeft = 109f, ArenaRight = 136f, ArenaTop = 98f, ArenaBottom = 129f;

        internal static readonly Dictionary<string, Position> Rest = new Dictionary<string, Position>
        {
            { "MV Drummer Kaguya", new Position { X = 119.9f, Y = 115.0f } },
            { "MV Sage Genji", new Position { X = 122.5f, Y = 110.5f } },
            { "MV Dancer Miko", new Position { X = 125.1f, Y = 115.0f } }
        };

        internal static readonly float[] Boundary =
        {
            108.5f, 98.5f, 108.5f, 102.5f, 108.5f, 124.5f, 108.5f, 127.5f, 109.5f, 97.5f, 109.5f, 98.5f, 109.5f, 127.5f, 109.5f, 128.5f,
            110.5f, 99.5f, 110.5f, 127.5f, 111.5f, 100.5f, 111.5f, 126.5f, 112.5f, 101.5f, 112.5f, 125.5f, 113.5f, 102.5f, 113.5f, 124.5f,
            131.5f, 102.5f, 131.5f, 124.5f, 132.5f, 101.5f, 132.5f, 125.5f, 133.5f, 100.5f, 133.5f, 126.5f, 134.5f, 97.5f, 134.5f, 98.5f,
            134.5f, 99.5f, 134.5f, 127.5f, 134.5f, 128.5f, 135.5f, 98.5f, 135.5f, 102.5f, 135.5f, 124.5f, 135.5f, 127.5f
        };

        private static readonly KeyValuePair<string, Position>[] Lanterns =
        {
            Spot("MV Wood Toro", 29.5f, 87.5f), Spot("MV Wood Toro", 45.5f, 95.5f),
            Spot("MV Toro Small", 114.5f, 92.5f), Spot("MV Toro Medium", 130.5f, 92.5f), Spot("MV Toro Medium", 108.5f, 97.5f),
            Spot("MV Toro Large", 135.5f, 97.5f), Spot("MV Toro Large", 98.5f, 105.5f), Spot("MV Toro Medium", 104.5f, 105.5f),
            Spot("MV Toro Small", 139.5f, 105.5f), Spot("MV Toro Medium", 98.5f, 120.5f), Spot("MV Toro Small", 104.5f, 120.5f),
            Spot("MV Toro Medium", 139.5f, 121.5f), Spot("MV Toro Large", 108.5f, 128.5f), Spot("MV Toro Small", 135.5f, 128.5f),
            Spot("MV Toro Medium", 114.5f, 132.5f), Spot("MV Toro Large", 130.5f, 132.5f),
            Spot("MV Toro Large", 114.5f, 86.5f), Spot("MV Toro Small", 130.5f, 86.5f), Spot("MV Toro Large", 145.5f, 105.5f),
            Spot("MV Toro Medium", 145.5f, 121.5f), Spot("MV Toro Medium", 181.5f, 107.5f), Spot("MV Toro Medium", 181.5f, 118.5f),
            Spot("MV Toro Medium", 214.5f, 112.5f), Spot("MV Toro Medium", 214.5f, 120.5f), Spot("MV Toro Small", 114.5f, 138.5f),
            Spot("MV Toro Large", 130.5f, 138.5f), Spot("MV Wood Toro", 64.5f, 140.5f), Spot("MV Toro Medium", 75.5f, 155.5f)
        };

        private static KeyValuePair<string, Position> Spot(string id, float x, float y)
        {
            return new KeyValuePair<string, Position>(id, new Position { X = x, Y = y });
        }

        internal readonly string StartAt;

        internal readonly List<string> PlanOrder = new List<string>();
        internal readonly List<string> Plan = new List<string>();

        public MoonlightVillage() : this("") { }

        public MoonlightVillage(string startAt)
        {
            StartAt = startAt ?? "";
            int semi = StartAt.IndexOf(';');
            if (semi >= 0)
            {
                PlanOrder.AddRange(StartAt.Substring(0, semi).Split(',').Select(t => t.Trim().ToLowerInvariant()).Where(t => t != ""));
                Plan.AddRange(StartAt.Substring(semi + 1).Split(',').Select(t => t.Trim()).Where(t => t != ""));
                StartAt = "dance";
            }
            Name = "Moonlight Village";
            Background = 0;
            AllowTeleport = false;
            SightRadius = 20;
            SetRemovalMS(60 * 1000);
            SetMusic("MoonlightVillage");
        }

        internal bool TutorialDone { get; set; }
        internal int TutorialPart { get; set; }
        internal string Stage = "tutorial";
        internal string Dancer = "";
        internal int Spirits, LootTier;
        internal readonly List<string> Order = new List<string>();
        internal readonly List<string> PhasesDone = new List<string>();
        internal string LanternStyle = "";
        internal string HelperSet = "";
        internal readonly Queue<string> ForceHelperSets = new Queue<string>();
        internal int SupportKind;
        internal string LootOpened = "";
        internal readonly MvFishingGame Fishing = new MvFishingGame();

        internal string BarTitle;
        internal int BarMax, BarValue;

        internal void ShowBar(string title, int max)
        {
            BarTitle = title;
            BarMax = max;
            BarValue = 0;
            foreach (var p in Players.Values) SendBar(p, true);
        }

        internal void StepBar(int value)
        {
            if (BarTitle == null || value == BarValue) return;
            BarValue = value;
            foreach (var p in Players.Values) SendBar(p, false);
        }

        internal void HideBar()
        {
            BarTitle = null;
        }

        private void SendBar(Player p, bool fresh)
        {
            if (p.Client == null) return;
            p.Client.SendPacket(new TypedNotificationPacket
            {
                Type = NoticeType.ProgressBar, Flag = (byte)(fresh ? 0x2a : 0x28), Text = fresh ? BarTitle : "", A = BarMax, B = BarValue
            });
        }

        internal void Behavior(string text, int objectId, int rgb)
        {
            foreach (var p in Players.Values)
                if (p.Client != null)
                    p.Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Behavior, Flag = 0x1a, Text = text, Extra = "", A = objectId, B = rgb });
        }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            var p = entity as Player;
            if (p != null && BarTitle != null)
            {
                SendBar(p, true);
                if (BarValue > 0) SendBar(p, false);
            }
            return id;
        }

        private static readonly (string Id, float X, float Y)[] Shrine =
        {
            ("MV Candles", 192.5f, 99.5f),
            ("MV Candles", 196.5f, 107.5f),
            ("MV Candles", 197.5f, 118.5f),
            ("MV Candles", 198.5f, 118.5f),
            ("MV Candles", 200.5f, 127.5f),
            ("MV Incense", 197.5f, 107.5f),
            ("MV Incense", 196.5f, 118.5f),
            ("MV Temple Books", 191.5f, 99.5f),
            ("MV Temple Books", 191.5f, 124.5f),
            ("MV Cups", 205.5f, 111.5f),
            ("MV Kettle", 204.5f, 111.5f),
            ("MV Cauldron Hover", 206.5f, 106.5f)
        };

        internal static readonly float[] Fireflies =
        {
            50.7f, 144.2f, 56.1f, 142.8f, 56.1f, 143.9f, 58.1f, 143.6f, 59.3f, 143.5f, 66.2f, 146.7f, 67.3f, 156.8f, 67.7f, 141.6f, 68.4f,
            141.1f, 72.4f, 145.2f, 73.0f, 140.5f, 77.5f, 155.7f, 97.7f, 170.2f, 97.9f, 168.3f, 98.4f, 168.5f, 98.7f, 161.0f, 100.6f, 185.5f,
            100.8f, 177.7f, 100.9f, 173.3f, 105.6f, 164.1f, 106.5f, 165.2f, 108.2f, 180.1f, 108.9f, 161.9f, 110.7f, 174.4f, 112.0f, 187.7f,
            112.8f, 63.2f, 113.3f, 59.3f, 115.4f, 175.5f, 115.7f, 160.5f, 116.1f, 175.4f, 116.2f, 184.4f, 118.2f, 62.9f, 118.6f, 186.9f,
            119.3f, 180.5f, 120.1f, 166.8f, 120.5f, 60.2f, 120.9f, 62.8f, 123.4f, 185.7f, 124.3f, 183.2f, 124.3f, 184.2f, 126.3f, 182.6f,
            126.7f, 163.8f, 128.2f, 166.5f, 128.2f, 186.8f, 128.3f, 183.8f, 130.2f, 61.5f, 132.7f, 170.0f, 134.1f, 181.6f, 135.5f, 162.1f,
            137.1f, 152.9f, 137.3f, 174.5f, 139.4f, 161.4f, 141.3f, 181.3f, 142.4f, 180.3f, 142.9f, 154.8f, 143.4f, 164.2f, 145.1f, 188.4f,
            146.3f, 175.4f, 148.5f, 180.4f, 148.7f, 169.0f, 149.0f, 163.7f, 149.7f, 168.9f, 151.1f, 160.6f, 152.1f, 162.7f
        };

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            foreach (var l in Lanterns) Add(l.Key, l.Value.X, l.Value.Y);
            foreach (var p in Shrine) Add(p.Id, p.X, p.Y);
            Add("MV Kitsune Umi", 40.5f, 92.5f);
            Add("MV Tutorial System", 45.5f, 113.5f);
            Add("MV Main Control System", CentreX, CentreY);
            Add("MV Fishing Minigame", MvFishingGame.PondX, MvFishingGame.PondY);
            if (StartAt != "")
            {
                TutorialDone = true;
                OpenStreet();
            }
        }

        internal Entity Add(string id, float x, float y)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = Entity.Resolve(Manager, type);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new MoonlightVillage());
        }

        internal bool StreetOpen { get; private set; }
        internal bool StairsOpen { get; private set; }

        internal void OpenStreet()
        {
            if (StreetOpen) return;
            StreetOpen = true;
            RemoveAll("MV No Walk Tutorial");
        }

        internal void OpenStairs()
        {
            if (StairsOpen) return;
            StairsOpen = true;
            RemoveAll("MV No Walk Festival");
        }

        private static List<KeyValuePair<IntPoint, string[]>> floor;
        private static readonly object floorLock = new object();

        private static List<KeyValuePair<IntPoint, string[]>> FloorTiles()
        {
            lock (floorLock)
            {
                if (floor != null) return floor;
                var all = new List<KeyValuePair<IntPoint, string[]>>();
                using (var s = typeof(MoonlightVillage).Assembly.GetManifestResourceStream("wServer.realm.worlds.moonlightvillage.floor.txt"))
                using (var r = new System.IO.StreamReader(s))
                {
                    string line;
                    while ((line = r.ReadLine()) != null)
                    {
                        if (line.Length == 0 || line[0] == '#') continue;
                        var p = line.Split(new[] { ' ' }, 3);
                        all.Add(new KeyValuePair<IntPoint, string[]>(new IntPoint(int.Parse(p[0]), int.Parse(p[1])), p[2].Split('|')));
                    }
                }
                return floor = all;
            }
        }

        internal int FloorState { get; private set; }

        internal void Floor(int state)
        {
            FloorState = state;
            foreach (var t in FloorTiles())
            {
                ushort type;
                int x = t.Key.X, y = t.Key.Y;
                if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                if (!Manager.GameData.IdToTileType.TryGetValue(t.Value[state], out type) || Map[x, y].TileId == type) continue;
                var tile = Map[x, y].Clone();
                tile.TileId = type;
                Map[x, y] = tile;
            }
        }

        internal int Gates()
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue("MV No Walk Festival", out type)) return -1;
            int n = 0;
            for (int x = 0; x < Map.Width; x++)
                for (int y = 0; y < Map.Height; y++)
                    if (Map[x, y].ObjType == type) n++;
            return n;
        }

        private void RemoveAll(string id)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return;
            for (int x = 0; x < Map.Width; x++)
                for (int y = 0; y < Map.Height; y++)
                    if (Map[x, y].ObjType == type)
                    {
                        var open = Map[x, y].Clone();
                        open.ObjType = 0;
                        Map[x, y] = open;
                    }
        }

        internal static bool InArena(Entity e)
        {
            return e.X >= ArenaLeft && e.X <= ArenaRight && e.Y >= ArenaTop && e.Y <= ArenaBottom;
        }

        internal Enemy Find(string id)
        {
            return Enemies.Values.FirstOrDefault(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == id);
        }

        internal long DanceTicked = -1;
        private long passTicked = -1;
        private Enemy dance;

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Players.Count == 0) return;
            if (DanceTicked == time.tickCount) passTicked = time.tickCount;
            if (dance == null || dance.Owner != this) dance = Find("MV Main Control System");
            if (dance == null || passTicked >= time.tickCount - 1) return;
            try { dance.Tick(time); }
            catch (System.Exception ex) { log4net.LogManager.GetLogger(typeof(MoonlightVillage)).Error("MV Main Control System tick", ex); }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
