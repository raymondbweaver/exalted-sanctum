using System.IO;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class FolderDungeon : World
    {
        private readonly byte[] wmap;

        public FolderDungeon(FolderWorlds.Live entry)
        {
            wmap = entry.Wmap;
            FolderMap = entry.Map;
            Capacity = entry.Reg.Capacity;
            Name = entry.Reg.World;
            MapName = entry.Plugin ? "plugins: " + entry.Map : "maps\\editor\\live\\" + entry.Map + ".jm";
            Background = 0;
            Difficulty = 5;
        }

        public string FolderMap { get; private set; }
        public int Capacity { get; private set; }

        internal virtual string EntryRefusal(Player player) { return null; }

        protected override void Init()
        {
            FromWorldMap(new MemoryStream(wmap));
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
