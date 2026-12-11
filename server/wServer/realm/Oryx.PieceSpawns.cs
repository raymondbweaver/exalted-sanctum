using System.Collections.Generic;
using wServer.realm.commands;
using wServer.realm.entities;
using wServer.realm.terrain;
using wServer.realm.worlds;

namespace wServer.realm
{
    internal partial class Oryx
    {
        public List<string> PieceSpawns()
        {
            int placed = 0, inside = 0, onFloor = 0, early = 0;
            var heroCells = RealmSetpieces.HeroNoSpawnCells(world);
            var where = new List<string>();
            foreach (var kv in world.Enemies)
            {
                Enemy e = kv.Value;
                if (!placedIds.Contains(e.Id)) continue;
                placed++;
                int x = (int)e.SpawnPoint.X, y = (int)e.SpawnPoint.Y;
                if (x < 0 || y < 0 || x >= world.Map.Width || y >= world.Map.Height) continue;
                bool masked = RealmSetpieces.NoSpawn(world, x, y), floor = world.Map[x, y].Terrain == WmapTerrain.None;
                if (masked && !lateIds.Contains(e.Id) && heroCells.Contains(x << 16 | y)) { early++; masked = false; }
                if (masked) inside++;
                if (floor) onFloor++;
                if ((masked || floor) && where.Count < 5) where.Add("  " + e.ObjectDesc?.ObjectId + " at " + x + ", " + y + (masked ? " (inside a piece)" : " (on a setpiece floor)"));
            }
            var lines = new List<string> { "Piece spawns: " + inside + " inside laid pieces, " + onFloor + " on setpiece floors, of " + placed +
                " placed enemies; " + RealmSetpieces.NoSpawnCount(world) + " squares kept off (" + RealmSetpieces.HeroNoSpawnCount(world) + " by hero places, " + early + " enemies there from before they were laid)" };
            lines.AddRange(where);
            return lines;
        }
    }

    internal class PieceSpawnsCommand : Command
    {
        public PieceSpawnsCommand() : base("piecespawns", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var oryx = (player.Owner as GameWorld)?.Overseer;
            if (oryx == null)
            {
                player.SendError("Only in a Realm.");
                return false;
            }
            foreach (string line in oryx.PieceSpawns()) player.SendInfo(line);
            return true;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
