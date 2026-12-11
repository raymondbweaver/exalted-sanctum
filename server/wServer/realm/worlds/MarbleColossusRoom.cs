using System;
using System.Collections.Generic;
using System.IO;
using ExaltedSanctum.Protocol;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.worlds
{
    public class MarbleColossusRoom : World
    {
        public const float DefenderX = 175.5f, DefenderY = 167.5f, ColossusX = 200.5f, ColossusY = 167.5f;
        public const float DefenderSpawnX = 162.5f, DefenderSpawnY = 167.5f, ColossusSpawnX = 187.5f, ColossusSpawnY = 167.5f;
        private const int X0 = 157, Y0 = 150;

        private static readonly string[] Rows =
        {
            "                                                              ",
            "                               #########################      ",
            "                              ##.......................##     ",
            "                             ##.........................##    ",
            "                            ##..........................,##   ",
            "                           ##..................,........,.##  ",
            "                           #..............,................#  ",
            "                           #...............................#  ",
            " ###################       #......,.............,..........#  ",
            " #1222222222222222.#       #.......*...............*.......#  ",
            " #4................#       #...............................#  ",
            " #4.....,..........#       #...............................#  ",
            " #4..,.............#       #...............................#  ",
            "##4...,............#########...............................#  ",
            "##4................|========...............................#  ",
            "##4................|========...............................#  ",
            "##4...,............|========...............................#  ",
            "##4......,.........|========...,...........................#  ",
            "##4..,.............|========............,.................,#  ",
            "##4................|========.,..............,........,.....#  ",
            "##4................|========.......,......,.............,..#  ",
            "##4................#########...,..,........................#  ",
            " #4...........,....#       #...............................#  ",
            " #4................#       #..............................,#  ",
            " #4................#       #...............,.............,.#  ",
            " #7888888888888888.#       #.......*.......,.......*......,#  ",
            " ###################       #....,........................,.#  ",
            "                           #...............................#  ",
            "                           #..............,................#  ",
            "                           ##.,..................,.....,..##  ",
            "                            ##...........................##   ",
            "                             ##.........................##    ",
            "                              ##..........,............##     ",
            "                               #########################      ",
            "                                                              ",
        };

        private static readonly Dictionary<char, string> Grounds = new Dictionary<char, string>
        {
            { '.', "LH Main Tile" }, { ',', "LH Main Tile Bloody" }, { '*', "LH Gem Tile" }, { '=', "LH Hall Tile" }, { '|', "LH Hall Tile" },
            { '1', "LH Main Tile UL" }, { '2', "LH Main Tile U" }, { '4', "LH Main Tile L" }, { '7', "LH Main Tile BL" }, { '8', "LH Main Tile B" },
        };

        private readonly bool withDefender;
        private readonly List<Entity> door = new List<Entity>();
        internal Entity Defender { get; private set; }
        internal Entity Colossus { get; private set; }

        public MarbleColossusRoom() : this(true) { }

        internal MarbleColossusRoom(bool withDefender)
        {
            this.withDefender = withDefender;
            Name = "Lost Halls";
            SetMusic("Lost_Halls");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        protected override void Init()
        {
            var data = Manager.GameData;
            Func<string, string> ground = id => data.IdToTileType.ContainsKey(id) ? id : "Castle Stone Floor Tile";
            string wall = data.IdToObjectType.ContainsKey("LH Main Wall") ? "LH Main Wall" : "Grey Wall";
            var map = new JmMap(224, 192);
            for (int r = 0; r < Rows.Length; r++)
                for (int c = 0; c < Rows[r].Length; c++)
                {
                    char ch = Rows[r][c];
                    int i = map.Index(X0 + c, Y0 + r);
                    string g;
                    if (ch == '#') { map.Ground[i] = ground("LH Main Tile"); map.Object[i] = wall; }
                    else if (Grounds.TryGetValue(ch, out g)) map.Ground[i] = ground(g);
                }
            if (withDefender) map.Region[map.Index((int) DefenderSpawnX, (int) DefenderSpawnY)] = "Spawn";
            else map.Region[map.Index((int) ColossusSpawnX, (int) ColossusSpawnY)] = "Spawn";
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));

            if (withDefender)
            {
                for (int y = 159; y <= 175; y++) Add("LH Marble Defender S", DefenderX, y + 0.5f);
                Add("LH Marble Defender S", 159.5f, 159.5f);
                Add("LH Marble Defender S", 159.5f, 175.5f);
                Defender = Add("LH Marble Defender", DefenderX, DefenderY);
                for (int y = 164; y <= 170; y++) door.Add(Add(wall, 176.5f, y + 0.5f));
            }
            Colossus = Add("LH Marble Colossus", ColossusX, ColossusY);
        }

        private Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal void DefenderDied()
        {
            foreach (var e in door) if (e.Owner == this) LeaveWorld(e);
            door.Clear();
        }

        internal static readonly int[][] Seal = Array.ConvertAll(LostHallsMapGenerator.SealLayers, c => new[] { 158 + c[0], 151 + c[1], c[2], c[3] });
        internal readonly HashSet<Entity> SealWalls = new HashSet<Entity>();

        internal override bool SeenPastFloorFill(Entity entity) { return SealWalls.Contains(entity); }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new MarbleColossusRoom());
        }
    }
}
#endif
// Last modified by raymond at 7:11 PM EST December 10th, 2026
