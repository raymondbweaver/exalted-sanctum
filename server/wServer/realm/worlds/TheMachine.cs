using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class TheMachine : World
    {
        public const string MAP = "wServer.realm.worlds.themachine.jm";

        internal const float CentreX = 32.5f, CentreY = 32.5f;

        internal enum Stage { Waiting, Breach, Servers1, Firewalls, Servers2, Disconnect, Servers3, Crash, Servers4, Crashing, Reboot, Done }

        internal Stage Fight = Stage.Waiting;

        internal string Group = "";
        internal readonly Queue<string> ForcedGroups = new Queue<string>();

        internal string Quarter = "";
        internal string ForcedQuarter;

        private ushort[,] floor;
        private ushort exposed, space, surgeServer;
        private readonly Dictionary<ushort, ushort> sameSurge = new Dictionary<ushort, ushort>();
        private ushort[] surgeBy;
        private int generation;

        public TheMachine()
        {
            Name = "The Machine";
            Background = 0;
            AllowTeleport = true;
            RescanOnMapChange = true;
            SetRemovalMS(60 * 1000);
            SetMusic("Mechanical_Ambivalence");
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            ReadFloor();
            Add("Null", CentreX, CentreY);
            foreach (var s in ServerSpots) Add(s.Key, s.Value.X, s.Value.Y);
            Add("Firewall North Spawner", 43.5f, 23.5f);
            Add("Firewall South Spawner", 21.5f, 41.5f);
            foreach (var r in Rifts) Add("Dimensional Rift", r.X, r.Y);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new TheMachine());
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal static readonly Dictionary<string, Position> ServerSpots = new Dictionary<string, Position>
        {
            { "USWest3", P(18.5f, 21.5f) }, { "USNorthWest", P(21.5f, 18.5f) }, { "USMidWest2", P(26.5f, 16.5f) }, { "EUNorth2", P(30.5f, 15.5f) },
            { "EUNorth", P(34.5f, 15.5f) }, { "EUWest2", P(38.5f, 16.5f) }, { "AsiaSouthEast", P(43.5f, 18.5f) }, { "USEast3", P(46.5f, 21.5f) },
            { "AsiaEast", P(48.5f, 26.5f) }, { "USEast2", P(49.5f, 30.5f) }, { "EUEast", P(49.5f, 34.5f) }, { "USEast", P(48.5f, 38.5f) },
            { "EUSouth", P(46.5f, 43.5f) }, { "USSouth", P(43.5f, 46.5f) }, { "USSouth2", P(38.5f, 48.5f) }, { "Australia", P(32.5f, 49.5f) },
            { "USSouth3", P(26.5f, 48.5f) }, { "USSouthWest", P(21.5f, 46.5f) }, { "EUSouthWest", P(18.5f, 43.5f) }, { "USWest", P(16.5f, 38.5f) },
            { "USWest2", P(15.5f, 34.5f) }, { "EUWest", P(15.5f, 30.5f) }, { "USMidWest", P(16.5f, 26.5f) }
        };

        internal static readonly Position[] Rifts = { P(32.5f, 19.5f), P(19.5f, 32.5f), P(32.5f, 45.5f), P(45.5f, 32.5f) };

        private static Position P(float x, float y)
        {
            return new Position { X = x, Y = y };
        }

        private const int Lo = 15, Hi = 49, InX0 = 21, InX1 = 43, InY0 = 23, InY1 = 41;

        private static readonly string[] Surge =
        {
            "...................................",
            "............AA........A............",
            ".......AAAAAwAAuzBADAwAAAAAA.......",
            ".....ASAAyACAyAADAABvBDABBAASA.....",
            "....AAAAzAABACwAAAAAACAuyxAAAAx....",
            "...zAAxAAAuAxAAAqloAAAAADADABAAB...",
            "...SAwDuzAvAAAqpmqpsqAAAABAwyDAS...",
            "..AAvAADCxAAsqqltqqmqtqAAxAvAAAAA..",
            "..AAyBwxAAwqtqqqltqrqslqAAACABCAA..",
            "..AAAzAAAAqqqtqkostqokqmqAAADAAxA..",
            ".AAAAxyAAsqpsqqnrpmqlnqoqqAABDyvAA.",
            ".SAzCAAAqqlnkmkqqeqkqptmptqAuzCAAS.",
            ".AwyAAAnqqqqkqpqgggqqqoqnkqqAuzDAA.",
            ".AAAABAqqproqqqgegdjrqkqtmqnAAABAA.",
            "AxuAAvqqqpnqqmghiagbgqqqqkqqqAxAxAA",
            "SwACAAqqqlmqqjfafcggggqqqqnqnAuCAAS",
            "zADAAnslqqkqgadacgacbdglqqtqqkBADBu",
            "AAvBAqpqnqngjhaggSchgjggsprnqqlAAwC",
            "......rqqtkqgfbdgcgejbgllrmqkmADCAA",
            "......qqlmsqqghfagefgjpqqqqkqAAAAAS",
            "......qqtqqpqlgehbgdiqqolsqqqAAAwvz",
            "......AqqsqqoqmgbabgqqqnrkqqAADBzy.",
            "......AqqnkrkqqqgegqqpmqqqnqAAAyAA.",
            "......AAqqqtqsnrqgqqrltkqqqAADAAuS.",
            "......xAAqqqklqqqpqonqpqsqAAAAwAAA.",
            "......AAzAqrloqqoqlsrkqoqAwvBAzyA..",
            "......wAAyAqqkqnmknpqqnqAAyzwAAxB..",
            ".........BAAqqqlktmqsqqAAAABCuAAA..",
            "..........AwAArosqlqqAADADAAAAAS...",
            "...........AADAAlqtAAzuAxAAvDAA....",
            ".............AxAAAAAAxBvACAxAA.....",
            "...............BADAAADwAAAABSA.....",
            ".................AADCAzAAAuA.......",
            ".................AAuAAASA..........",
            ".................SABA.............."
        };

        private const string SurgeLetters = "abcdefghijklmnopqrstuvwxyzABCD";

        private void ReadFloor()
        {
            var tiles = Manager.GameData.IdToTileType;
            exposed = tiles["Exposed Code"];
            space = tiles["Space"];
            surgeServer = tiles["Machine Surge Server Tile"];
            surgeBy = new ushort[SurgeLetters.Length];
            var shades = new[] { "Bright", "Mid", "Dim" };
            for (int s = 0; s < 3; s++)
                for (int n = 1; n <= 10; n++)
                {
                    surgeBy[s * 10 + n - 1] = tiles["Machine Surge " + shades[s] + " " + n];
                    sameSurge[tiles["Machine " + shades[s] + " " + n]] = surgeBy[s * 10 + n - 1];
                }
            sameSurge[tiles["Machine Server Tile"]] = surgeServer;
            floor = new ushort[Map.Width, Map.Height];
            for (int x = Lo; x <= Hi; x++)
                for (int y = Lo; y <= Hi; y++)
                    floor[x, y] = sameSurge.ContainsKey(Map[x, y].TileId) ? Map[x, y].TileId : (ushort)0;
        }

        private bool IsFloor(int x, int y)
        {
            return x >= Lo && x <= Hi && y >= Lo && y <= Hi && floor[x, y] != 0;
        }

        private ushort SurgeOf(int x, int y)
        {
            char c = Surge[y - Lo][x - Lo];
            if (c == 'S') return surgeServer;
            int i = SurgeLetters.IndexOf(c);
            ushort same;
            return i >= 0 ? surgeBy[i] : sameSurge.TryGetValue(floor[x, y], out same) ? same : floor[x, y];
        }

        private void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

        private IEnumerable<IntPoint> Floor(Func<int, int, bool> where)
        {
            for (int x = Lo; x <= Hi; x++)
                for (int y = Lo; y <= Hi; y++)
                    if (IsFloor(x, y) && where(x, y)) yield return new IntPoint(x, y);
        }

        private static bool Inner(int x, int y)
        {
            return x >= InX0 && x <= InX1 && y >= InY0 && y <= InY1;
        }

        internal bool ExposedOn { get; private set; }

        internal void Exposed(bool on)
        {
            ExposedOn = on;
            foreach (var t in Floor((x, y) => !Inner(x, y))) SetGround(t.X, t.Y, on ? exposed : floor[t.X, t.Y]);
        }

        private IEnumerable<IntPoint> QuarterTiles(string quarter, bool inner)
        {
            bool north = quarter[0] == 'N', west = quarter[1] == 'W';
            return Floor((x, y) => (north ? y <= 32 : y >= 32) && (west ? x <= 32 : x >= 32) && (!inner || Inner(x, y)));
        }

        internal static readonly string[] Quarters = { "NE", "NW", "SE", "SW" };

        internal void Disconnect(bool inner)
        {
            string q = ForcedQuarter ?? Quarters[wServer.logic.behaviors.Interregnum.Rand.Next(4)];
            var tiles = QuarterTiles(q, inner).ToList();
            int gen = generation;
            Quarter = q;
            Action<int, Func<IntPoint, ushort>> at = (ms, to) => Timers.Add(new WorldTimer(ms, (w, t) =>
            {
                if (gen != generation) return;
                foreach (var p in tiles) SetGround(p.X, p.Y, to(p));
            }));
            foreach (var p in tiles) SetGround(p.X, p.Y, SurgeOf(p.X, p.Y));
            at(600, p => floor[p.X, p.Y]);
            at(1200, p => SurgeOf(p.X, p.Y));
            at(1800, p => floor[p.X, p.Y]);
            at(2400, p => space);
            at(4000, p => floor[p.X, p.Y]);
            Timers.Add(new WorldTimer(4000, (w, t) => { if (gen == generation) Quarter = ""; }));
        }

        internal void FloorBack()
        {
            generation++;
            Quarter = "";
            ExposedOn = false;
            foreach (var t in Floor((x, y) => true)) SetGround(t.X, t.Y, floor[t.X, t.Y]);
        }

        internal void RebootFlash()
        {
            int gen = generation;
            var tiles = Floor((x, y) => true).ToList();
            Action<int, bool> at = (ms, on) => Timers.Add(new WorldTimer(ms, (w, t) =>
            {
                if (gen != generation) return;
                foreach (var p in tiles) SetGround(p.X, p.Y, on ? SurgeOf(p.X, p.Y) : floor[p.X, p.Y]);
            }));
            foreach (var p in tiles) SetGround(p.X, p.Y, SurgeOf(p.X, p.Y));
            at(200, false);
            at(400, true);
            at(600, false);
            at(800, true);
            at(2800, false);
        }

        internal string FloorCounts()
        {
            int exp = 0, sp = 0, surge = 0;
            foreach (var t in Floor((x, y) => true))
            {
                ushort g = Map[t.X, t.Y].TileId;
                if (g == exposed) exp++;
                else if (g == space) sp++;
                else if (g != floor[t.X, t.Y]) surge++;
            }
            return "exposed=" + exp + " space=" + sp + " surge=" + surge;
        }

        public override void TileEvent(Player player, WmapTile tile)
        {
            if (tile.TileId != space || Fight == Stage.Waiting || player.connecting_Paused == 1) return;
            int x = (int)player.X, y = (int)player.Y;
            if (!IsFloor(x, y)) return;
            player.connecting_Paused = 1;
            player.Client.Save();
            player.Client.Reconnect(new ReconnectPacket
            {
                Host = "", Port = Program.Port, GameId = NEXUS_ID, Name = "Nexus", Key = Empty<byte>.Array
            });
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
