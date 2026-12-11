using System.Collections.Generic;
using System.Runtime.CompilerServices;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

namespace wServer.realm.commands
{
    internal static class BazaarKick
    {
        public const string NotOwner = "You must be the dungeon owner, and the dungeon must be opened in a Bazaar.";
        public const string KickedOut = "You were kicked from this dungeon.";

        private sealed class Owner { public int AccountId; public readonly HashSet<int> Kicked = new HashSet<int>(); }

        private static readonly ConditionalWeakTable<Portal, Owner> portals = new ConditionalWeakTable<Portal, Owner>();
        private static readonly ConditionalWeakTable<World, Owner> dungeons = new ConditionalWeakTable<World, Owner>();

        public static void Opened(Portal portal, Player opener)
        {
            if (portal == null || opener == null || !(opener.Owner is Market)) return;
            portals.Remove(portal);
            portals.Add(portal, new Owner { AccountId = opener.AccountId });
        }

        public static void Made(Portal portal, World dungeon)
        {
            Owner o;
            if (portal == null || dungeon == null || !portals.TryGetValue(portal, out o)) return;
            dungeons.Remove(dungeon);
            dungeons.Add(dungeon, o);
        }

        public static int OwnerOf(World dungeon)
        {
            Owner o;
            return dungeon != null && dungeons.TryGetValue(dungeon, out o) ? o.AccountId : 0;
        }

        public static string Refusal(World world, Player player)
        {
            return player == null ? null : Refusal(world, player.AccountId);
        }

        public static string Refusal(World world, int accountId)
        {
            Owner o;
            if (world == null || !dungeons.TryGetValue(world, out o)) return null;
            lock (o.Kicked) return o.Kicked.Contains(accountId) ? KickedOut : null;
        }

        public static bool Kick(Player player, string args)
        {
            string name = (args ?? "").Trim();
            if (name.Length == 0)
            {
                player.SendHelp("Usage: /kick <player name>");
                return false;
            }
            Owner o;
            if (!dungeons.TryGetValue(player.Owner, out o) || o.AccountId != player.AccountId)
            {
                player.SendError(NotOwner);
                return false;
            }
            Player target = null;
            foreach (var p in player.Owner.Players.Values)
                if (p != player && p.Client != null && p.CompareName(name)) { target = p; break; }
            if (target == null)
            {
                player.SendError("Unable to find player: " + name);
                return false;
            }
            lock (o.Kicked) o.Kicked.Add(target.AccountId);
            target.SendError(KickedOut);
            target.Client.Save();
            target.Client.Reconnect(new ReconnectPacket
            {
                Host = "",
                Port = Program.Port,
                GameId = World.NEXUS_ID,
                Name = "Nexus",
                Key = Empty<byte>.Array,
            });
            player.SendInfo(target.Name + " was kicked from the dungeon.");
            return true;
        }
    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
