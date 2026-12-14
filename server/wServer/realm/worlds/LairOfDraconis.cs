using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public enum LodDragon { Pyyr, Nikao, Limoz, Feargus }

    public partial class LairOfDraconis : World
    {
        public const string MAP = "wServer.realm.worlds.lairofdraconis.jm";

        internal const float AltarX = 128.5f, AltarY = 127.5f;
        internal const float SpawnX = 123.5f, SpawnY = 122.5f;
        internal const int HallLeft = 116, HallTop = 115, HallRight = 140, HallBottom = 139;
        internal const int RingLeft = 111, RingTop = 110, RingRight = 145, RingBottom = 144;

        internal sealed class DragonInfo
        {
            public LodDragon Kind;
            public string Short, Dragon, Fourth, Statue, Teleporter, DeathStatue, IvoryStatue, IvorySupport, IvorySoul, Element;
            public float StatueX, StatueY, RoomX, RoomY, SoulX, SoulY;
            public string Chosen;
            public string Opening;
            public Dictionary<LodDragon, string> After;

            public string Soul(int position) { return "LOD " + Short + " Soul " + position; }
            public string Boost { get { return "LOD " + Short + " Soul Boost"; } }
        }

        internal static readonly DragonInfo[] Dragons =
        {
            new DragonInfo
            {
                Kind = LodDragon.Pyyr, Short = "Pyyr", Dragon = "LOD Pyyr the Crimson Dragon", Fourth = "Pyyr the Wicked", Element = "Red",
                StatueX = 119.5f, StatueY = 127.5f, RoomX = 81.5f, RoomY = 127.5f, SoulX = 124.5f, SoulY = 127.5f,
                Chosen = "Pyyr will rend your flesh and char your bones!",
                Opening = "You will soon join the ash among this chamber!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Feargus, "The winds, they howl with rage. Has Feargus truly perished?" },
                    { LodDragon.Limoz, "There is disturbance within the earth. It shall once more claim your bodies!" },
                    { LodDragon.Nikao, "As water tempers flames, Nikao's spirit enhances my might!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Nikao, Short = "Nikao", Dragon = "LOD Nikao the Azure Dragon", Fourth = "Nikao the Defiler", Element = "Blue",
                StatueX = 128.5f, StatueY = 118.5f, RoomX = 128.5f, RoomY = 81.5f, SoulX = 128.5f, SoulY = 123.5f,
                Chosen = "Do not let Nikao's tranquil surroundings fool you!",
                Opening = "Who disturbs my tranquil waters? You shall soon be acquainted with their depths!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Feargus, "The gales of the sea have ceased, but my tides rage stronger than ever!" },
                    { LodDragon.Limoz, "Limoz was weak to fall to you!" },
                    { LodDragon.Pyyr, "The power of Pyyr courses through me!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Limoz, Short = "Limoz", Dragon = "LOD Limoz the Viridian Dragon", Fourth = "Limoz the Plague Bearer", Element = "Green",
                StatueX = 137.5f, StatueY = 127.5f, RoomX = 174.5f, RoomY = 127.5f, SoulX = 132.5f, SoulY = 127.5f,
                Chosen = "Limoz has steeled himself for your arrival!",
                Opening = "Abandon your weapons, mortals. My own hide is but one of my defenses!",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Pyyr, "The earth grows warmer. It means to engulf you, mortals." },
                    { LodDragon.Nikao, "Nikao's waters have only strengthened my control!" },
                    { LodDragon.Feargus, "You fools! Feargus will not go unavenged!" }
                }
            },
            new DragonInfo
            {
                Kind = LodDragon.Feargus, Short = "Feargus", Dragon = "LOD Feargus the Obsidian Dragon", Fourth = "Feargus the Demented", Element = "Black",
                StatueX = 128.5f, StatueY = 136.5f, RoomX = 128.5f, RoomY = 174.5f, SoulX = 128.5f, SoulY = 131.5f,
                Chosen = "Listen as the winds stir... Feargus will consume you!",
                Opening = "Only a fool would challenge the air itself.",
                After = new Dictionary<LodDragon, string>
                {
                    { LodDragon.Pyyr, "Pyyr is vanquished, then. This quest will only lead you to ruin." },
                    { LodDragon.Nikao, "Slaying Nikao will bring no peace to the waters!" },
                    { LodDragon.Limoz, "The earth quakes as a result of your folly!" }
                }
            }
        };

        internal static DragonInfo Of(LodDragon d) { return Dragons[(int)d]; }

        internal static DragonInfo OfStatue(string objectId)
        {
            return Dragons.FirstOrDefault(d => d.Statue == objectId);
        }

        static LairOfDraconis()
        {
            foreach (var d in Dragons)
            {
                d.Statue = "LOD " + d.Short + " Statue";
                d.Teleporter = "LOD " + d.Short + " Teleporter";
                d.DeathStatue = "LOD " + d.Short + " Death Statue";
                d.IvoryStatue = "LOD " + d.Short + " Ivory Statue";
                d.IvorySupport = "LOD " + d.Short + " Ivory Support Statue";
                d.IvorySoul = "LOD Ivory " + d.Short + " Soul";
            }
        }

        private readonly string startAt;

        public LairOfDraconis() : this("") { }

        public LairOfDraconis(string startAt)
        {
            this.startAt = startAt ?? "";
            Name = "Lair of Draconis";
            Background = 0;
            AllowTeleport = false;
            FloorFillSight = true;
            SetRemovalMS(60 * 1000);
            SetMusic("Draconis");
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal void Remove(Entity e)
        {
            if (e != null && e.Owner == this) LeaveWorld(e);
        }

        internal void PutObject(int x, int y, ushort type)
        {
            if (Map[x, y].ObjType == type) return;
            var next = Map[x, y].Clone();
            next.ObjType = type;
            ObjectDesc desc;
            next.ObjectDesc = type != 0 && Manager.GameData.ObjectDescs.TryGetValue(type, out desc) ? desc : null;
            if (type != 0 && next.ObjId == 0) next.ObjId = GetNextEntityId();
            Map[x, y] = next;
        }

        internal void SetGround(int x, int y, ushort ground)
        {
            if (Map[x, y].TileId == ground) return;
            var next = Map[x, y].Clone();
            next.TileId = ground;
            Map[x, y] = next;
        }

        internal ushort Type(string id) { return Manager.GameData.IdToObjectType[id]; }

        internal ushort Ground(string id) { return Manager.GameData.IdToTileType[id]; }

        internal void Say(Entity who, string name, string text, int bubble = 10)
        {
            if (who == null) return;
            BroadcastPacket(new TextPacket
            {
                Name = "#" + name, ObjectId = who.Id, Stars = -1, BubbleTime = (byte)bubble, Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        internal static bool Inside(Entity e, float left, float top, float right, float bottom)
        {
            return e.X >= left && e.X <= right && e.Y >= top && e.Y <= bottom;
        }

        internal bool InHall(Entity e) { return Inside(e, RingLeft, RingTop, RingRight + 1, RingBottom + 1); }

        internal static bool InRoom(Entity e, DragonInfo d) { return Inside(e, d.RoomX - 17, d.RoomY - 17, d.RoomX + 17, d.RoomY + 17); }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
