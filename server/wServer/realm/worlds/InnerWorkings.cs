using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class InnerWorkings : World
    {
        public const string MAP = "wServer.realm.worlds.innerworkings.jm";

        internal const float ArriveX = 5.5f, ArriveY = 123.5f, CraigX = 8.46f, CraigY = 115.5f;
        internal const float TeleporterX = 13.5f, TeleporterY = 115.5f, HallX = 49.5f, HallY = 75.5f;

        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(InnerWorkings));

        internal double Speed = 1;

        public InnerWorkings()
        {
            Name = "The Inner Workings";
            Background = 1;
            AllowTeleport = true;
            RescanOnMapChange = true;
            SetRemovalMS(60 * 1000);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new InnerWorkings());
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            ReadTiles();
            foreach (var line in Scenery)
            {
                var parts = line.Split('|');
                foreach (var spot in parts[1].Split(' '))
                {
                    var xy = spot.Split(',');
                    Lay(parts[0], float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture));
                }
            }
            Add("Glowing Realm Portal", HallX, HallY);
            craig = Add("TM Explanation Object", CraigX, CraigY);
            FindParts();
        }

        private readonly Dictionary<string, Dictionary<long, Entity>> laid = new Dictionary<string, Dictionary<long, Entity>>();

        private static long Key(float x, float y) { return ((long)Math.Floor(x) << 16) | (long)Math.Floor(y); }

        private Entity Lay(string name, float x, float y)
        {
            var e = Add(name, x, y);
            Dictionary<long, Entity> at;
            if (!laid.TryGetValue(name, out at)) laid[name] = at = new Dictionary<long, Entity>();
            at[Key(x, y)] = e;
            return e;
        }

        internal Entity Part(string name, float x, float y)
        {
            Dictionary<long, Entity> at;
            Entity e;
            return laid.TryGetValue(name, out at) && at.TryGetValue(Key(x, y), out e) ? e : null;
        }

        private readonly List<Player> here = new List<Player>();

        internal Entity Add(string name, float x, float y)
        {
            ushort type = Manager.GameData.IdToObjectType[name];
            var node = Manager.GameData.ObjectTypeToElement[type];
            Entity e = node.Element("Class")?.Value == "Character" && node.Element("Enemy") == null && !Manager.Behaviors.Definitions.ContainsKey(type)
                ? new StaticObject(Manager, type, null, false, false, false) { Still = true }
                : Entity.Resolve(Manager, type);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal void Remove(Entity e)
        {
            if (e != null && e.Owner == this) LeaveWorld(e);
        }

        internal void Say(Entity who, string text)
        {
            if (who == null) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + (who.ObjectDesc.DisplayId ?? who.ObjectDesc.ObjectId), ObjectId = who.Id, Stars = -1, BubbleTime = 10,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static bool Near(Entity e, float x, float y, double r)
        {
            return (e.X - x) * (e.X - x) + (e.Y - y) * (e.Y - y) <= r * r;
        }

        internal bool AnyPlayerNear(float x, float y, double r)
        {
            for (int i = 0; i < here.Count; i++) if (Near(here[i], x, y, r)) return true;
            return false;
        }

        internal bool AnyPlayerInside(Rect r)
        {
            for (int i = 0; i < here.Count; i++)
            {
                var p = here[i];
                if (p.X >= r.X0 - 0.5f && p.X <= r.X1 + 0.5f && p.Y >= r.Y0 - 0.5f && p.Y <= r.Y1 + 0.5f) return true;
            }
            return false;
        }

        internal static void Goto(Player p, float x, float y)
        {
            p.ServerTeleport(x, y);
            p.ArrivalGrace(800);
            p.Owner.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Teleport, TargetId = p.Id, PosA = new Position { X = x, Y = y }, Color = new ARGB(0xFFFFFFFF)
            }, null);
        }

        public override int EnterWorld(Entity entity)
        {
            int id = base.EnterWorld(entity);
            var p = entity as Player;
            if (p != null && Map != null && !IsLimbo)
            {
                if (craigClock < 0) craigClock = 0;
            }
            return id;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo || Players.Count == 0) return;
            try
            {
                here.Clear();
                foreach (var kv in Players) if (kv.Value.Owner == this) here.Add(kv.Value);
                StepCraig(time.thisTickTimes);
                StepPanel(time);
                StepRun(time.thisTickTimes);
            }
            catch (Exception ex) { log.Error("The Inner Workings tick", ex); }
        }

        private Entity craig, teleporter;
        private double craigClock = -1;
        private int craigLine;
        private const double CraigRepeatMs = 30000;

        internal static readonly KeyValuePair<double, string>[] CraigLines =
        {
            L(0.44, "Ah, you made it!"),
            L(4.39, "I was able to make my way back in here after you solved the last piece of the puzzle. Best make sure I never forget how to access this place again."),
            L(9.46, "Anyway, I've been able to understand a little bit about what this thing does. If you'd like to hear, stay a while and listen!"),
            L(15.54, "Otherwise, take this teleporter to the right of me to jump right in. Can't guarantee you'll know how to use it, though."),
            L(17.56, "From what I was able to observe, it seems that you can put in some glyphs at the bottom of the machine."),
            L(24.56, "I think they're called \"Numbers?\" Don't know. Anyway, there's a special glyph between the two. It makes the machine use the glyphs differently!"),
            L(31.70, "The glyphs themselves are quite easy to interact with. Just hit those things with some force and they should react immediately."),
            L(38.87, "Anyway, after you choose your glyphs and stuff, stand near the special glyph between the two and say \"start.\""),
            L(45.76, "I don't know why it's activated like that. Seems like a bit of a design flaw if you ask me."),
            L(51.85, "But after you've done that, some pink dots should appear on your map."),
            L(58.95, "I think it means the machine requires you to be nearby to proceed. It said something about the server suspending distant objects, whatever that means."),
            L(65.97, "When you're close enough, the pink dot should vanish, and instead a thick red border should appear on your map."),
            L(73.08, "From what I was able to discern, that means that you SHOULD NOT LEAVE the red border. At least one of you has to stay inside it or this whole thing could break!"),
            L(83.08, "When the machine is done doing whatever it does in the red bordered area, the border should vanish. This always means you're free to move outside it again."),
            L(90.24, "When that happens, you should just move to the next pink dot to proceed with the execution of the machine."),
            L(97.29, "This routine is likely to repeat a couple of times in different locations, until the machine is done processing your input. It will then give an output of glyphs similar to your input. I believe it's called \"Math.\""),
            L(105.35, "Depending on how big your input was, it seems processing could take up to an hour..."),
            L(112.39, "And worst of all, after that it resets and you can do it again. Forever."),
            L(118.52, "There is nothing to fight. There is nothing to loot. There is no glory to gain. This machine is both ridiculously complicated and ridiculously useless."),
            L(125.55, "Yeah, there really isn't much to do here other than listen to the machine buzz for all eternity. You wouldn't even be able to chat with your friends because this thing is so terribly loud when it's operating."),
            L(132.67, "But if you're ready to waste some time, you can always come here and spin it up. It was made to be used, and used it will be without purpose or reason."),
            L(139.68, "Oh and also, I found one extra note about this thing on Dr. Terrible's personal log thing."),
            L(145.81, "It says, \"This Machine is 16-bit and supports values between -32768, 32767 for addition and subtraction, and values between -65536, 65535 otherwise.\" Whatever that might mean."),
            L(152.91, "I wish I could explain to you what that means. I'm just a Finite State Machine, so the whole concept of \"Numbers\" and \"Math\" is impossible to ever be comprehensible to me."),
            L(159.91, "Anyway, that teleporter over there is still active. Take it whenever you feel like, or leave if you prefer."),
            L(167.03, "If this was a bit much for you to take in, just stick around. I'll repeat myself in 30 seconds if you're still there."),
        };

        private const int TeleporterLine = 3;

        private static KeyValuePair<double, string> L(double s, string text) { return new KeyValuePair<double, string>(s * 1000, text); }

        private static bool InCraigsRoom(Entity e) { return e.X >= 3 && e.X <= 15 && e.Y >= 114 && e.Y <= 126; }

        private void StepCraig(int dt)
        {
            if (craigClock < 0) return;
            craigClock += dt;
            if (craigLine < CraigLines.Length && craigClock >= CraigLines[craigLine].Key)
            {
                Say(craig, CraigLines[craigLine].Value);
                if (craigLine == TeleporterLine && teleporter == null) OpenTeleporter();
                craigLine++;
            }
            else if (craigLine >= CraigLines.Length && craigClock >= CraigLines[CraigLines.Length - 1].Key + CraigRepeatMs)
            {
                bool inRoom = false;
                for (int i = 0; i < here.Count && !inRoom; i++) inRoom = InCraigsRoom(here[i]);
                if (inRoom) { craigClock = CraigLines[0].Key - 1; craigLine = 0; }
                else craigClock = CraigLines[CraigLines.Length - 1].Key;
            }
            if (teleporter != null)
                for (int i = 0; i < here.Count; i++)
                    if (Near(here[i], TeleporterX, TeleporterY, 1.0)) Goto(here[i], HallX, HallY);
        }

        private void OpenTeleporter()
        {
            teleporter = Add("TM Location Waypoint Silent", TeleporterX, TeleporterY);
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = teleporter.Id, PosA = new Position { X = 2, Y = 9999 }, Color = new ARGB(0)
            }, null);
        }

        internal void TeleporterNow()
        {
            if (teleporter == null) OpenTeleporter();
        }

        internal int CraigLinesSaid { get { return craigLine; } }
        internal bool HasTeleporter { get { return teleporter != null; } }
    }

    internal struct Rect
    {
        public float X0, Y0, X1, Y1;
        public Rect(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
