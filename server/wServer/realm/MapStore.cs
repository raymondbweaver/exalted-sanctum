using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using log4net;
using ExaltedSanctum.Protocol;
using wServer.realm.terrain;
using wServer.realm.worlds;
using db;

namespace wServer.realm
{
    public static class MapStore
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(MapStore));
        internal static readonly Regex ValidName =new Regex(@"^[A-Za-z0-9_-]{1,40}\z", RegexOptions.None, TimeSpan.FromSeconds(1));
        private static JmCatalog catalog;

        public static string Folder
        {
            get { return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, Program.Settings.GetValue("mapsFolder", "maps"))); }
        }

        public static string EditorFolder
        {
            get { return Path.GetFullPath(Path.Combine(Folder, Program.Settings.GetValue("editorMapsFolder", "editor"))); }
        }

        public static string[] Names()
        {
            return new[] { EditorFolder, Folder }.Where(Directory.Exists)
                .SelectMany(f => Directory.GetFiles(f, "*.jm")).Select(Path.GetFileNameWithoutExtension).Where(n => ValidName.IsMatch(n))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n).ToArray();
        }

        internal static JmCatalog Catalog(RealmManager manager)
        {
            if (catalog != null) return catalog;
            var data = manager.GameData;
            var built = new JmCatalog();
            foreach (var i in data.IdToTileType)
                built.AddGround(i.Key, data.Tiles[i.Value].NoWalk);
            foreach (var i in data.IdToObjectType)
            {
                ObjectDesc desc;
                if (data.ObjectDescs.TryGetValue(i.Value, out desc)) built.AddObject(i.Key, desc.Class, data.Items.ContainsKey(i.Value), desc.OccupySquare || desc.FullOccupy);
                else built.AddObject(i.Key, "", data.Items.ContainsKey(i.Value), false);
            }
            return catalog = built;
        }

        internal static string PathOf(string name)
        {
            string path = Path.Combine(EditorFolder, name + ".jm");
            if (!File.Exists(path)) path = Path.Combine(Folder, name + ".jm");
            return File.Exists(path) ? path : null;
        }

        public static byte[] Prepare(RealmManager manager, string name, out string error)
        {
            error = null;
            if (name == null || !ValidName.IsMatch(name))
            {
                error = "A map name has only letters, digits, - and _.";
                return null;
            }
            string path = PathOf(name);
            if (path == null)
            {
                error = "There is no map called " + name + ".";
                return null;
            }
            try
            {
                string json = File.ReadAllText(path);
                var issues = JmValidator.Check(JmMap.Parse(json), Catalog(manager));
                var fatal = issues.FirstOrDefault(i => i.IsError) ?? issues.FirstOrDefault(i => i.Message == JmValidator.NoSpawn);
                if (fatal != null)
                {
                    error = name + ": " + fatal;
                    return null;
                }
                return Json2Wmap.Convert(manager, json);
            }
            catch (JmFormatException e)
            {
                error = name + ": " + e.Message;
            }
            catch (Exception e)
            {
                log.Error("Could not load map " + name, e);
                error = name + " could not be loaded.";
            }
            return null;
        }

        public static World OpenTestWorld(RealmManager manager, byte[] wmap)
        {
            World world = new Test(wmap);
            try { return manager.AddWorld(world); }
            catch (Exception e)
            {
                log.Error("Could not open a test world", e);
                manager.Worlds.TryRemove(world.Id, out world);
                return null;
            }
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
