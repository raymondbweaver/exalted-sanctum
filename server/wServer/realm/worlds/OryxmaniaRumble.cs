using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic.behaviors;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public static class OryxmaniaRumble
    {
        public const string KeyId = "Oryxmania Rumble Key";

        internal static readonly Dictionary<string, Func<int, World>> Arenas = new Dictionary<string, Func<int, World>>(StringComparer.OrdinalIgnoreCase)
        {
            { "Thessal", stage => new ThessalArena(stage) },
            { "Puppet", stage => new PuppetArena(stage) },
            { "Xolotl", stage => new XolotlArena { OnCleared = (w, boss) => StageCleared(w, "Xolotl", stage, 63.5f, 64.5f, 65.5f, 64.5f) } },
            { "Crab", stage => new CrabArena(stage) },
            { "Cnidaria", stage => new CnidariaArena(stage) },
        };

        internal static readonly Dictionary<string, string> MarkerPrefix = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Thessal", "Ocean Arena" }, { "Puppet", "Puppet Arena" }, { "Xolotl", "Thicket Arena" }, { "Crab", "Crab Arena" },
            { "Cnidaria", "Cnidaria Arena" }
        };

        internal static readonly Dictionary<string, int> Difficulty = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "Thessal", 5000 }, { "Xolotl", 5000 }, { "Puppet", 5500 }, { "Crab", 5000 }, { "Cnidaria", 5500 }
        };

        private static Random Rand => wServer.logic.Behavior.Random;

        internal const string GatesLine = "FIGHTERS! The Gates of the next Arena welcome you!";

        internal static string Draw(string exclude = null)
        {
            var names = Arenas.Keys.Where(k => !string.Equals(k, exclude, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (names.Length == 0) names = Arenas.Keys.ToArray();
            lock (Rand) return names[Rand.Next(names.Length)];
        }

        internal static string ArenaOf(string portalId, out int stage)
        {
            stage = portalId.EndsWith(" 2") ? 2 : 1;
            string id = stage == 2 ? portalId.Substring(0, portalId.Length - 2) : portalId;
            if (!id.EndsWith(" Arena Portal")) return null;
            string arena = id.Substring(0, id.Length - " Arena Portal".Length);
            return MarkerPrefix.ContainsKey(arena) ? arena : null;
        }

        internal static bool WorldFor(Entity portal, out World world, out string refusal)
        {
            world = null;
            refusal = null;
            string id = IdOf(portal);
            if (id == null) return false;
            if (id == "Oryx Mania Sanctuary Portal")
            {
                world = new OryxmaniaSanctuary();
                return true;
            }
            if (id == "Oryxmania Treasure Portal" || id == "Oryxmania Treasure Portal 2")
            {
                world = new OryxmaniaTreasureRoom(id.EndsWith(" 2") ? 2 : 1);
                return true;
            }
            int stage;
            string arena = ArenaOf(id, out stage);
            if (arena == null) return false;
            Func<int, World> make;
            if (Arenas.TryGetValue(arena, out make)) world = make(stage);
            else refusal = wServer.networking.handlers.UsePortalPacketHandler.NotInGame("The " + arena + " Arena");
            return true;
        }

        internal static bool UseKey(Player player)
        {
            string tooClose = wServer.networking.handlers.UsePortalPacketHandler.KeyRefusal(player);
            if (tooClose != null)
            {
                player.SendError(tooClose);
                return false;
            }
            return OpenPortal(player, Draw() + " Arena Portal", true);
        }

        internal static bool OpenPortal(Player player, string portalId, bool notices)
        {
            var dat = player.Manager.GameData;
            ushort type;
            if (!dat.IdToObjectType.TryGetValue(portalId, out type) || !dat.Portals.ContainsKey(type))
            {
                player.SendError(portalId + " is not in the data.");
                return false;
            }
            var entity = Entity.Resolve(player.Manager, type);
            entity.Move(player.X, player.Y);
            var opened = entity as Portal;
            int timeout = dat.Portals[type].TimeoutTime;
            if (opened != null && timeout > 0) opened.Open(timeout * 1000);
            player.Owner.EnterWorld(entity);
            if (!notices) return true;
            player.Client.SendPacket(new NotificationPacket
            {
                Color = new ARGB(0xff00ff00),
                Text = "Opened by " + player.Client.Account.Name,
                ObjectId = player.Id,
            });
            player.Owner.BroadcastPacket(new TypedNotificationPacket
            {
                Type = NoticeType.PortalOpened,
                Text = DisplayOf(dat, type) ?? dat.Portals[type].DungeonName,
                Extra = player.Client.Account.Name,
                A = entity.Id
            }, null);
            return true;
        }

        private static string DisplayOf(XmlData dat, ushort type)
        {
            System.Xml.Linq.XElement e;
            return dat.ObjectTypeToElement.TryGetValue(type, out e) && e.Element("DisplayId") != null ? e.Element("DisplayId").Value : null;
        }

        internal static void StageCleared(World world, string arena, int stage, float treasureX, float treasureY, float nextX, float nextY,
            string treasureMarker2 = " Treasure Portal 2", string treasurePortal2 = "Oryxmania Treasure Portal 2")
        {
            Entity treasureMarker = Nearest(world, treasureX, treasureY, stage == 1 ? " Treasure Portal" : treasureMarker2);
            Entity nextMarker = Nearest(world, nextX, nextY, stage == 1 ? " Arena Arena Portal" : "Oryxmania Sanctuary Portal Appear");
            if (nextMarker == null && stage == 1) nextMarker = Place(world, MarkerPrefix[arena] + " Arena Portal", nextX, nextY);
            if (stage == 1)
            {
                Place(world, "Oryxmania Treasure Portal", treasureX, treasureY);
                if (nextMarker != null) Say(world, nextMarker, GatesLine);
                string next = Draw(arena);
                world.Timers.Add(new WorldTimer(200, (w, t) =>
                {
                    Remove(w, treasureMarker);
                    Place(w, next + " Arena Portal 2", nextX, nextY);
                }));
                world.Timers.Add(new WorldTimer(400, (w, t) => Remove(w, nextMarker)));
            }
            else
            {
                Place(world, treasurePortal2, treasureX, treasureY);
                Entity swirl = Place(world, "Oryxmania Sanctuary Portal Wait Appear", nextX, nextY);
                world.Timers.Add(new WorldTimer(200, (w, t) => { Remove(w, treasureMarker); Remove(w, nextMarker); }));
                world.Timers.Add(new WorldTimer(1200, (w, t) => Place(w, "Oryx Mania Sanctuary Portal", nextX, nextY)));
                world.Timers.Add(new WorldTimer(1400, (w, t) => Remove(w, swirl)));
            }
        }

        private static Entity Nearest(World world, float x, float y, string idPart)
        {
            Entity best = null;
            double bestD = 4;
            foreach (var e in world.StaticObjects.Values.Concat<Entity>(world.Enemies.Values))
            {
                string id = IdOf(e);
                if (id == null || !(id.EndsWith(idPart) || id == idPart.Trim())) continue;
                double d = Math.Abs(e.X - x) + Math.Abs(e.Y - y);
                if (d < bestD) { best = e; bestD = d; }
            }
            return best;
        }

        internal static string IdOf(Entity e)
        {
            if (e.ObjectDesc != null) return e.ObjectDesc.ObjectId;
            string id;
            return e.Manager.GameData.ObjectTypeToId.TryGetValue(e.ObjectType, out id) ? id : null;
        }

        internal static Entity Place(World world, string id, float x, float y)
        {
            ushort type;
            if (!world.Manager.GameData.IdToObjectType.TryGetValue(id, out type)) return null;
            var e = Entity.Resolve(world.Manager, type);
            e.Move(x, y);
            world.EnterWorld(e);
            return e;
        }

        private static void Remove(World world, Entity e)
        {
            if (e != null && e.Owner == world) world.LeaveWorld(e);
        }

        internal static void Say(World world, Entity speaker, string text)
        {
            world.BroadcastPacket(new TextPacket
            {
                Name = "#" + (speaker.ObjectDesc != null ? speaker.ObjectDesc.DisplayId ?? speaker.ObjectDesc.ObjectId : IdOf(speaker)),
                ObjectId = speaker.Id,
                Stars = -1,
                BubbleTime = 3,
                Recipient = "",
                Text = text,
                CleanText = ""
            }, null);
        }
    }

    public abstract class OryxmaniaArenaWorld : World
    {
        public string Arena { get; private set; }
        public int Stage { get; private set; }
        private bool cleared;

        protected OryxmaniaArenaWorld(string arena, int stage)
        {
            Arena = arena;
            Stage = stage == 2 ? 2 : 1;
            Name = "Arena";
            Background = 0;
            AllowTeleport = true;
            SetRemovalMS(60 * 1000);
        }

        protected abstract float TreasureX { get; }
        protected abstract float TreasureY { get; }
        protected abstract float NextX { get; }
        protected abstract float NextY { get; }

        public bool Cleared { get { return cleared; } }

        protected Entity Boss { get; set; }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Enemies == null || Players == null || Players.Count == 0 || Boss == null || cleared) return;
            if (!Enemies.ContainsKey(Boss.Id)) BossDied();
        }

        protected virtual string TreasureMarker2 { get { return " Treasure Portal 2"; } }
        protected virtual string TreasurePortal2 { get { return "Oryxmania Treasure Portal 2"; } }

        protected void PlaceMarkers()
        {
            OryxmaniaSpectators.Place(this, Arena);
            string prefix = OryxmaniaRumble.MarkerPrefix[Arena];
            OryxmaniaRumble.Place(this, prefix + (Stage == 1 ? " Treasure Portal" : TreasureMarker2), TreasureX, TreasureY);
            OryxmaniaRumble.Place(this, Stage == 1 ? prefix + " Arena Portal" : "Oryxmania Sanctuary Portal Appear", NextX, NextY);
        }

        public override int EnterWorld(Entity entity)
        {
            if (entity is Enemy)
            {
                var form = OryxmaniaForms.For(entity.ObjectType);
                if (form != null) entity.SwitchToTree(form);
            }
            return base.EnterWorld(entity);
        }

        internal void BossDied()
        {
            if (cleared) return;
            cleared = true;
            OryxmaniaRumble.StageCleared(this, Arena, Stage, TreasureX, TreasureY, NextX, NextY, TreasureMarker2, TreasurePortal2);
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
