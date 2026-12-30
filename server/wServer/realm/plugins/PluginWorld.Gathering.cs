using System;
using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private sealed class Room
        {
            public string Name;
            public PluginGathering Def;
            public bool Closed, Finished;
            public long EnoughSince = -1;
            public long FirstAt = -1, CountedFrom = -1, DueSince = -1;
        }

        private readonly List<Room> rooms = new List<Room>();

        private void TickRoom(Room room)
        {
            if (room.Finished) return;
            var inside = Within(room.Def.Area);
            if (room.Closed)
            {
                if (inside.Count > 0) return;
                Open(room);
                EndEffects(room);
                FightOver(room);
                Fire(PluginEvent.Wiped, room.Name, null);
                return;
            }
            int wanted = room.Def.Players > 0 ? room.Def.Players : Math.Max(1, (int)Math.Ceiling(room.Def.Share * PlayerCount));
            if (room.Def.Countdown != null)
            {
                if (!CountedDown(room, inside.Count, wanted)) return;
            }
            else
            {
                if (inside.Count < wanted) { room.EnoughSince = -1; return; }
                if (room.EnoughSince < 0) room.EnoughSince = clock;
                if (clock - room.EnoughSince < room.Def.WaitMs) return;
            }
            room.Closed = true;
            if (room.Def.Tiles != null) SetTiles(room.Def.Tiles, room.Def.Closed);
            Fire(PluginEvent.Gathered, room.Name, null);
        }

        private bool CountedDown(Room room, int inside, int wanted)
        {
            var c = room.Def.Countdown;
            int near = OnThreshold(room);
            if (inside == 0 && (near == 0 || room.FirstAt < 0)) { NotCounting(room); return false; }
            if (room.FirstAt < 0) room.FirstAt = clock;
            if (room.CountedFrom < 0 && inside >= wanted)
            {
                room.CountedFrom = clock;
                Fire(PluginEvent.Counting, room.Name, null);
            }
            bool longest = clock - room.FirstAt >= c.LongestMs;
            if (!longest && (room.CountedFrom < 0 || clock - room.CountedFrom < c.Ms)) { room.DueSince = -1; return false; }
            if (room.DueSince < 0) room.DueSince = clock;
            if (near > 0 && clock - room.DueSince < c.GraceMs) return false;
            if (inside == 0) { NotCounting(room); return false; }
            if (inside >= wanted || longest) return true;
            room.CountedFrom = room.DueSince = -1;
            return false;
        }

        private static void NotCounting(Room room) { room.FirstAt = room.CountedFrom = room.DueSince = -1; }

        private int OnThreshold(Room room)
        {
            var area = def.Areas[room.Def.Area];
            var door = room.Def.Tiles == null ? null : def.Tiles[room.Def.Tiles].Area;
            return Players.Values.Count(p => p.Owner == this && !area.Contains(p.X, p.Y)
                && (door != null && door.Contains(p.X, p.Y) || Stands(p, area.X0, area.Y0, area.X1, area.Y1, room.Def.Countdown.Threshold)));
        }

        private void Open(Room room)
        {
            room.Closed = false;
            room.EnoughSince = -1;
            NotCounting(room);
            if (room.Def.Tiles != null) SetTiles(room.Def.Tiles, room.Def.Open);
        }

        private void Finish(string name)
        {
            var room = rooms.First(r => r.Name == name);
            if (room.Finished) return;
            room.Finished = true;
            Open(room);
        }

        private string ShutBetween(float fromX, float fromY, float x, float y)
        {
            foreach (var room in rooms)
            {
                if (!room.Closed) continue;
                var area = def.Areas[room.Def.Area];
                bool from = area.Contains(fromX, fromY), to = area.Contains(x, y);
                if (from != to && !(to && room.Def.Latecomers)) return from ? "You cannot leave while the room is closed." : "The room is closed.";
            }
            return null;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
