using System;
using System.Collections.Generic;
using System.Linq;
using wServer.logic;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;
using db;

namespace wServer.realm.worlds
{
    public partial class LairOfDraconis
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(LairOfDraconis));

        internal static DragonInfo DragonOf(LodDragon d) { return Of(d); }

        internal readonly List<LodDragon> Killed = new List<LodDragon>();

        internal LodDragon? KilledAt(int position)
        {
            return position >= 1 && position <= Killed.Count ? Killed[position - 1] : (LodDragon?)null;
        }

        internal LodDragon? First { get { return KilledAt(1); } }
        internal LodDragon? Second { get { return KilledAt(2); } }
        internal LodDragon? Third { get { return KilledAt(3); } }
        internal LodDragon? Fourth { get { return KilledAt(4); } }

        internal LodDragon? Fighting { get; private set; }

        internal bool Dead(LodDragon d) { return Killed.Contains(d); }

        internal int PositionOf(LodDragon d)
        {
            int i = Killed.IndexOf(d);
            return i >= 0 ? i + 1 : Killed.Count + 1;
        }

        internal double Clock;
        private readonly List<KeyValuePair<double, Action>> jobs = new List<KeyValuePair<double, Action>>();

        internal void Later(int ms, Action action)
        {
            jobs.Add(new KeyValuePair<double, Action>(Clock + ms, action));
        }

        internal void Flash(Entity e, float period, int times, uint argb)
        {
            BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Flashing, TargetId = e.Id, PosA = new Position { X = period, Y = times }, Color = new ARGB(argb)
            }, null);
        }

        internal int Count(string name)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(name, out type)) return 0;
            return Enemies.Values.Count(e => e.ObjectType == type) + StaticObjects.Values.Count(e => e.ObjectType == type);
        }

        internal void RemoveAll(params string[] names)
        {
            foreach (var name in names)
            {
                ushort type;
                if (!Manager.GameData.IdToObjectType.TryGetValue(name, out type)) continue;
                foreach (var e in Enemies.Values.Where(e => e.ObjectType == type).ToList()) Remove(e);
                foreach (var e in StaticObjects.Values.Where(e => e.ObjectType == type).ToList()) Remove(e);
            }
        }

        internal string IdOf(Entity e)
        {
            string id;
            return Manager.GameData.ObjectTypeToId.TryGetValue(e.ObjectType, out id) ? id : "";
        }

        internal string NameOf(Entity e)
        {
            if (e.Name != null && e.Name.Length > 0) return e.Name;
            return e.ObjectDesc != null && e.ObjectDesc.DisplayId != null ? e.ObjectDesc.DisplayId : IdOf(e);
        }

        private Entity altar, controller, teleporter, deathStatue, wyvern;
        private RealmTime now;
        private readonly Entity[] statues = new Entity[4];
        private readonly Entity[] souls = new Entity[4];
        private readonly DamageCounter[] counters = new DamageCounter[4];
        private readonly List<Entity> cowardice = new List<Entity>();
        private double soulAngle;
        private int flying = -1;
        private float flyX, flyY;
        private int orbiting = -1;
        private double orbitAngle;
        internal const float SoulSpeed = 4f, OrbitRadius = 1f;
        internal const float StatueWalkSpeed = 7.5f;
        internal const int StatueWalkMs = 1200;
        private float walkX, walkY;
        private double walkUntil = -1;
        private bool choosing;
        private bool welcomed;
        private bool wyvernStage, wyvernDead;
        private string stage = "welcome";

        internal const string Welcome = "Welcome Adventurers! I was awaiting your arrival!";
        internal const string ChooseLine = "Choose the Dragon Soul you wish to commune with by focusing your destructive tendencies on the respective statue.";
        internal const string Freed = "You have freed the souls of the four elemental dragons! I am finally free from my prison!";
        internal const string Consume = "At long last, I may consume their powers!";

        private static string Possessive(string name) { return name.EndsWith("s") ? name + "'" : name + "'s"; }

        private static string ReturnLine(int kills, DragonInfo d)
        {
            switch (kills)
            {
                case 1: return "Your victory over " + d.Short + " has disrupted the elemental balance of this lair.";
                case 2: return "With " + Possessive(d.Short) + " spirit free, the others will surely use his powers.";
                case 3: return Possessive(d.Short) + " essence will empower the children of the remaining dragon.";
                default: return null;
            }
        }

        public override World GetInstance(Client client)
        {
            return Manager.AddWorld(new LairOfDraconis());
        }

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            altar = Add("LOD Altar of Draconis", AltarX, AltarY);
            foreach (var d in Dragons)
            {
                int i = (int)d.Kind;
                statues[i] = Add(d.Statue, d.StatueX, d.StatueY);
                statues[i].ForceConditionEffect(ConditionEffectIndex.Invulnerable, true);
                souls[i] = Add(d.Soul(1), d.SoulX, d.SoulY);
                float rx, ry;
                ReturnTile(d, out rx, out ry);
                cowardice.Add(Add("Portal of Cowardice", rx, ry));
            }
            Add("LOD Feargus Wind N", 128.5f, 158.5f);
            Add("LOD Feargus Wind E", 144.5f, 174.5f);
            Add("LOD Feargus Wind S", 128.5f, 190.5f);
            Add("LOD Feargus Wind W", 112.5f, 174.5f);
            if (startAt.Length > 0) Later(0, StartAt);
        }

        internal static void ReturnTile(DragonInfo d, out float x, out float y)
        {
            x = AltarX + Math.Sign(d.StatueX - AltarX) * 5;
            y = AltarY + Math.Sign(d.StatueY - AltarY) * 5;
        }

        internal static void Landing(DragonInfo d, out float x, out float y)
        {
            x = d.RoomX + Math.Sign(AltarX - d.RoomX) * 12;
            y = d.RoomY + Math.Sign(AltarY - d.RoomY) * 12;
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            if (IsLimbo) return;
            try
            {
                Clock += time.thisTickTimes;
                now = time;
                for (int i = 0; i < jobs.Count; i++)
                {
                    if (jobs[i].Key > Clock) continue;
                    var job = jobs[i].Value;
                    jobs.RemoveAt(i--);
                    job();
                }
                if (!welcomed && Players.Count > 0)
                {
                    welcomed = true;
                    Later(400, () => Say(altar, "Altar of Draconis", Welcome));
                    Later(5400, OpenChoice);
                }
                MoveSouls(time);
                WalkDeathStatue(time);
                if (wyvernStage && !wyvernDead && wyvern != null && wyvern.Owner != this) WyvernGone();
            }
            catch (Exception ex) { log.Error("Lair of Draconis tick", ex); }
        }

        private void MoveSouls(RealmTime time)
        {
            soulAngle += Math.PI / 4 * time.thisTickTimes / 1000.0;
            for (int i = 0; i < 4; i++)
            {
                var s = souls[i];
                if (s == null || s.Owner != this) continue;
                var d = Dragons[i];
                if (i == flying)
                {
                    bool toStatue = Math.Abs(flyX - d.StatueX) < 0.01f && Math.Abs(flyY - d.StatueY) < 0.01f;
                    double dx = flyX - s.X, dy = flyY - s.Y, len = Math.Sqrt(dx * dx + dy * dy);
                    double step = SoulSpeed * time.thisTickTimes / 1000.0, stop = toStatue ? OrbitRadius : 0;
                    if (len - stop > 0.01)
                    {
                        double k = Math.Min(1, step / len), left = len - stop;
                        if (step > left) k = left / len;
                        s.Move(s.X + (float)(dx * k), s.Y + (float)(dy * k));
                        s.UpdateCount++;
                    }
                    else if (toStatue)
                    {
                        flying = -1;
                        orbiting = i;
                        orbitAngle = Math.Atan2(s.Y - d.StatueY, s.X - d.StatueX);
                    }
                    continue;
                }
                if (i == orbiting)
                {
                    orbitAngle += SoulSpeed / OrbitRadius * time.thisTickTimes / 1000.0;
                    s.Move(d.StatueX + (float)(Math.Cos(orbitAngle) * OrbitRadius), d.StatueY + (float)(Math.Sin(orbitAngle) * OrbitRadius));
                    s.UpdateCount++;
                    continue;
                }
                if (Fighting.HasValue && (int)Fighting.Value == i) continue;
                double a = soulAngle + SlotAngle(i);
                s.Move(AltarX + (float)(Math.Cos(a) * 4), AltarY + (float)(Math.Sin(a) * 4));
                s.UpdateCount++;
            }
        }

        private static double SlotAngle(int i)
        {
            switch ((LodDragon)i)
            {
                case LodDragon.Pyyr: return Math.PI;
                case LodDragon.Nikao: return -Math.PI / 2;
                case LodDragon.Limoz: return 0;
                default: return Math.PI / 2;
            }
        }

        private void OpenChoice()
        {
            if (Killed.Count >= 3 || Fighting.HasValue) return;
            stage = "choose";
            Say(altar, "Altar of Draconis", ChooseLine);
            Later(Killed.Count == 0 ? 1400 : 300, () =>
            {
                choosing = true;
                foreach (var d in Dragons)
                {
                    var st = statues[(int)d.Kind];
                    if (st == null || Dead(d.Kind)) continue;
                    st.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                    st.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                }
            });
        }

        internal void StatueBroken(Enemy statue)
        {
            var d = OfStatue(IdOf(statue));
            statue.HP = statue.MaxHP;
            statue.UpdateCount++;
            if (d == null || !choosing || Dead(d.Kind) || Fighting.HasValue) return;
            Choose(d);
        }

        internal void Choose(DragonInfo d)
        {
            choosing = false;
            Fighting = d.Kind;
            stage = "fight " + d.Short;
            foreach (var st in statues)
            {
                if (st == null) continue;
                st.ForceConditionEffect(ConditionEffectIndex.Invulnerable, false);
                st.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            }
            if (Killed.Count < 3) Say(altar, "Altar of Draconis", d.Chosen);
            var chosenStatue = statues[(int)d.Kind];
            if (chosenStatue != null) chosenStatue.SetPresentationStyle("SetAlt2", now);
            teleporter = Add(d.Teleporter, d.StatueX, d.StatueY);
            teleporter.Size = -1;
            teleporter.Name = "Teleporter";
            ushort white = Ground("LOD White Tile");
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++) SetGround((int)d.StatueX + x, (int)d.StatueY + y, white);
            Later(400, () => AddDragon(d));
            Later(200, () =>
            {
                int next = Killed.Count + 2;
                for (int i = 0; i < 4; i++)
                {
                    if (i == (int)d.Kind || Dead((LodDragon)i) || souls[i] == null || souls[i].Owner != this || next > 4) continue;
                    var old = souls[i];
                    souls[i] = Add(Dragons[i].Soul(next), old.X, old.Y);
                    Remove(old);
                }
                flying = (int)d.Kind;
                flyX = d.StatueX;
                flyY = d.StatueY;
            });
            if (Killed.Count == 3)
            {
                foreach (var c in cowardice) Remove(c);
                cowardice.Clear();
            }
        }

        private Entity dragon;

        private void AddDragon(DragonInfo d)
        {
            dragon = Add(d.Dragon, d.RoomX, d.RoomY);
            if (Killed.Count == 3) dragon.Name = d.Fourth;
            ArenaAtBirth(d.Kind);
        }

        internal bool Teleport(Entity portal, out float x, out float y)
        {
            x = y = 0;
            string id = IdOf(portal);
            foreach (var d in Dragons)
            {
                if (id == d.Teleporter) { Landing(d, out x, out y); return true; }
                if (id == d.DeathStatue) { ReturnTile(d, out x, out y); return true; }
            }
            return false;
        }

        internal void Arrived(Player player, Entity portal)
        {
            var d = Dragons.FirstOrDefault(x => x.DeathStatue == IdOf(portal));
            if (d == null || returned.Contains(d.Kind)) return;
            returned.Add(d.Kind);
            Returned(d);
        }

        private readonly HashSet<LodDragon> returned = new HashSet<LodDragon>();

        private void Returned(DragonInfo d)
        {
            int pos = Killed.IndexOf(d.Kind) + 1;
            stage = "returned " + d.Short;
            if (pos < 4) Say(altar, "Altar of Draconis", ReturnLine(pos, d));
            ushort dark = Ground("LOD White Tile Dark"), colour = Ground("LOD " + d.Element + " Tile");
            for (int x = 112; x <= 144; x++)
                for (int y = 111; y <= 143; y++)
                    if (Map[x, y].TileId == colour) SetGround(x, y, dark);
            for (int x = -1; x <= 1; x++)
                for (int y = -1; y <= 1; y++) SetGround((int)d.StatueX + x, (int)d.StatueY + y, dark);
            WhiteSide(d);
            int i = (int)d.Kind;
            float rx, ry;
            ReturnTile(d, out rx, out ry);
            if (orbiting == i) orbiting = -1;
            if (souls[i] != null && souls[i].Owner == this) Flash(souls[i], 0.2f, 10, 0x00FFFFFF);
            flying = i;
            flyX = rx;
            flyY = ry;
            Later(2000, () => SoulToLoot(i));
            if (pos <= 2) Later(6200, OpenChoice);
            else if (pos == 3)
            {
                var last = Dragons.First(x => !Dead(x.Kind));
                Later(6200, () =>
                {
                    Say(altar, "Altar of Draconis", "Your final adversary shall be " + last.Fourth + "!");
                    Later(200, () => Choose(last));
                });
            }
            else
            {
                Later(6500, () => Say(altar, "Altar of Draconis", Freed));
                Later(8100, () => Say(altar, "Altar of Draconis", Consume));
                Later(9750, StartWyvernStage);
            }
        }

        private void WalkDeathStatue(RealmTime time)
        {
            if (walkUntil < 0) return;
            var s = deathStatue;
            if (s == null || s.Owner != this) { walkUntil = -1; return; }
            double dx = walkX - s.X, dy = walkY - s.Y, len = Math.Sqrt(dx * dx + dy * dy);
            double step = StatueWalkSpeed * time.thisTickTimes / 1000.0;
            if (len > 0.01)
            {
                double k = Math.Min(1, step / len);
                s.Move(s.X + (float)(dx * k), s.Y + (float)(dy * k));
                s.UpdateCount++;
            }
            if (len <= step || Clock >= walkUntil) walkUntil = -1;
        }

        private void WhiteSide(DragonInfo d)
        {
            ushort white = Type("LOD White Wall");
            switch (d.Kind)
            {
                case LodDragon.Pyyr: for (int y = HallTop + 1; y < HallBottom; y++) PutObject(HallLeft, y, white); break;
                case LodDragon.Nikao: for (int x = HallLeft + 1; x < HallRight; x++) PutObject(x, HallTop, white); break;
                case LodDragon.Limoz: for (int y = HallTop + 1; y < HallBottom; y++) PutObject(HallRight, y, white); break;
                default: for (int x = HallLeft + 1; x < HallRight; x++) PutObject(x, HallBottom, white); break;
            }
        }

        private void SoulToLoot(int i)
        {
            bool arriving = flying == i;
            if (arriving) flying = -1;
            if (orbiting == i) orbiting = -1;
            var s = souls[i] as Enemy;
            souls[i] = null;
            if (s == null || s.Owner != this) return;
            if (arriving && (Math.Abs(s.X - flyX) > 0.01f || Math.Abs(s.Y - flyY) > 0.01f)) { s.Move(flyX, flyY); s.UpdateCount++; }
            if (counters[i] != null) s.SetDamageCounter(counters[i], s);
            s.Death(now);
        }

        internal void DragonWoke(Enemy e)
        {
        }

        internal void Opening(Enemy e, LodDragon kind)
        {
            var d = Of(kind);
            string line = d.Opening;
            if (Killed.Count > 0)
            {
                string after;
                if (d.After.TryGetValue(Killed[Killed.Count - 1], out after)) line = after;
            }
            Say(e, NameOf(e), line);
        }

        internal static readonly Dictionary<LodDragon, string> DeathLines = new Dictionary<LodDragon, string>
        {
            { LodDragon.Pyyr, "I will fight you until my last breath..." },
            { LodDragon.Nikao, "You know not what you are doing..." },
            { LodDragon.Limoz, "Flee, my servants. I can no longer protect you as you have protected me..." },
            { LodDragon.Feargus, "You will regret this victory, mortals..." }
        };

        internal void DeathLine(Enemy e, LodDragon kind)
        {
            Say(e, NameOf(e), DeathLines[kind]);
            ArenaAtDeathLine(kind);
        }

        internal void DragonDown(Enemy e, RealmTime time)
        {
            var d = Dragons.FirstOrDefault(x => x.Dragon == IdOf(e));
            if (d == null || Dead(d.Kind)) return;
            counters[(int)d.Kind] = e.DamageCounter;
            Killed.Add(d.Kind);
            Fighting = null;
            stage = "dead " + d.Short;
            float x = e.X, y = e.Y;
            Remove(teleporter);
            teleporter = null;
            e.HpFloor = 0;
            e.Death(time);
            if (e.Owner == this) Remove(e);
            dragon = null;
            deathStatue = Add(d.DeathStatue, x, y);
            deathStatue.Size = 180;
            deathStatue.Name = "Teleporter";
            walkX = d.RoomX;
            walkY = d.RoomY;
            walkUntil = Clock + StatueWalkMs;
            var stone = deathStatue;
            Later(1, () => { if (stone.Owner == this) Flash(stone, 0.4f, 1, 0x00E0BB96); });
            for (int step = 1; step <= 4; step++)
            {
                string style = "SetAlt" + step;
                Later(2400 + 200 * (step - 1), () => { if (stone.Owner == this) stone.SetPresentationStyle(style, now); });
            }
            Later(5000, () =>
            {
                if (stone.Owner != this) return;
                stone.SetPresentationStyle("", now);
                stone.SetPresentationStyle("SetAlt4", now);
            });
            if (statues[(int)d.Kind] != null) statues[(int)d.Kind].SetPresentationStyle("", time);
            ArenaAtDeath(d.Kind);
        }

        private void StartWyvernStage()
        {
            stage = "wyvern";
            wyvernStage = true;
            Remove(altar);
            controller = Add("LOD Ivory Controller", AltarX, AltarY);
            for (int x = HallLeft; x <= HallRight; x++)
                for (int y = HallTop; y <= HallBottom; y++)
                    if (x == HallLeft || x == HallRight || y == HallTop || y == HallBottom) PutObject(x, y, 0);
            WyvernRing();
            ushort light = Ground("LOD White Tile"), dark = Ground("LOD White Tile Dark");
            for (int x = 112; x <= 144; x++)
                for (int y = 111; y <= 143; y++)
                {
                    bool band = x == 112 || x == 144 || y == 111 || y == 143 || x == 128 || y == 127
                                || (x <= 114 || x >= 142) && (y <= 113 || y >= 141);
                    if (band && Map[x, y].TileId == dark) SetGround(x, y, light);
                }
            Later(6000, () =>
            {
                ushort[] gone = new[] { "LOD Candelabra", "LOD Table UL", "LOD Table UM", "LOD Table UR", "LOD Table ML", "LOD Table MM",
                    "LOD Table MR", "LOD Table LL", "LOD Table LM", "LOD Table LR" }.Select(Type).ToArray();
                for (int x = 120; x <= 136; x++)
                    for (int y = 119; y <= 135; y++)
                        if (gone.Contains(Map[x, y].ObjType)) PutObject(x, y, 0);
            });
            Later(8210, () =>
            {
                ArenaForWyvern();
                wyvern = Add("LOD Ivory Wyvern", AltarX, AltarY);
                wyvern.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                Later(800, () =>
                {
                    wyvern.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                    Say(wyvern, "Ivory Wyvern", "I owe you much, but I cannot let you leave. These walls will make a fine graveyard for your bones.");
                });
                Later(3800, () =>
                {
                    var four = Fourth.HasValue ? Of(Fourth.Value).Short : "?";
                    Say(wyvern, "Ivory Wyvern", "Thanks to you, I have determined " + four + " to be the mightiest ally!");
                });
                Later(1000, IvoryStatues);
            });
        }

        private readonly Entity[] ivory = new Entity[4];

        private void IvoryStatues()
        {
            foreach (var d in Dragons)
            {
                int i = (int)d.Kind;
                Remove(statues[i]);
                statues[i] = null;
                bool support = Fourth.HasValue && Fourth.Value == d.Kind;
                ivory[i] = Add(support ? d.IvorySupport : d.IvoryStatue, d.StatueX, d.StatueY);
                if (!support) ivory[i].ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            }
        }

        internal IEnumerable<Entity> IvoryGuards
        {
            get { return Dragons.Where(d => !(Fourth.HasValue && Fourth.Value == d.Kind)).Select(d => ivory[(int)d.Kind]).Where(e => e != null); }
        }

        internal void RaiseBarrier()
        {
            foreach (var d in Dragons)
            {
                if (Fourth.HasValue && Fourth.Value == d.Kind) continue;
                var st = ivory[(int)d.Kind] as Enemy;
                if (st == null) continue;
                var dd = d;
                Later(1600, () => Add(dd.IvorySoul, dd.StatueX, dd.StatueY));
                Later(3200, () =>
                {
                    st.HP = st.MaxHP;
                    st.UpdateCount++;
                    st.ForceConditionEffect(ConditionEffectIndex.Invincible, false);
                });
            }
        }

        internal void GuardDown(Enemy statue)
        {
            statue.ForceConditionEffect(ConditionEffectIndex.Invincible, true);
            var d = Dragons.FirstOrDefault(x => x.IvoryStatue == IdOf(statue));
            if (d == null) return;
            RemoveAll(d.IvorySoul);
        }

        internal void ToAltar(Enemy e)
        {
            e.Move(AltarX, AltarY);
            e.UpdateCount++;
        }

        internal void WyvernDying(Enemy e)
        {
            stage = "wyvern dying";
            RemoveAll(Dragons.Select(d => "LOD " + d.Element + " Dragon Orb").ToArray());
            Later(1100, () =>
            {
                ushort gold = Ground("LOD Gold Tile"), wall = Type("LOD Gold Wall"), white = Type("LOD White Wall");
                for (int x = RingLeft; x <= RingRight; x++)
                    for (int y = RingTop; y <= RingBottom; y++)
                    {
                        if (Map[x, y].ObjType == white) PutObject(x, y, wall);
                        else if (x > RingLeft && x < RingRight && y > RingTop && y < RingBottom) SetGround(x, y, gold);
                    }
            });
        }

        private void WyvernGone()
        {
            wyvernDead = true;
            stage = "done";
            Later(200, () =>
            {
                Add("Realm Portal", AltarX, AltarY);
                Remove(controller);
                controller = null;
            });
            Later(1800, () =>
            {
                Add("LOD Ivory Treasure 1", 128.5f, 133.5f);
                Add("LOD Ivory Treasure 2", 128.5f, 121.5f);
                Add("lod Abnormal Treasure Pile", 123.3f, 130.5f);
                Add("lod Golden Loot", 123.3f, 124.5f);
                Add("lod Golden Statue", 133.7f, 130.5f);
                Add("lod Large Golden Loot", 133.7f, 124.5f);
            });
        }

        private void StartAt()
        {
            var names = startAt.ToLowerInvariant() == "all"
                ? Dragons.Select(d => d.Short.ToLowerInvariant()).ToArray()
                : startAt.ToLowerInvariant().Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var n in names)
            {
                var d = Dragons.FirstOrDefault(x => x.Short.ToLowerInvariant() == n);
                if (d == null || Dead(d.Kind)) continue;
                Killed.Add(d.Kind);
                returned.Add(d.Kind);
                if (statues[(int)d.Kind] != null) statues[(int)d.Kind].ForceConditionEffect(ConditionEffectIndex.Invincible, true);
                Remove(souls[(int)d.Kind]);
                souls[(int)d.Kind] = null;
                WhiteSide(d);
            }
            for (int i = 0; i < 4; i++)
            {
                if (souls[i] == null || Killed.Count == 0 || Killed.Count >= 4) continue;
                var old = souls[i];
                souls[i] = Add(Dragons[i].Soul(Killed.Count + 1), old.X, old.Y);
                Remove(old);
            }
            welcomed = true;
            if (Killed.Count == 4) StartWyvernStage();
            else if (Killed.Count == 3)
            {
                var last = Dragons.First(x => !Dead(x.Kind));
                Choose(last);
            }
            else OpenChoice();
        }

        internal string Info()
        {
            var hp = new List<string>();
            if (dragon != null && dragon.Owner == this)
            {
                var e = (Enemy)dragon;
                hp.Add("dragon=" + Of(Fighting.Value).Short + ":" + e.HP + "/" + e.MaxHP + Conds(e));
            }
            if (wyvern != null && wyvern.Owner == this)
            {
                var e = (Enemy)wyvern;
                hp.Add("wyvern=" + e.HP + "/" + e.MaxHP + Conds(e) + (e.HpFloor > 0 ? ":floor" + e.HpFloor : ""));
            }
            string souls = string.Join(",", this.souls.Where(s => s != null && s.Owner == this).Select(s => IdOf(s).Replace("LOD ", "").Replace(" Soul ", "")));
            string ivoryNow = string.Join(",", ivory.Where(s => s != null && s.Owner == this).Select(s => IdOf(s).Replace("LOD ", "").Replace(" Statue", "").Replace(' ', '_')));
            return "LOD stage=" + stage.Replace(' ', '_') + " order=" + string.Join(",", Killed) + " fighting=" + (Fighting.HasValue ? Fighting.Value.ToString() : "-")
                   + " choosing=" + choosing + " souls=" + souls + " statues=" + Statues() + " ivory=" + ivoryNow
                   + " teleporter=" + (teleporter != null && teleporter.Owner == this ? IdOf(teleporter).Replace(" ", "_") : "-")
                   + " death=" + (deathStatue != null && deathStatue.Owner == this ? IdOf(deathStatue).Replace(" ", "_") : "-")
                   + " cowardice=" + cowardice.Count(c => c.Owner == this) + " portal=" + Count("Realm Portal")
                   + " mirrors=" + Count("LOD Mirror Wyvern") + " " + string.Join(" ", hp);
        }

        private string Statues()
        {
            return string.Join(",", Dragons.Select(d =>
            {
                var s = statues[(int)d.Kind];
                if (s == null || s.Owner != this) return d.Short + ":-";
                return d.Short + ":" + (s.HasConditionEffect(ConditionEffects.Invincible) ? "inv" : s.HasConditionEffect(ConditionEffects.Invulnerable) ? "ivl" : "hit");
            }));
        }

        private static string Conds(Entity e)
        {
            var c = new List<string>();
            if (e.HasConditionEffect(ConditionEffects.Invincible)) c.Add("Invincible");
            if (e.HasConditionEffect(ConditionEffects.Invulnerable)) c.Add("Invulnerable");
            if (e.HasConditionEffect(ConditionEffects.Armored)) c.Add("Armored");
            return c.Count > 0 ? ":" + string.Join("+", c) : "";
        }

        internal Entity Statue(LodDragon d) { return statues[(int)d]; }
        internal Entity CurrentDragon { get { return dragon; } }
        internal Entity Wyvern { get { return wyvern; } }
        internal Entity DeathStatueNow { get { return deathStatue; } }
        internal Entity TeleporterNow { get { return teleporter; } }

        partial void PyyrBirth();
        partial void PyyrDeathLine();
        partial void PyyrDeath();
        partial void NikaoBirth();
        partial void NikaoDeathLine();
        partial void NikaoDeath();
        partial void LimozBirth();
        partial void LimozDeathLine();
        partial void LimozDeath();
        partial void FeargusBirth();
        partial void FeargusDeathLine();
        partial void FeargusDeath();
        partial void WyvernArena();
        partial void WyvernRing();

        private void ArenaAtBirth(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrBirth(); break;
                case LodDragon.Nikao: NikaoBirth(); break;
                case LodDragon.Limoz: LimozBirth(); break;
                default: FeargusBirth(); break;
            }
        }

        private void ArenaAtDeathLine(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrDeathLine(); break;
                case LodDragon.Nikao: NikaoDeathLine(); break;
                case LodDragon.Limoz: LimozDeathLine(); break;
                default: FeargusDeathLine(); break;
            }
        }

        private void ArenaAtDeath(LodDragon kind)
        {
            switch (kind)
            {
                case LodDragon.Pyyr: PyyrDeath(); break;
                case LodDragon.Nikao: NikaoDeath(); break;
                case LodDragon.Limoz: LimozDeath(); break;
                default: FeargusDeath(); break;
            }
        }

        private void ArenaForWyvern() { WyvernArena(); }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
