using db;
using System;
using System.Collections.Generic;
using System.IO;
using wServer.networking;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm.worlds
{
    public class HeroicUndeadLair : World
    {
        private readonly int mapSeed;

        public HeroicUndeadLair() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal HeroicUndeadLair(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Heroic Undead Lair";
            SetMusic("Mortuus");
            Background = 0;
            AllowTeleport = true;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
        }

        internal HeroicUndeadLairMapGenerator.Summary Layout { get; private set; }

        protected override void Init()
        {
            HeroicUndeadLairMapGenerator.Summary summary;
            var map = HeroicUndeadLairMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, map.ToJson())));
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new HeroicUndeadLair());
        }

        private static readonly Dictionary<string, double> Damage = new Dictionary<string, double>
        {
            { "Lair Big Black Slime", 1.3 }, { "Lair Big Brown Slime", 1.3 }, { "Lair Medium Black Slime", 1.3 }, { "Lair Little Black Slime", 1.3 },
            { "Lair Little Brown Slime", 1.3 }, { "Lair Blue Spectre", 1.3 }, { "Lair Grey Spectre", 1.3 }, { "Lair White Spectre", 1.3 },
            { "Lair Ghost Bat", 1.3 }, { "Lair Skeleton", 1.3 }, { "Lair Vampire", 1.3 }, { "Lair Vampire King", 1.3 }, { "UDL Living Skeleton", 1.3 },
            { "Lair Brown Bat", 1.6 }, { "Lair Construct Giant", 1.6 }, { "Lair Construct Titan", 1.6 }, { "Lair Mummy", 1.6 },
            { "Lair Mummy King", 1.6 }, { "Lair Mummy Pharaoh", 1.6 }, { "Lair Reaper", 1.6 }, { "Lair Skeleton King", 1.6 },
            { "Lair Skeleton Mage", 1.6 }, { "Lair Skeleton Swordsman", 1.6 }, { "Lair Skeleton Veteran", 1.6 },
            { "Lair Ghost Archer", 2 }, { "Lair Ghost Knight", 2 }, { "Lair Ghost Mage", 2 }, { "Lair Ghost Paladin", 2 }, { "Lair Ghost Rogue", 2 },
            { "Lair Ghost Warrior", 2 }, { "Ghost Mage of Septavius", 2 }, { "Ghost Rogue of Septavius", 2 }, { "Ghost Warrior of Septavius", 2 },
        };

        public override int EnterWorld(Entity entity)
        {
            var enemy = entity as Enemy;
            double mult;
            if (enemy != null && Damage.TryGetValue(enemy.ObjectDesc.ObjectId, out mult))
            {
                int health = mult.CompareTo(2.0) == 0 ? 3 : 2;
                enemy.TakeDungeonModifiers(this);
                enemy.MaxHP = enemy.BaseMaxHP * health;
                enemy.HP = enemy.MaxHP;
                enemy.ShotDamageMult = mult;
            }
            return base.EnterWorld(entity);
        }

        private bool closing, opened;
        private readonly Dictionary<int, List<Entity>> doorWalls = new Dictionary<int, List<Entity>>();
        private readonly Dictionary<long, ushort> openGround = new Dictionary<long, ushort>();
        private readonly HashSet<Entity> doorWallSet = new HashSet<Entity>();

        internal override bool SeenPastFloorFill(Entity entity) { return doorWallSet.Contains(entity); }

        internal void CloseArena()
        {
            if (closing || Layout == null) return;
            closing = true;
            int[][] steps = { new[] { -2, 2 }, new[] { -1, 1 }, new[] { 0 } };
            for (int i = 0; i < steps.Length; i++)
            {
                int[] columns = steps[i];
                bool last = i == steps.Length - 1;
                Timers.Add(new WorldTimer(8000 + 3000 * i, (w, t) =>
                {
                    if (opened) return;
                    foreach (int c in columns) ShutColumn(c);
                    if (!last) return;
                    Entity teleporter = Entity.Resolve(Manager, "HUDL Boss Teleporter");
                    teleporter.Move(Layout.VestibuleX + 0.5f, Layout.VestibuleY + 0.5f);
                    EnterWorld(teleporter);
                }));
            }
        }

        internal void OpenArena()
        {
            if (!closing || opened) return;
            opened = true;
            OpenColumn(0);
            Timers.Add(new WorldTimer(3000, (w, t) => { OpenColumn(-1); OpenColumn(1); }));
            Timers.Add(new WorldTimer(6000, (w, t) => { OpenColumn(-2); OpenColumn(2); }));
        }

        private void ShutColumn(int column)
        {
            var walls = new List<Entity>();
            foreach (int[] t in Layout.Closers)
            {
                if (t[0] - Layout.BossX != column) continue;
                Entity wall = Entity.Resolve(Manager, "HUDL Normal Wall");
                wall.Move(t[0] + 0.5f, t[1] + 0.5f);
                EnterWorld(wall);
                walls.Add(wall);
                doorWallSet.Add(wall);
            }
            doorWalls[column] = walls;
            foreach (int[] t in Layout.Mouth)
            {
                if (t[0] - Layout.BossX != column) continue;
                openGround[Key(t[0], t[1])] = Map[t[0], t[1]].TileId;
                SetGround(t[0], t[1], t[1] - Layout.BossY == 13 ? "HUDL Nowalk T" : "SpecPen Black NoWalk");
            }
        }

        private void OpenColumn(int column)
        {
            List<Entity> walls;
            if (!doorWalls.TryGetValue(column, out walls)) return;
            doorWalls.Remove(column);
            foreach (Entity wall in walls)
            {
                doorWallSet.Remove(wall);
                if (wall.Owner == this) LeaveWorld(wall);
            }
            foreach (int[] t in Layout.Mouth)
            {
                ushort was;
                if (t[0] - Layout.BossX == column && openGround.TryGetValue(Key(t[0], t[1]), out was))
                    SetGround(t[0], t[1], was);
            }
        }

        private static long Key(int x, int y) { return ((long)x << 32) | (uint)y; }

        private void SetGround(int x, int y, string ground)
        {
            SetGround(x, y, Manager.GameData.IdToTileType[ground]);
        }

        private void SetGround(int x, int y, ushort type)
        {
            var tile = Map[x, y].Clone();
            tile.TileId = type;
            Map[x, y] = tile;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
