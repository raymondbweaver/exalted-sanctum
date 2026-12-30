using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.realm
{
    public abstract partial class World
    {
        public int GetNextEntityId()
        {
            return Interlocked.Increment(ref entityInc);
        }

        private static readonly HashSet<string> seenEverywhereIds = new HashSet<string> { "Limon Element 1", "Limon Element 2", "Limon Element 3", "Limon Element 4" };
        private readonly List<Entity> seenEverywhere = new List<Entity>();
        public List<Entity> SeenEverywhere { get { return seenEverywhere; } }

        private const float FarThinkReach = 80;
        private static readonly HashSet<string> farThinkerIds = new HashSet<string>
        {
            "Towering Perfection", "Tower Top", "Tower Bottom", "Tower Red Cube", "Tower Yellow Cube", "Tower Green Cube", "Tower Blue Cube", "Tower Pattern",
            "AI Alien UFO", "AI Alien UFO Laser Spawner", "AI Alien UFO Bomb"
        };
        internal readonly List<logic.plugins.PluginFight> Fights = new List<logic.plugins.PluginFight>();
        private readonly ConcurrentDictionary<int, Entity> farThinkers = new ConcurrentDictionary<int, Entity>();

        private bool PlayerWithinFarReach(Entity e)
        {
            foreach (var p in Players)
            {
                float dx = p.Value.X - e.X, dy = p.Value.Y - e.Y;
                if (dx * dx + dy * dy < FarThinkReach * FarThinkReach) return true;
            }
            return false;
        }

        internal virtual bool SeenPastFloorFill(Entity entity) { return false; }

        public virtual int EnterWorld(Entity entity)
        {
            entity.BornTurn = EntityTurn;
            if (entity is Player)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                if (Players.TryAdd(entity.Id, entity as Player)) Interlocked.Increment(ref playerCount);
                PlayersVersion++;
                PlayersCollision.Insert(entity);
                SpawnEntity(entity);
                if (entity.Owner.Petless)
                    (entity as Player).Client.SendPacket(new TypedNotificationPacket { Type = NoticeType.Error, Text = "Pets are not allowed in the current map." });
                log.InfoFormat("Entered: {0} ({1} players here)", (entity as Player).Client.Describe(), Players.Count);
            }
            else if (entity is Pet)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                Pets.TryAdd(entity.Id, entity);
                PetsCollision.Insert(entity);
            }
            else if (entity is Enemy)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                if (Enemies.TryAdd(entity.Id, entity as Enemy) && Oryx.IsHeroOfOryx(entity.ObjectDesc)) Interlocked.Increment(ref heroesOfOryx);
                EnemiesCollision.Insert(entity);
                BlockSight(entity, 1);
                if (farThinkerIds.Contains(entity.ObjectDesc.ObjectId)) farThinkers.TryAdd(entity.Id, entity);
                if (entity.ObjectDesc.Quest)
                    Quests.TryAdd(entity.Id, entity as Enemy);
                if (entity.ObjectDesc.HealthBarBoss)
                    BarBosses.TryAdd(entity.Id, entity as Enemy);
                if (seenEverywhereIds.Contains(entity.ObjectDesc.ObjectId)) seenEverywhere.Add(entity);
                else if (entity.ObjectDesc.Encounter && EventBossesOnMinimap)
                {
                    seenEverywhere.Add(entity);
                    log.InfoFormat("Event boss {0} ({1}) at {2},{3} is sent from anywhere", entity.ObjectDesc.ObjectId, entity.Id, (int)entity.X, (int)entity.Y);
                }
            }
            else if (entity is Projectile)
            {
                entity.Init(this);
                var prj = entity as Projectile;
                Projectiles[ShotKey(prj.ProjectileOwner.Self.Id, prj.ProjectileId)] = prj;
            }
            else if (entity is StaticObject)
            {
                entity.Id = GetNextEntityId();
                entity.Init(this);
                StaticObjects.TryAdd(entity.Id, entity as StaticObject);
                if (entity is Container && ((StaticObject)entity).Dying) AgingBags.TryAdd(entity.Id, (StaticObject)entity);
                if (entity is TeleportBeacon && Beacons.TryAdd(entity.Id, entity as TeleportBeacon)) beaconArray = Beacons.Values.ToArray();
                Blockers.Add(entity);
                BlockSight(entity, 1);
                if (OnPlayerSide(entity))
                {
                    PlayersCollision.Insert(entity);
                    PlayerSideStatics.TryAdd(entity.Id, (StaticObject)entity);
                }
                else
                    EnemiesCollision.Insert(entity);
            }
            RevealTreasure(entity);
            return entity.Id;
        }

        private void BlockSight(Entity entity, int add)
        {
            if (entity.ObjectDesc == null || !entity.ObjectDesc.BlocksSight) return;
            int key = (int)entity.X << 16 | (ushort)(int)entity.Y;
            int n = SightBlockers.AddOrUpdate(key, add, (k, v) => v + add);
            if (n <= 0) SightBlockers.TryRemove(key, out n);
        }

        public virtual void LeaveWorld(Entity entity)
        {
            if (entity == null) return;
            (entity as Enemy)?.FireBeforeLeaving();
            (entity as Enemy)?.Fight?.Left();
            seenEverywhere.Remove(entity);
            Entity farGone;
            if (entity is Enemy) farThinkers.TryRemove(entity.Id, out farGone);
            HideTreasure(entity);

            if (entity is Player)
            {
                Player dummy;
                PlayersVersion++;
                if (Players.TryRemove(entity.Id, out dummy))
                {
                    Interlocked.Decrement(ref playerCount);
                    log.InfoFormat("Left: {0} ({1} players left); walk: {2}", dummy.Client?.Describe() ?? dummy.Name, Players.Count, dummy.WalkSummary);
                }
                PlayersCollision.Remove(entity);
            }
            else if (entity is Pet)
            {
                Entity dummy;
                Pets.TryRemove(entity.Id, out dummy);
                PetsCollision.Remove(entity);
            }
            else if (entity is Enemy)
            {
                Enemy dummy;
                if (Enemies.TryRemove(entity.Id, out dummy))
                {
                    BlockSight(entity, -1);
                    if (Oryx.IsHeroOfOryx(entity.ObjectDesc)) Interlocked.Decrement(ref heroesOfOryx);
                }
                EnemiesCollision.Remove(entity);
                if (entity.ObjectDesc.Quest)
                    Quests.TryRemove(entity.Id, out dummy);
                if (entity.ObjectDesc.HealthBarBoss)
                    BarBosses.TryRemove(entity.Id, out dummy);
            }
            else if (entity is Projectile)
            {
                var p = entity as Projectile;
                Projectiles.TryRemove(ShotKey(p.ProjectileOwner.Self.Id, p.ProjectileId), out p);
            }
            else if (entity is StaticObject)
            {
                StaticObject dummy;
                AgingBags.TryRemove(entity.Id, out dummy);
                if (StaticObjects.TryRemove(entity.Id, out dummy))
                {
                    Blockers.Remove(entity);
                    BlockSight(entity, -1);
                }
                TeleportBeacon beacon;
                if (Beacons.TryRemove(entity.Id, out beacon)) beaconArray = Beacons.Values.ToArray();
                if (OnPlayerSide(entity))
                {
                    PlayersCollision.Remove(entity);
                    PlayerSideStatics.TryRemove(entity.Id, out dummy);
                }
                else
                    EnemiesCollision.Remove(entity);
            }
            entity.Owner = null;
            entity.Dispose();
        }

        public Entity GetEntity(int id)
        {
            Player ret1;
            if (Players.TryGetValue(id, out ret1)) return ret1;
            Enemy ret2;
            if (Enemies.TryGetValue(id, out ret2)) return ret2;
            StaticObject ret3;
            if (StaticObjects.TryGetValue(id, out ret3)) return ret3;
            return null;
        }

        public virtual void SpawnEntity(Entity entity)
        {
            IntPoint tile = GetRandomTile(TileRegion.Spawn);
            entity.Move(tile.X + 0.5f, tile.Y + 0.5f);
        }

        public virtual void RemoveEntity(Entity entity)
        {
            entity.Move(-1, -1);
        }

        public Player GetUniqueNamedPlayer(string name)
        {
            foreach (var i in Players)
            {
                if (i.Value.NameChosen && i.Value.Name.Equals(name, StringComparison.InvariantCultureIgnoreCase))
                    return i.Value;
            }
            return null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
