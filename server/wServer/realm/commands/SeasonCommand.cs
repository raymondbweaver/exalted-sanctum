using System;
using db;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using wServer.realm.worlds;

#if EXALTEDSANCTUM_TEST
namespace wServer.realm.commands
{
    internal class SeasonCommand : Command
    {
        public SeasonCommand() : base("season", 7) { }

        protected override bool Process(Player player, RealmTime time, string args)
        {
            var words = (args ?? "").Trim().ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length > 0)
            {
                if (words[0] != "on" && words[0] != "off" && words[0] != "auto" || words.Length > 1 && words[1] != "realm")
                {
                    player.SendError("Usage: /season [on|off|auto [realm]]");
                    return false;
                }
                Program.Settings.SetValue("winter", words[0]);
                if (words.Length > 1) OpenRealm(player);
            }
            string cfg;
            if (!Program.Settings.TryGetValue("winter", out cfg) || string.IsNullOrWhiteSpace(cfg)) cfg = "auto";
            player.SendInfo("Season: winter " + (Season.WinterActive ? "on" : "off") + " (winter:" + cfg.Trim() + "); winter Nexus " +
                (Nexus.WinterLive ? "on" : "off"));
            var data = player.Manager.GameData;
            player.SendInfo("Season looks: the New Grand Sphinx is called " + data.ObjectDescs[data.IdToObjectType["New Grand Sphinx"]].DisplayId);
            var realm = player.Owner as GameWorld;
            if (realm == null) return true;
            int snow, own, decor;
            RealmMap.CountWinter(realm, out snow, out own, out decor);
            player.SendInfo("Season realm: " + (realm.Winter ? "winter" : "not winter") + ", snow " + snow + ", own " + own + ", decor " + decor);
            return true;
        }

        private static void OpenRealm(Player player)
        {
            var manager = player.Manager;
            var client = player.Client;
            player.SendInfo("Season realm: opening one in this season...");
            manager.AddWorldAsync(GameWorld.AutoName(1, true), world =>
            {
                if (world == null) { if (client.Player == player) player.SendError("The Realm could not be opened."); return; }
                manager.CloseWorld(world);
                bool entered = false;
                int looks = 0;
                Action<World, RealmTime> watch = null;
                watch = (w, t) =>
                {
                    if (w.Manager == null) return;
                    if (w.PlayerCount > 0) entered = true;
                    if ((entered || ++looks >= 12) && w.PlayerCount == 0 && !w.AwaitsLogin())
                    {
                        w.isDisposing = true;
                        manager.RemoveWorld(w);
                        return;
                    }
                    w.Timers.Add(new WorldTimer(5000, watch));
                };
                world.Timers.Add(new WorldTimer(5000, watch));
                if (client.Player != player || player.Owner == null) return;
                client.Reconnect(new ReconnectPacket { Host = "", Port = Program.Port, GameId = world.Id, Name = world.Name, Key = Empty<byte>.Array });
            });
        }
    }
}
#endif
// Last modified by raymond at 7:45 AM EST December 27th, 2026
