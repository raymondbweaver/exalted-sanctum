using System;
using System.Collections.Generic;
using System.IO;
using wServer.realm.terrain;

namespace wServer.realm
{
    public abstract partial class World
    {
        protected void FromWorldMap(Stream dat)
        {
            var loadWatch = System.Diagnostics.Stopwatch.StartNew();
            if (dat == null) throw new InvalidOperationException(string.Format("{0}: map {1} not found (not embedded or misnamed)", Name, MapName ?? GetType().Name));
            Map = new Wmap(Manager.GameData);
            entityInc = 0;
            try { entityInc += Map.Load(dat, 0); }
            catch (KeyNotFoundException e) { throw new InvalidOperationException(string.Format("{0}: map {1}: {2}", Name, MapName ?? GetType().Name, e.Message), e); }

            int w = Map.Width, h = Map.Height;
            EnemiesCollision = new CollisionMap<Entity>(0, w, h);
            PlayersCollision = new CollisionMap<Entity>(1, w, h);
            PetsCollision = new CollisionMap<Entity>(1, w, h);

            Projectiles.Clear();
            StaticObjects.Clear();
            PlayerSideStatics.Clear();
            Blockers.Clear();
            Enemies.Clear();
            heroesOfOryx = 0;
            Players.Clear();
            PlayersVersion++;
            playerCount = 0;
            Pets.Clear();
            foreach (Entity i in Map.InstantiateEntities(Manager))
            {
                EnterWorld(i);
            }
            CheckDisposable();
            log.InfoFormat("World {0}({1}) {2} map '{3}' loaded: {4}x{5}, {6} enemies, {7} objects, {8} ms",
                Id, Name, GetType().Name, MapName ?? "?", w, h, Enemies.Count, StaticObjects.Count, loadWatch.ElapsedMilliseconds);
        }

        protected void LoadMap(string embeddedResource, MapType type)
        {
            if (embeddedResource == null) return;
            if (MapName == null) MapName = embeddedResource.Replace("wServer.realm.worlds.", "");
            if (TakesPromotedMap && !FolderWorlds.CanBeReplaced(Name)) log.Warn(Name + " loads an embedded map but is not in FolderWorlds' list of replaceable worlds");
            if (LoadPromoted()) return;
            var stream = typeof(RealmManager).Assembly.GetManifestResourceStream(embeddedResource);
            if (stream == null) throw new InvalidOperationException(string.Format("{0}: map resource {1} not found in the wServer assembly (not embedded or misnamed)", Name, embeddedResource));

            switch (type)
            {
                case MapType.Wmap:
                    FromWorldMap(stream);
                    break;
                case MapType.Json:
                    FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, new StreamReader(stream).ReadToEnd())));
                    break;
                default:
                    throw new ArgumentException("Invalid MapType");
            }
        }
        protected virtual bool LoadPromoted()
        {
            if (!TakesPromotedMap || Manager == null) return false;
            var promoted = FolderWorlds.Replacing(Manager, Name);
            if (promoted == null) return false;
            try
            {
                FromWorldMap(new MemoryStream(promoted.Wmap));
                MapName = "maps\\editor\\live\\" + promoted.Map + ".jm";
                return true;
            }
            catch (Exception e)
            {
                log.Error(Name + ": the promoted map " + promoted.Map + " did not load, the built-in map stands in", e);
                return false;
            }
        }

        protected void LoadMap(string json)
        {
            if (MapName == null) MapName = "(json text)";
            FromWorldMap(new MemoryStream(Json2Wmap.Convert(Manager, json)));
        }
        public enum MapType
        {
            Wmap,
            Json
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
