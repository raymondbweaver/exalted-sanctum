using System;
using System.Collections.Generic;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class SulfurousWetlands : DungeonWorld
    {
        private readonly int mapSeed;

        public SulfurousWetlands() : this(Guid.NewGuid().GetHashCode())
        {
        }

        internal SulfurousWetlands(int mapSeed)
        {
            this.mapSeed = mapSeed;
            Name = "Sulfurous Wetlands";
            Background = 0;
            Difficulty = 6;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        internal SulfurousWetlandsMapGenerator.Summary Layout { get; private set; }
        internal int Seed { get { return mapSeed; } }

        protected override void Init()
        {
            SulfurousWetlandsMapGenerator.Summary summary;
            var map = SulfurousWetlandsMapGenerator.Generate(mapSeed, out summary);
            Layout = summary;
            FromGenerated(map);
            foreach (var t in summary.Things)
            {
                Entity e = Add(t.Name, t.X, t.Y);
                if (t.Name == SulfurousWetlandsMapGenerator.Boss) boss = e;
                if (t.Name == SulfurousWetlandsMapGenerator.TreasureBoss) ent = e;
                if (t.Name == SulfurousWetlandsMapGenerator.GoldFruit) fruit = e;
            }
            ent?.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
        }

        internal const double BossPortalNorth = 5, EntPortalNorth = 3;
        internal const int PointerAfterMs = 1200, WakeAfterMs = 3900;
        internal const string WakeLine = "...!";

        private Entity boss, ent, fruit, pointer;
        private int checkMs, pointerMs = -1, wakeMs = -1;

        internal bool BossDead { get; private set; }
        internal bool FruitDead { get; private set; }
        internal bool EntAwake { get; private set; }
        internal bool EntDead { get; private set; }
        internal int Portals { get; private set; }
        internal Entity Boss { get { return boss; } }
        internal Entity Ent { get { return ent; } }
        internal Entity Fruit { get { return fruit; } }
        internal Entity DeadFruit { get; private set; }
        internal bool PointerUp { get { return pointer != null && pointer.Owner == this; } }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (Layout == null) return;
            if (pointerMs > 0 && (pointerMs -= time.thisTickTimes) <= 0 && !FruitDead && fruit != null)
            {
                pointer = Add("SulfW GoldFruit Pointer", fruit.X, fruit.Y);
                SeenEverywhere.Add(pointer);
            }
            if (wakeMs > 0 && (wakeMs -= time.thisTickTimes) <= 0) Wake();
            checkMs -= time.thisTickTimes;
            if (checkMs > 0) return;
            checkMs = 200;
            if (!BossDead && boss != null && boss.Owner != this)
            {
                BossDead = true;
                Add("Realm Portal", boss.X, boss.Y - BossPortalNorth);
                Portals++;
                pointerMs = PointerAfterMs;
            }
            if (!FruitDead && fruit != null && fruit.Owner != this)
            {
                FruitDead = true;
                DeadFruit = Add("SulfWGoldFruitDead", fruit.X, fruit.Y);
                if (PointerUp) LeaveWorld(pointer);
                wakeMs = WakeAfterMs;
            }
            if (!EntDead && ent != null && ent.Owner != this)
            {
                EntDead = true;
                Add("Realm Portal", ent.X, ent.Y - EntPortalNorth);
                Portals++;
            }
        }

        internal void Wake()
        {
            if (EntAwake || ent == null || ent.Owner != this) return;
            EntAwake = true;
            ent.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (ent.ObjectDesc.DisplayId ?? ent.ObjectDesc.ObjectId),
                ObjectId = ent.Id, Stars = -1, BubbleTime = 10, Recipient = "", Text = WakeLine, CleanText = ""
            }, null);
        }

        internal int[] AcidNearSpawn()
        {
            ushort acid = Manager.GameData.IdToTileType[SulfurousWetlandsMapGenerator.Shallow];
            int sx = (int)Layout.SpawnX, sy = (int)Layout.SpawnY;
            for (int r = 1; r < 80; r++)
                for (int dy = -r; dy <= r; dy++)
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        int x = sx + dx, y = sy + dy;
                        if (x < 0 || y < 0 || x >= Map.Width || y >= Map.Height) continue;
                        var t = Map[x, y];
                        if (t.TileId == acid && t.ObjType == 0) return new[] { x, y };
                    }
            return null;
        }

        internal new SortedDictionary<string, int> Alive()
        {
            var alive = new SortedDictionary<string, int>();
            foreach (var e in Enemies.Values)
            {
                if (e.ObjectDesc == null) continue;
                string id = e.ObjectDesc.ObjectId;
                int n;
                alive.TryGetValue(id, out n);
                alive[id] = n + 1;
            }
            return alive;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
