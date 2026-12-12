using System.IO;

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
            MapName = "maps\\editor\\live\\" + entry.Map + ".jm";
            Background = 0;
            Difficulty = 5;
        }

        public string FolderMap { get; private set; }
        public int Capacity { get; private set; }

        protected override void Init()
        {
            FromWorldMap(new MemoryStream(wmap));
        }
    }
}
// Last modified by raymond at 1:04 AM EST December 12th, 2026
