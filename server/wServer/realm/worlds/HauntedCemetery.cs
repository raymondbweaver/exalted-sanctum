using System.Collections.Generic;
using System.Linq;
using wServer.networking;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public class HauntedCemetery : World
    {
        public const string MAP = "wServer.realm.worlds.hauntedcemetery.jm";

        internal class Arena
        {
            public string Name, Anchor, Teleporter;
            public float X, Y;
            public float[][] Gates;
            public string[] Smalls, Larges;
            public StageBoss[] Bosses;
        }

        internal class StageBoss
        {
            public string Id, Short, Taunt, After;
            public int Gate;
        }

        private const string G = "Haunted Cemetery Gates ", R = "Haunted Cemetery Graves ";

        private static readonly string[][] Shapes =
        {
            new[] { "s", "s", "s", "l" },
            new[] { "s", "l", "s", "ss" },
            new[] { "ll", "s", "ss", "s" },
            new[] { "s", "ss", "ll", "ss" },
        };

        internal static string[][] DrawWave(Arena arena, int wave, System.Random random)
        {
            return Shapes[wave - 1].Select(gate => gate.Select(c => c == 'l' ? arena.Larges[random.Next(arena.Larges.Length)]
                : arena.Smalls[random.Next(arena.Smalls.Length)]).ToArray()).ToArray();
        }

        internal static readonly Arena Gates = new Arena
        {
            Name = "Gates", Anchor = "Haunted Cemetery Gates Anchor", Teleporter = "Haunted Cemetery Gates Teleporter",
            X = 64, Y = 100,
            Gates = new[] { new[] { 72f, 100f }, new[] { 64f, 108f }, new[] { 56f, 100f }, new[] { 64f, 92f } },
            Smalls = new[] { G + "Small Blue Ghost", G + "Small White Ghost", G + "Small Gray Ghost", G + "Small Werewolf", G + "Small Skeleton" },
            Larges = new[] { G + "Large Pathfinder", G + "Large Troll", G + "Large Werewolf", G + "Large Possessed Child" },
            Bosses = new[]
            {
                new StageBoss
                {
                    Id = "Haunted Cemetery Boss Bride", Short = "bride", Gate = 1,
                    Taunt = "This ghastly bride has returned from her grave to cut you down!",
                    After = "Our warriors will be the ones enjoying a honeymoon over this! Proceed north for the next challenge...",
                },
                new StageBoss
                {
                    Id = "Haunted Cemetery Boss Troll", Short = "troll", Gate = 3,
                    Taunt = "This terrifying troll will send you spores and shivers all over!",
                    After = "Looks like the Matriarch wasn't tough enough for you! Proceed north for the next challenge...",
                },
            },
        };

        internal static readonly Arena Graves = new Arena
        {
            Name = "Graves", Anchor = "Haunted Cemetery Graves Anchor", Teleporter = "Haunted Cemetery Graves Teleporter",
            X = 64, Y = 65,
            Gates = new[] { new[] { 73f, 65f }, new[] { 64f, 74f }, new[] { 55f, 65f }, new[] { 64f, 56f } },
            Smalls = new[] { R + "Small Mage", R + "Small Spider", R + "Small Vampire", R + "Small Archer" },
            Larges = new[] { R + "Large Mummy", R + "Large Brawler", R + "Large Warrior" },
            Bosses = new[]
            {
                new StageBoss
                {
                    Id = "Haunted Cemetery Boss Pumpkin", Short = "pumpkin", Gate = 1,
                    Taunt = "The king of pumpkins and jack-o-lanterns alike has arrived to carve you a permanent impression!",
                    After = "I'm not looking forward to carving yet another pumpkin... Find your way north to the Mausoleum.",
                },
                new StageBoss
                {
                    Id = "Haunted Cemetery Boss Caretaker", Short = "caretaker", Gate = 3,
                    Taunt = "Once you've been trampled, my Grave Caretaker shall tend to your souls and bodies. If that sounds pleasant to you, now would be a great time to die.",
                    After = "With the caretaker out of commission, upkeep will be more difficult in the coming days... Proceed north!",
                },
            },
        };

        internal static StageBoss FindBoss(string name, out Arena arena)
        {
            foreach (var a in new[] { Gates, Graves })
                foreach (var b in a.Bosses)
                    if (b.Short == name) { arena = a; return b; }
            arena = null;
            return null;
        }

        internal static StageBoss Draw(Arena arena, System.Random random)
        {
            return arena.Bosses[random.Next(arena.Bosses.Length)];
        }

        internal const float MausoleumX = 64, MausoleumY = 28;
        internal const string Skuld = "Haunted Cemetery Boss Skuld";

        private static readonly int RiseMs = 1400;
        private const int Rise1Ms = 200, Rise2Ms = 400, StandMs = 600, PopMs = 1600, GraveMs = 2200;
        internal const int WaveIntervalMs = 20000;
        private static readonly int SkuldMs = 4800;

        public HauntedCemetery()
        {
            Name = "Haunted Cemetery";
            SetMusic("Cadaver");
            Background = 0;
            AllowTeleport = false;
            SetRemovalMS(60 * 1000);
        }

        internal Arena Stage { get; private set; }
        internal int Wave { get; private set; }
        internal int WaveMs { get { return waveClock; } }
        internal bool InMausoleum { get; private set; }
        internal bool SkuldDone { get; private set; }
        internal StageBoss Boss { get; private set; }

        private readonly Dictionary<string, StageBoss> forced = new Dictionary<string, StageBoss>();
        private static System.Random draws => wServer.logic.Behavior.Random;

        internal void Force(Arena arena, StageBoss boss)
        {
            forced[arena.Name] = boss;
        }

        internal StageBoss Forced(Arena arena)
        {
            StageBoss b;
            return forced.TryGetValue(arena.Name, out b) ? b : null;
        }

        private readonly List<Entity> large = new List<Entity>();
        private readonly List<KeyValuePair<Entity, int>> graves = new List<KeyValuePair<Entity, int>>();
        private int riseClock, waveClock, skuldClock = -1;
        private string[][] rising;
        private Entity anchor, skuld;

        protected override void Init()
        {
            LoadMap(MAP, MapType.Json);
            anchor = AddAnchor(Gates.Anchor, Gates.X, Gates.Y);
            Add("Haunted Cemetery Gates Statue Left", 60.5f, 90.5f);
            Add("Haunted Cemetery Gates Statue Right", 67.5f, 90.5f);
            Add("Portal of Cowardice", 64f, 109f);
        }

        public override World GetInstance(Client Client)
        {
            return Manager.AddWorld(new HauntedCemetery());
        }

        internal void Ready(Entity host)
        {
            var arena = host.ObjectDesc.ObjectId == Graves.Anchor ? Graves : Gates;
            if (Stage == arena && Wave > 0) return;
            Stage = arena;
            anchor = host;
            StartWave(1);
        }

        private void StartWave(int n)
        {
            Wave = n;
            large.Clear();
            if (n <= 4)
            {
                lock (draws) rising = DrawWave(Stage, n, draws);
                for (int g = 0; g < 4; g++)
                    if (rising[g].Length > 0) AddGrave(Stage.Gates[g][0], Stage.Gates[g][1]);
            }
            else
            {
                lock (draws) Boss = Forced(Stage) ?? Draw(Stage, draws);
                Say(anchor, Boss.Taunt);
                rising = new string[4][];
                for (int g = 0; g < 4; g++) rising[g] = g == Boss.Gate ? new[] { Boss.Id } : new string[0];
                AddGrave(Stage.Gates[Boss.Gate][0], Stage.Gates[Boss.Gate][1]);
            }
            riseClock = RiseMs;
            waveClock = 0;
        }

        private void AddGrave(float x, float y)
        {
            graves.Add(new KeyValuePair<Entity, int>(Add("Haunted Cemetery Spawn Animation", x, y), 0));
        }

        private void TickGraves(RealmTime time)
        {
            for (int i = graves.Count - 1; i >= 0; i--)
            {
                var e = graves[i].Key;
                int was = graves[i].Value, now = was + time.thisTickTimes;
                graves[i] = new KeyValuePair<Entity, int>(e, now);
                if (e.Owner == null) { graves.RemoveAt(i); continue; }
                if (was < Rise1Ms && now >= Rise1Ms) e.SetPresentationStyle("Rise1", time);
                if (was < Rise2Ms && now >= Rise2Ms)
                {
                    e.SetPresentationStyle("Rise2", time);
                    BroadcastPacket(new ShowEffectPacket
                    {
                        EffectType = EffectType.Flashing,
                        PosA = new Position { X = 1, Y = 1 },
                        TargetId = e.Id,
                        Color = new ARGB(0xffa9d1a9)
                    }, null);
                }
                if (was < StandMs && now >= StandMs) e.SetPresentationStyle("Stand", time);
                if (was < PopMs && now >= PopMs) e.SetPresentationStyle("Pop", time);
                if (now >= GraveMs) { LeaveWorld(e); graves.RemoveAt(i); }
            }
        }

        public override void Tick(RealmTime time)
        {
            base.Tick(time);
            TickGraves(time);
            if (Wave >= 1 && Wave <= 4) waveClock += time.thisTickTimes;
            if (rising != null)
            {
                riseClock -= time.thisTickTimes;
                if (riseClock <= 0)
                {
                    for (int g = 0; g < 4; g++)
                        foreach (var name in rising[g])
                        {
                            var e = Add(name, Stage.Gates[g][0], Stage.Gates[g][1]);
                            if (name.Contains(" Large ")) large.Add(e);
                        }
                    rising = null;
                    if (anchor != null && anchor.Owner != null) BroadcastPacket(new PlaySoundPacket { OwnerId = anchor.Id, SoundId = 0 }, null);
                }
            }
            else if (Stage != null && Wave >= 1 && Wave <= 4 && large.Count > 0 && large.All(e => e.Owner == null))
                StartWave(Wave + 1);
            else if (Stage != null && Wave >= 1 && Wave <= 4 && waveClock >= WaveIntervalMs)
                StartWave(Wave + 1);
            if (skuldClock > 0)
            {
                skuldClock -= time.thisTickTimes;
                if (skuldClock <= 0) skuld = Add(Skuld, MausoleumX, MausoleumY);
            }
        }

        internal void BossDied(Entity boss)
        {
            if (Stage == null || Wave != 5 || Boss == null || boss.ObjectDesc.ObjectId != Boss.Id) return;
            Wave = 6;
            Say(anchor, Boss.After);
            var north = Stage.Gates[3];
            Add(Stage.Teleporter, north[0], north[1]);
            var ring = Add("Haunted Cemetery Teleporter Animation", north[0] - 0.5f, north[1] - 0.5f);
            Timers.Add(new WorldTimer(200, (w, t) => ring.SetPresentationStyle("appear", t)));
            Timers.Add(new WorldTimer(800, (w, t) => ring.SetPresentationStyle("hold", t)));
        }

        internal bool Teleport(Entity teleporter, out float x, out float y)
        {
            x = y = 0;
            var id = teleporter.ObjectDesc == null ? Manager.GameData.ObjectTypeToId[teleporter.ObjectType] : teleporter.ObjectDesc.ObjectId;
            if (id == Gates.Teleporter)
            {
                x = Graves.X; y = Graves.Y;
                if (!StaticObjects.Values.Concat<Entity>(Enemies.Values).Any(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId == Graves.Anchor))
                {
                    LeaveAnchor(Gates.Anchor);
                    anchor = AddAnchor(Graves.Anchor, Graves.X, Graves.Y);
                    Wave = 0;
                }
                return true;
            }
            if (id == Graves.Teleporter)
            {
                x = MausoleumX; y = MausoleumY;
                if (!InMausoleum)
                {
                    InMausoleum = true;
                    LeaveAnchor(Graves.Anchor);
                    AddAnchor("Haunted Cemetery Mausoleum Anchor", MausoleumX, MausoleumY);
                    skuldClock = SkuldMs;
                }
                return true;
            }
            return false;
        }

        private void LeaveAnchor(string id)
        {
            foreach (var e in StaticObjects.Values.Concat<Entity>(Enemies.Values)
                .Where(e => e.ObjectDesc != null && (e.ObjectDesc.ObjectId == id || e.ObjectDesc.ObjectId == "Haunted Cemetery Teleporter Animation")).ToList())
                LeaveWorld(e);
        }

        internal void SkuldYielded()
        {
            if (SkuldDone) return;
            SkuldDone = true;
            Add("Realm Portal", MausoleumX, MausoleumY);
        }

        internal void ClearSkuldHelpers()
        {
            foreach (var e in Enemies.Values.Where(e => e.ObjectDesc != null && e.ObjectDesc.ObjectId.StartsWith("Haunted Cemetery Boss Skuld ")).ToList())
                LeaveWorld(e);
        }

        internal Entity SkuldEntity { get { return skuld; } }

        internal static void Say(Entity host, string text)
        {
            if (host == null || host.Owner == null) return;
            host.Owner.BroadcastPacket(new TextPacket
            {
                Name = "#" + (host.ObjectDesc.DisplayId ?? host.ObjectDesc.ObjectId),
                ObjectId = host.Id,
                Stars = -1,
                BubbleTime = 5,
                Recipient = "",
                Text = text,
                CleanText = ""
            }, null);
        }

        private Entity AddAnchor(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.SetPresentationStyle("gone", Manager.Logic == null ? default(RealmTime) : Manager.Logic.globalTime);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }

        internal Entity Add(string name, float x, float y)
        {
            Entity e = Entity.Resolve(Manager, name);
            e.Move(x, y);
            EnterWorld(e);
            return e;
        }
    }
}
// Last modified by raymond at 3:30 PM EST December 21st, 2026
