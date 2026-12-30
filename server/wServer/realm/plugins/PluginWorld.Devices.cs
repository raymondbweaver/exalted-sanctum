using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        private sealed partial class Board
        {
            public int LastUser;
            public long NextAt;
            public readonly Dictionary<int, long> NextFor = new Dictionary<int, long>();
        }

        private sealed class Device
        {
            public string Name;
            public PluginDevice Def;
        }

        private readonly Dictionary<int, string> devices = new Dictionary<int, string>();
        private readonly Dictionary<string, Board> boards = new Dictionary<string, Board>();

        private void PlaceDevices()
        {
            foreach (var d in def.Devices)
            {
                var e = Entity.Resolve(Manager, d.Value.Object);
                e.Move(d.Value.At.X, d.Value.At.Y);
                EnterWorld(e);
                devices[e.Id] = d.Key;
                if (d.Value.Panel != null) panels[e.Id] = new Device { Name = d.Key, Def = d.Value };
                if (!boards.ContainsKey(d.Value.Board)) boards[d.Value.Board] = new Board { Def = def.Boards.GetValueOrDefault(d.Value.Board) };
                boards[d.Value.Board].Places.Add(d.Value.At);
            }
        }

        private void SetUsable(string name, bool usable)
        {
            foreach (var id in devices.Where(d => d.Value == name).Select(d => d.Key))
            {
                var portal = GetEntity(id) as Portal;
                if (portal == null || portal.Usable == usable) continue;
                portal.Usable = usable;
                portal.UpdateCount++;
            }
        }

        internal bool UseDevice(Player player, Entity entity, int answered, System.Func<bool> inReach)
        {
            string name;
            if (entity == null || !devices.TryGetValue(entity.Id, out name)) return false;
            var d = def.Devices[name];
            if (d.Panel != null) return true;
            if (Takes(player, entity, new Device { Name = name, Def = d }, null, answered, e => inReach())) Input(PluginEvent.Used, name, player);
            return true;
        }

        private bool Takes(Player player, Entity entity, Device device, List<PluginCondition> more, int answered, System.Func<Entity, bool> inReach)
        {
            var portal = entity as Portal;
            if (portal == null || player.Withheld(portal) || !inReach(entity) || !portal.Usable) return false;
            var d = device.Def;
            var board = boards[d.Board];
            long next;
            if (board.NextFor.TryGetValue(player.AccountId, out next) && clock < next) return false;
            string refusal = clock < board.NextAt ? "Wait a moment."
                : board.Def != null ? MayNot(player, d, board, answered)
                : d.Turns && board.LastUser == player.AccountId && PlayerCount > 1 ? "It is someone else's turn."
                : null;
            if (refusal == null && (!d.If.All(c => Holds(c, player)) || more != null && !more.All(c => Holds(c, player)))) refusal = d.Refusal;
            board.NextFor[player.AccountId] = clock + d.PlayerWaitMs;
            if (refusal != null) { player.SendError(refusal); return false; }
            board.LastUser = player.AccountId;
            board.NextAt = clock + d.WaitMs;
            if (board.Def != null) Taken(d.Board, board, player);
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
