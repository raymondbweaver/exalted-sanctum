using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ExaltedSanctum.Game
{
    public sealed class WorldObject
    {
        public int Id;
        public int Type;
        public ObjectInfo Info;
        public string Name = "";
        public string Guild = "";
        public GameObject Go;
        public SpriteRenderer Renderer, Shadow;
        public Sprite Shown;
        public int ShownSunk;
        public float SinkDepth;
        public SpriteRenderer Glow;
        public int GlowColor = -1;
        public bool LookApplied;
        public int ShownMerchandise = -1;
        public int ShownTex1, ShownTex2, ShownSkin = -1;
        public int ShownAlt;
        public bool ClearPicture;
        public int HexSkin;
        public bool StasisGrey;
        public int ShownStyle;
        public int StyleAlt = -1;
        public string StyleArcane;
        public string DungeonMods;
        public bool StyleOffMap;
        public AnimDef StyleAnim;
        public int StyleAnimPlays;
        public int StyleAnimPeriodMs, StyleAnimStartMs;
        public int ConnectShape = -1;

        public sealed class AnimState
        {
            public int[] Next;
            public int Running = -1, FrameId, FrameStart;
            public TextureRef Frame;
            public bool HasFrame;
        }
        public AnimState Frames;
        public Sprite BaseSprite;
        public float Born;
        public float EffectClock;
        public bool EffectStarted;
        public float EffectAge;
        public float HealingClock;

        public CharAnim Anim;
        public Vector2 LastPos;
        public float LastMoveTime = -10f, MoveLen, MoveAngle, Facing, AttackAngle;
        public int AttackStartMs = -100000, AttackHoldUntilMs = -100000;
        public int Sector = -1;
        public Vector2 MoveVec;

        public void HoldAttack()
        {
            AttackHoldUntilMs = (int)(Time.time * 1000f) + 150;
        }

        public int AttackPeriodMs = CharAnim.EnemyAttackMs;
        public float WalkPeriodMs;
        public float Alpha = 1f;
        public bool HallTint;
        public Sprite HallSprite;
        public float HallNext;
        public Color ColorFlashColor;
        public float ColorFlashPeriod, ColorFlashStart, ColorFlashEnd;
        public bool ColorFlashing;
        public bool ColorFlashBlink;
        public int Shocks;
        public bool ShockShown;
        public int StyleShown;
        public bool GreyShown;
        public bool IsSelf;
        public float AppearStart = -1f;
        public ExaltedSanctum.Protocol.EntranceDef Entrance;
        public float EntranceStart;
        public float ShopNext;
        public int ShopCycle;

        public void SetAttack(float angle, int periodMs = 0)
        {
            AttackAngle = angle;
            int now = (int)(Time.time * 1000f);
            int gap = now - AttackStartMs;
            if (periodMs > 0) AttackPeriodMs = periodMs;
            else if (Info != null && Info.IsPlayer) AttackPeriodMs = gap > 0 && gap < 2500 ? gap : CharAnim.EnemyAttackMs;
            else AttackPeriodMs = CharAnim.EnemyAttackMs;
            AttackStartMs = now;
        }
        public bool Flat;
        public bool Culled;
        internal int CullSlot = -1;
        internal long CullCell;
        internal Vector3 PlacedAt = new Vector3(float.NaN, 0f, 0f), ShadowAt = new Vector3(float.NaN, 0f, 0f);
        internal float PlacedScale = float.NaN, PlacedYaw = float.NaN;
        internal int PlacedOrder = int.MinValue;
        internal int LookVersion, StillSeen = -1;
        internal Vector3 StillAt;
        internal bool StillShadows;
        internal float StillStep;
        internal sbyte ShadowOn = -1, BodyOn = -1;
        internal WorldView StillCurrent;
        public bool Dead;
        public bool Unseen;
        public SpriteRenderer[] Faces;
        public ModelData Model;
        public Color ShadowBase = Color.black;
        public MeshRenderer ModelRenderer;
        public Vector2 Position;
        public Dictionary<StatsType, int> Stats;
        public WorldObject() : this(0) { }
        public WorldObject(int stats) { Stats = new Dictionary<StatsType, int>(stats); }
        public bool SellsNothing { get { return Info != null && Info.Class == "Merchant" && !Stats.ContainsKey(StatsType.MerchantMerchandiseType); } }
        public int[] QuickCounts { get { return quickCounts ?? (quickCounts = new int[3]); } }
        private int[] quickCounts;
        public ItemDataInfo[] ItemData;
        public string[] ItemDataRaw;

        private readonly TickMotion motion = new TickMotion();
        public static int LastTickId = -1;
        public static int FrameMs;

        public void OnTick(Vector2 target, int tickMs, int tickId, int lastTickId, int nowMs)
        {
            if (Culled)
            {
                var from = MapPosition;
                mapSpan = Mathf.Clamp(Time.time - mapAt, 0.1f, 0.5f);
                mapAt = Time.time;
                mapFrom = (target - from).sqrMagnitude > 64f ? target : from;
                motion.Snap(target.x, target.y); Position = target;
                return;
            }
            motion.X = Position.x; motion.Y = Position.y;
            motion.OnTick(target.x, target.y, tickMs, tickId, lastTickId, nowMs);
            Position = new Vector2(motion.X, motion.Y);
        }

        private Vector2 mapFrom;
        private float mapAt = -10f, mapSpan = 0.1f;
        public Vector2 MapPosition
        {
            get
            {
                float t = (Time.time - mapAt) / mapSpan;
                return !Culled || t >= 1f ? Position : Vector2.Lerp(mapFrom, Position, t);
            }
        }

        public void Snap(Vector2 p) { Position = p; mapAt = -10f; motion.Snap(p.x, p.y); }

        public bool Settle()
        {
            if (!motion.Settle()) return false;
            Position = new Vector2(motion.X, motion.Y);
            return true;
        }

        public void Step()
        {
            if (!motion.Moving) return;
            motion.Step(FrameMs, LastTickId);
            Position = new Vector2(motion.X, motion.Y);
        }
    }

    public sealed partial class WorldView
    {
        private const int PixelsPerTile = 48;

        private readonly SheetLibrary sheets;
        private readonly GameData data;
        private readonly Transform root;
        private readonly Tilemap tilemap;
        private readonly Tilemap animTilemap;
        private readonly Material animMaterial;
        private readonly Dictionary<long, int> groundAt = new Dictionary<long, int>();
        private readonly HashSet<long> blocked = new HashSet<long>();
        private readonly Dictionary<long, int> staticBlockers = new Dictionary<long, int>();
        private readonly HashSet<long> fullOccupied = new HashSet<long>();
        private readonly Dictionary<long, int> shotStops = new Dictionary<long, int>();
        private readonly Dictionary<long, string> namedCover = new Dictionary<long, string>();
        private readonly HashSet<long> wallTiles = new HashSet<long>();
        private readonly Dictionary<long, WorldObject> joinedWalls = new Dictionary<long, WorldObject>();
        private readonly HashSet<long> rejoin = new HashSet<long>();
        private readonly HashSet<long> noSink = new HashSet<long>();
        private readonly Weather weather;
        private readonly Dictionary<int, WorldObject> objects = new Dictionary<int, WorldObject>();

        private readonly List<WorldObject> near = new List<WorldObject>();
        private float nextCull;
        private Vector2 cullCenter;
        private const float ShowRadius = 30f, HideRadius = 34f, TeleportCull = 8f;

        public List<WorldObject> Objects { get { return near; } }

        private readonly List<WorldObject> players = new List<WorldObject>();
        public List<WorldObject> Players { get { return players; } }
        private readonly List<WorldObject> beacons = new List<WorldObject>();
        public List<WorldObject> Beacons { get { return beacons; } }

        private static void SetShown(WorldObject o, bool on)
        {
            if (o.Go != null) o.Go.SetActive(on);
            if (o.Shadow != null) o.Shadow.gameObject.SetActive(on);
        }

        public void SetDead(WorldObject o, bool dead)
        {
            if (o.Dead == dead) return;
            o.Dead = dead;
            if (!o.Culled) SetShown(o, !dead && !o.Unseen);
        }

        private void Cull(Vector2 center)
        {
            cullCenter = center;
            float show = ShowRadius * ShowRadius, hide = HideRadius * HideRadius;
            bool refreshWalls = false;
            long began = System.Diagnostics.Stopwatch.GetTimestamp(), budget = (long)(System.Math.Max(DrainBudgetMs, GroundBudgetMs) * System.Diagnostics.Stopwatch.Frequency / 1000.0);
            buildsLeft = false;
            toBuild.Clear();
            long hiding = 0;
            long spent = CullScan ? 0 : System.Math.Min(frameTicks, budget - budget / 4);
            bool hidesWait = !CullScan && frameTicks > budget / 2;
            cullShown.Clear();
            if (CullScan) foreach (var o in objects.Values) cullShown.Add(o);
            else { cullShown.AddRange(near); CulledNear(center); cullShown.AddRange(cullNear); cullNear.Clear(); }
            near.Clear();
            for (int i = 0; i < cullShown.Count; i++)
            {
                var o = cullShown[i];
                float d = (o.Position - center).sqrMagnitude;
                if (o.Culled)
                {
                    if (d > show) continue;
                    if (o.Go == null && !GroundAtOnce) { toBuild.Add(new ToBuild { D = d, O = o }); continue; }
                    if (o.Go == null) BuildWaiting(o);
                    SetCulled(o, false); SetShown(o, !o.Dead && !o.Unseen);
                    if (o.Flat) refreshWalls = true;
                }
                else if (d > hide && o.Go != null)
                {
                    if (o.Settle() && (o.Position - center).sqrMagnitude <= hide) { near.Add(o); continue; }
                    if (!GroundAtOnce && (hidesWait || hiding > budget / 2)) buildsLeft = true;
                    else
                    {
                        long hideAt = System.Diagnostics.Stopwatch.GetTimestamp();
                        SetCulled(o, true); SetShown(o, false);
                        hiding += System.Diagnostics.Stopwatch.GetTimestamp() - hideAt;
                        continue;
                    }
                }
                near.Add(o);
            }
            cullShown.Clear();
            if (toBuild.Count > 1) toBuild.Sort(ToBuild.Nearest);
            began = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < toBuild.Count; i++)
            {
                if (i > 0 && System.Diagnostics.Stopwatch.GetTimestamp() - began + spent > budget) { buildsLeft = true; break; }
                var o = toBuild[i].O;
                BuildWaiting(o);
                SetCulled(o, false); SetShown(o, !o.Dead && !o.Unseen);
                if (o.Flat) refreshWalls = true;
                near.Add(o);
            }
            toBuild.Clear();
            arrived.Clear();
            if (refreshWalls) wallsDirty = true;
        }

        private readonly List<WorldObject> arrived = new List<WorldObject>();

        private void BuildArrived(Vector2 center)
        {
            long began = System.Diagnostics.Stopwatch.GetTimestamp(), budget = (long)(System.Math.Max(DrainBudgetMs, GroundBudgetMs) * System.Diagnostics.Stopwatch.Frequency / 1000.0);
            toBuild.Clear();
            float show = ShowRadius * ShowRadius;
            for (int i = 0; i < arrived.Count; i++)
            {
                var o = arrived[i];
                WorldObject now;
                if (o.Go != null || !o.Culled || !objects.TryGetValue(o.Id, out now) || now != o) continue;
                float d = (o.Position - center).sqrMagnitude;
                if (d <= show) toBuild.Add(new ToBuild { D = d, O = o });
            }
            arrived.Clear();
            if (toBuild.Count > 1) toBuild.Sort(ToBuild.Nearest);
            bool refreshWalls = false;
            for (int i = 0; i < toBuild.Count; i++)
            {
                var o = toBuild[i].O;
                if (i > 0 && System.Diagnostics.Stopwatch.GetTimestamp() - began + (CullScan ? 0 : System.Math.Min(frameTicks, budget - budget / 4)) > budget) { arrived.Add(o); continue; }
                BuildWaiting(o);
                SetCulled(o, false); SetShown(o, !o.Dead && !o.Unseen);
                if (o.Flat) refreshWalls = true;
                near.Add(o);
            }
            toBuild.Clear();
            if (refreshWalls) wallsDirty = true;
        }
        private bool buildsLeft;
        private int builtFrame = -1;
        private long frameTicks;

        private struct ToBuild
        {
            public float D; public WorldObject O;
            public static readonly IComparer<ToBuild> Nearest = new ByDistance();
            private sealed class ByDistance : IComparer<ToBuild> { public int Compare(ToBuild a, ToBuild b) { return a.D.CompareTo(b.D); } }
        }
        private readonly List<ToBuild> toBuild = new List<ToBuild>();

        private void BuildWaiting(WorldObject o)
        {
            BuildView(o); UpdateLook(o);
            if (o.Info != null && o.Info.IsConnectedShape && o.ModelRenderer != null) JoinWall(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
        }
        public int TileCount { get { return groundAt.Count; } }
        public int ObjectCount { get { return objects.Count; } }
        public int NearCount { get { return near.Count; } }

        public WorldView(SheetLibrary sheets, GameData data)
        {
            Current = this;
            this.sheets = sheets;
            this.data = data;
            root = new GameObject("World").transform;
            var gridGo = new GameObject("Ground");
            gridGo.transform.SetParent(root, false);
            gridGo.AddComponent<Grid>();
            tilemap = gridGo.AddComponent<Tilemap>();
            var tr = gridGo.AddComponent<TilemapRenderer>();
            tr.sortingOrder = GroundOrder;
            groundRenderer = tr;
            var animGo = new GameObject("Animated ground");
            animGo.transform.SetParent(gridGo.transform, false);
            animTilemap = animGo.AddComponent<Tilemap>();
            var ar = animGo.AddComponent<TilemapRenderer>();
            ar.sortingOrder = GroundOrder;
            animRenderer = ar;
            GroundChunks();
            animMaterial = new Material(Resources.Load<Shader>("AnimatedGround"));
            animMaterial.SetVectorArray(AnimOffsetsId, animOffsets);
            ar.sharedMaterial = animMaterial;
            weather = new Weather(sheets, data, root);
            SpriteNoise.Bind();
            Fx = new Particles(sheets, root, data);
        }

        private static float ObjectScale(WorldObject o) { return SizePercent(o) / 100f; }

        public const string SetSkinsOption = "setSkins";

        public static bool SetLookHidden(WorldObject o)
        {
            int skin; ObjectInfo worn;
            return Current != null && o.Stats.TryGetValue(StatsType.Skin, out skin) && skin > 0 && Current.data.Objects.TryGetValue(skin, out worn)
                && worn.SetSkin && !Options.Bool(SetSkinsOption, true);
        }

        internal static int SetSkinBursts;

        public void RefreshLooks()
        {
            foreach (var o in objects.Values) { o.ShownSkin = int.MinValue; UpdateLook(o); }
        }

        public static float SpriteHeight(WorldObject o)
        {
            if (o.Renderer == null || o.Renderer.sprite == null) return 0.8f;
            if (o.Shown != null) return (o.Renderer.sprite.bounds.max.y - Pad / 8f) * o.Go.transform.localScale.y;
            return o.Renderer.sprite.bounds.size.y * o.Go.transform.localScale.y;
        }

        private static readonly Vector2[] SideNormals = { new Vector2(0, -1), new Vector2(1, 0), new Vector2(0, 1), new Vector2(-1, 0) };
        private readonly List<WorldObject> walls = new List<WorldObject>();
        private readonly List<WorldObject> models = new List<WorldObject>();

        private static long Key(int x, int y) { return ((long)x << 32) ^ (uint)y; }
        private static int KeyX(long key) { return (int)(key >> 32); }
        private static int KeyY(long key) { return (int)(uint)key; }

        public static Vector3 ToWorld(Vector2 server) { return new Vector3(server.x, -server.y, 0f); }

        public Texture2D MiniTex;
        public int MapW, MapH;
        private Unity.Collections.NativeArray<Color32> mini;
        private bool hasMini;
        private const byte MiniSeenBit = 0x80, MiniSentBit = 0x40;
        private byte[] miniState;
        private bool miniDirty;
        private float miniApplied;
        private readonly Dictionary<int, Color32> groundColors = new Dictionary<int, Color32>();
        private readonly Dictionary<int, Color> objectColors = new Dictionary<int, Color>();

        public void BeginMap(int width, int height)
        {
            if (MiniTex != null) Object.Destroy(MiniTex);
            MapW = width; MapH = height;
            miniState = new byte[width * height];
            MiniTex = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            mini = MiniTex.GetPixelData<Color32>(0);
            hasMini = true;
            for (int i = 0; i < mini.Length; i++) mini[i] = default(Color32);
            MiniTex.Apply();
            miniDirty = false;
            miniBlocksX = (width + MiniBlock - 1) / MiniBlock;
            miniBlockDirty = new bool[miniBlocksX * ((height + MiniBlock - 1) / MiniBlock)];
            miniDirtyBlocks.Clear();
            miniNearStale = true; MiniNearRect = default(Rect);
        }

        public void Clear()
        {
            tilemap.ClearAllTiles();
            animTilemap.ClearAllTiles(); animatedSet.Clear();
            ClearTops();
            ResetWindow();
            nextCull = 0f;
            groundAt.Clear();
            blocked.Clear(); staticBlockers.Clear(); fullOccupied.Clear(); shotStops.Clear(); namedCover.Clear();
            wallTiles.Clear(); joinedWalls.Clear(); rejoin.Clear(); noSink.Clear();
            weather.Clear();
            walls.Clear(); models.Clear(); Fx.Clear(); keptWalls.Clear();
            ClearSight();
            foreach (var o in objects.Values)
            {
                if (o.Model != null && o.Model.OwnMesh) Object.Destroy(o.Model.Mesh);
                if (o.Go != null) Object.Destroy(o.Go);
                if (o.Shadow != null) Object.Destroy(o.Shadow.gameObject);
            }
            objects.Clear();
            near.Clear(); arrived.Clear(); ClearCullIndex();
            players.Clear();
            beacons.Clear();
        }

        public void Destroy() { Object.Destroy(root.gameObject); }

        public void SetWeather(int id, int background) { weather.Set(id, background); }

        public const int MapSightRadius = 25, MapSeenRadius = 15;
        public const string WideViewOption = "wideFieldOfView";

        private static readonly Color32[] SightGreys =
        {
            new Color32(0xCD, 0xCD, 0xCD, 255), new Color32(0xBE, 0xBE, 0xBE, 255), new Color32(0xAF, 0xAF, 0xAF, 255),
            new Color32(0xA0, 0xA0, 0xA0, 255), new Color32(0x91, 0x91, 0x91, 255), new Color32(0x82, 0x82, 0x82, 255),
            new Color32(0x73, 0x73, 0x73, 255), new Color32(0x64, 0x64, 0x64, 255), new Color32(0x55, 0x55, 0x55, 255),
            new Color32(0x46, 0x46, 0x46, 255), new Color32(0x37, 0x37, 0x37, 255),
        };
        private static readonly Color32 SightPlain = new Color32(255, 255, 255, 255), SightHidden = new Color32(0, 0, 0, 0);

        public static void SightRadii(bool wide, out float r1, out float r2)
        {
            if (wide)
            {
                int r = Mathf.Max(Mathf.Clamp(MapSightRadius, 10, 25), ViewRadiusNeeded());
                r1 = r; r2 = r + 5f;
                return;
            }
            r1 = Mathf.Sqrt(6f * 6f + 6f * 6f) + 1f;
            float w = UnityEngine.Screen.width * 1.1f / 100f, h = UnityEngine.Screen.height / 100f;
            r2 = Mathf.Max(r1, Mathf.Min(MapSightRadius, Mathf.Sqrt(w * w + h * h) + 1f));
        }

        public static Color32 SightGrey(bool wide, float d, float r1) { return SightGreys[SightLevel(wide, d, r1)]; }

        private static int SightLevel(bool wide, float d, float r1)
        {
            float over = d - r1;
            int level = wide ? (int)(over * over) + 1 : (int)over;
            return Mathf.Clamp(level, 0, SightGreys.Length - 1);
        }

        private static bool Same(Color32 a, Color32 b) { return a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a; }

        public GroundInfo GroundAt(float serverX, float serverY)
        {
            int ground; GroundInfo g;
            if (!groundAt.TryGetValue(Key(Mathf.FloorToInt(serverX), Mathf.FloorToInt(serverY)), out ground)) return null;
            return data.Grounds.TryGetValue(ground, out g) ? g : null;
        }

        public Vector2 MovePlayer(Vector2 from, Vector2 to)
        {
            float nx, ny;
            if (walkableAt == null) { walkableAt = (x, y) => IsWalkable(x, y); fullOccupyAt = IsFullOccupy; }
            PlayerMove.Move(walkableAt, fullOccupyAt, from.x, from.y, to.x, to.y, out nx, out ny);
            return new Vector2(nx, ny);
        }
        private System.Func<int, int, bool> walkableAt, fullOccupyAt;

        public bool IsFullOccupy(int x, int y)
        {
            int ground;
            if (!groundAt.TryGetValue(Key(x, y), out ground) || ground == EmptyGround) return true;
            return fullOccupied.Contains(Key(x, y));
        }

        public bool IsWalkable(float serverX, float serverY)
        {
            int x = Mathf.FloorToInt(serverX), y = Mathf.FloorToInt(serverY);
            int ground;
            if (!groundAt.TryGetValue(Key(x, y), out ground)) return false;
            GroundInfo g;
            if (data.Grounds.TryGetValue(ground, out g) && g.NoWalk) return false;
            return !blocked.Contains(Key(x, y));
        }

        public WorldObject FindPlayerNamed(string name)
        {
            foreach (var o in objects.Values)
                if (o.Info != null && o.Info.IsPlayer && string.Equals(o.Name, name, System.StringComparison.OrdinalIgnoreCase)) return o;
            return null;
        }

        public Sprite PictureOfInfo(ObjectInfo info)
        {
            return info != null && info.Texture.IsValid ? sheets.Picture(info) : null;
        }

        public WorldObject Find(int id)
        {
            WorldObject o;
            return objects.TryGetValue(id, out o) ? o : null;
        }

        public WorldObject Add(ObjectDef def)
        {
            WorldObject old;
            if (objects.TryGetValue(def.Stats.Id, out old)) Remove(def.Stats.Id);

            var o = new WorldObject(def.Stats.Stats != null ? def.Stats.Stats.Length : 0) { Id = def.Stats.Id, Type = def.ObjectType, Born = Time.time };
            FrameLog.Site("add:new");
            data.Objects.TryGetValue(def.ObjectType, out o.Info);
            ApplyStats(o, def.Stats);
            FrameLog.Site("add:object");
            var at = new Vector2(def.Stats.Position.X, def.Stats.Position.Y);
            bool far = (at - cullCenter).sqrMagnitude > ShowRadius * ShowRadius;
            bool wait = Windowed && CanWait(o.Info) && (far || !WallsAtOnce);
            if (wait && !far) arrived.Add(o);
            long builtAt = System.Diagnostics.Stopwatch.GetTimestamp();
            if (!wait) BuildView(o);
            frameTicks += System.Diagnostics.Stopwatch.GetTimestamp() - builtAt;
            FrameLog.Site("add:view");

            o.Snap(at);
            o.LastPos = o.Position;
            ApplyStats(o, def.Stats);
            objects[o.Id] = o;
            if (wait) SetCulled(o, true);
            else near.Add(o);
            if (o.Info != null && o.Info.IsPlayer) players.Add(o);
            if (o.Info != null && o.Info.Class == "Beacon") beacons.Add(o);

            if (o.Info != null && o.Info.BlocksMove && o.Info.Static)
            {
                long bk = Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
                blocked.Add(bk);
                int stacked; staticBlockers.TryGetValue(bk, out stacked); staticBlockers[bk] = stacked + 1;
                if (o.Info.FullOccupy) fullOccupied.Add(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)));
                if (o.Info.IsWall) { long wk = Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)); wallTiles.Add(wk); SightKnown(wk, SightWallBit, true); RejoinBeside(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)); }
                if (!o.Info.NoMiniMap && o.Info.Texture.Sheet != "invisible") SetMini(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y), (Color32)MapColor(o.Info));
            }
            if (o.Info != null && o.Info.Static && o.Info.ShotStopMask != 0) shotStops[Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))] = o.Info.ShotStopMask;
            if (IsNamedCover(o)) namedCover[Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))] = o.Info.Id;
            if (o.Info != null && o.Info.ProtectFromSink) noSink.Add(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)));
            if (o.Info != null && o.Info.IsConnectedShape && (o.ModelRenderer != null || wait))
            {
                joinedWalls[Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))] = o;
                JoinWall(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
            }
            FrameLog.Site("add:index");
            Place(o);
            FrameLog.Site("add:place");
            return o;
        }

        private static bool CanWait(ObjectInfo info)
        {
            if (info == null || !info.Static || info.IsPortal || info.IsPlayer || info.IsEnemy) return false;
            if (info.IsWall || info.IsConnectedShape) return !WallsAtOnce;
            return info.Class == "GameObject";
        }
        internal static bool WallsAtOnce;

        private static readonly string[] SideNames = { "side0", "side1", "side2", "side3" };

        private void BuildView(WorldObject o)
        {
            builtFrame = Time.frameCount;
            o.Go = new GameObject(o.Info != null ? o.Info.Id : "object");
            o.Go.transform.SetParent(root, false);
            o.Renderer = o.Go.AddComponent<SpriteRenderer>();

            Sprite sp = null;
            var picture = o.Info != null ? o.Info.TextureFor(o.Id) : new TextureRef();
            if (picture.IsValid) sp = sheets.Get(picture);
            if (o.Info != null && o.Info.Class == "Sign") sp = null;
            Sprite stand = sp != null ? sheets.Get(picture.Sheet, picture.Index, true) : null;
            o.Renderer.sprite = stand;
            if (stand != null && picture.Animated) o.Anim = CharAnim.Get(sheets, picture.Sheet, picture.Index);
            o.BaseSprite = stand;
            if (o.Info != null) o.Go.transform.localScale = Vector3.one * ObjectScale(o) * SpriteUnit;

            if (sp != null && o.Info != null && o.Info.IsWall)
            {
                o.Flat = true;
                float tall = o.Info.Class == "DoubleWall" ? 2f * WallHeight : WallHeight;
                o.Go.transform.localScale = Vector3.one;
                o.Renderer.sprite = null;
                o.Faces = new SpriteRenderer[5];
                for (int k = 0; k < 4; k++)
                {
                    var side = new GameObject(SideNames[k]);
                    side.transform.SetParent(o.Go.transform, false);
                    side.transform.localPosition = new Vector3(SideNormals[k].x * 0.5f, SideNormals[k].y * 0.5f, -tall / 2f);
                    side.transform.localRotation = Quaternion.Euler(0f, 0f, 90f * k) * Quaternion.Euler(-90f, 0f, 0f);
                    side.transform.localScale = new Vector3(1f, tall, 1f);
                    var sr = side.AddComponent<SpriteRenderer>();
                    sr.sprite = sp; sr.sharedMaterial = ModelData.ModelMaterial(sp.texture, null);
                    o.Faces[k + 1] = sr;
                }
                var top = new GameObject("top");
                top.transform.SetParent(o.Go.transform, false);
                top.transform.localPosition = new Vector3(0f, 0f, -tall);
                o.Faces[0] = top.AddComponent<SpriteRenderer>();
                var topPicture = o.Info.TopFor(o.Id);
                o.Faces[0].sprite = sheets.Get(topPicture.Sheet, topPicture.Index) ?? sp;
                o.Faces[0].sharedMaterial = ModelData.ModelMaterial(o.Faces[0].sprite.texture, null);
                walls.Add(o);
                wallsDirty = true;
            }
            else if (sp != null && o.Info != null && (o.Info.IsConnectedShape || o.Info.Class == "Stalagmite"))
            {
                o.Flat = true;
                o.Go.transform.localScale = Vector3.one;
                o.Renderer.sprite = null;
                var mg = new GameObject("shape");
                mg.transform.SetParent(o.Go.transform, false);
                mg.AddComponent<MeshFilter>();
                o.ModelRenderer = mg.AddComponent<MeshRenderer>();
                models.Add(o);
                wallsDirty = true;
                if (o.Info.Class == "Stalagmite")
                {
                    o.Model = WallShapes.BuildStalagmite(o.Id);
                    mg.GetComponent<MeshFilter>().sharedMesh = o.Model.Mesh;
                    o.ModelRenderer.sharedMaterial = ModelData.ModelMaterial(sp.texture, null);
                }
            }

            else if (sp != null && o.Info != null && o.Info.DrawOnGround)
            {
                o.Flat = true;
                o.Go.transform.localScale = Vector3.one * ObjectScale(o);
                o.Renderer.sprite = sp;
                o.BaseSprite = sp;
                o.Renderer.forceRenderingOff = Blank(sp);
                o.Renderer.sortingOrder = FloorOrder + o.Info.DrawOnGroundOrder;
            }
            else if (sp != null && o.Info != null && !string.IsNullOrEmpty(o.Info.Model) && ModelData.Get(o.Info.Model) != null)
            {
                var model = ModelData.Get(o.Info.Model, o.Info.Rotation);
                o.Flat = true;
                o.Go.transform.localScale = Vector3.one * ObjectScale(o);
                o.Renderer.sprite = null;
                var mg = new GameObject("model");
                mg.transform.SetParent(o.Go.transform, false);
                mg.transform.localScale = new Vector3(1f, 1f, ModelHeight);
                mg.AddComponent<MeshFilter>().sharedMesh = model.Mesh;
                var mr = mg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ModelData.ModelMaterial(sp.texture, o.Info.Model);
                o.Model = model; o.ModelRenderer = mr;
                models.Add(o);
                wallsDirty = true;
            }

            if (sp != null && o.Info != null && !o.Flat) ShowPicture(o, stand);

            if (sp != null && o.Info != null && !o.Info.IsPortal && !o.Flat && !o.Info.DrawUnder && o.Info.ShadowSize > 0f)
            {
                var sg = new GameObject("shadow");
                sg.transform.SetParent(root, false);
                o.Shadow = sg.AddComponent<SpriteRenderer>();
                o.Shadow.sprite = ShadowSprite();
                int light = o.Info.ShadowColor;
                o.ShadowBase = light == 0 ? Color.black : new Color(((light >> 16) & 255) / 255f, ((light >> 8) & 255) / 255f, (light & 255) / 255f, 1f);
                o.Shadow.color = o.ShadowBase;
                float w = 1.2f * ObjectScale(o) * o.Info.ShadowSize / 100f * (sp.rect.width / 8f);
                sg.transform.localScale = new Vector3(w, w * 0.5f, 1f);
            }
        }

        public void Remove(int id)
        {
            WorldObject o;
            if (!objects.TryGetValue(id, out o)) return;
            if (keptWalls.Count > 0) ForgetKeptWall(o);
            bool restack = false;
            if (o.Info != null && o.Info.BlocksMove && o.Info.Static)
            {
                int rx = Mathf.FloorToInt(o.Position.x), ry = Mathf.FloorToInt(o.Position.y);
                int stacked; staticBlockers.TryGetValue(Key(rx, ry), out stacked);
                if (stacked > 1) { staticBlockers[Key(rx, ry)] = stacked - 1; restack = true; } else staticBlockers.Remove(Key(rx, ry));
                blocked.Remove(Key(rx, ry));
                fullOccupied.Remove(Key(rx, ry));
                wallTiles.Remove(Key(rx, ry)); SightKnown(Key(rx, ry), SightWallBit, false);
            }
            if (o.Info != null && o.Info.Static && o.Info.ShotStopMask != 0) shotStops.Remove(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)));
            if (IsNamedCover(o)) { namedCover.Remove(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y))); restack = true; }
            if (o.Info != null && o.Info.ProtectFromSink) noSink.Remove(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)));
            if (restack) Restack(id, Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
            if (o.Info != null && o.Info.IsConnectedShape && joinedWalls.Remove(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)))) JoinWall(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y));
            if (o.Model != null && o.Model.OwnMesh) Object.Destroy(o.Model.Mesh);
            if (o.Go != null) Object.Destroy(o.Go);
            if (o.Shadow != null) Object.Destroy(o.Shadow.gameObject);
            if (o.Flat) { walls.Remove(o); models.Remove(o); wallsDirty = true; }
            if (o.Culled) Unindex(o);
            near.Remove(o);
            players.Remove(o);
            beacons.Remove(o);
            objects.Remove(id);
        }

        private void Restack(int goneId, int x, int y)
        {
            long k = Key(x, y);
            foreach (var other in objects.Values)
            {
                if (other.Id == goneId || other.Info == null || !other.Info.Static || Mathf.FloorToInt(other.Position.x) != x || Mathf.FloorToInt(other.Position.y) != y) continue;
                if (other.Info.BlocksMove)
                {
                    blocked.Add(k);
                    if (other.Info.FullOccupy) fullOccupied.Add(k);
                    if (other.Info.IsWall) { wallTiles.Add(k); SightKnown(k, SightWallBit, true); }
                }
                if (other.Info.ShotStopMask != 0) shotStops[k] = other.Info.ShotStopMask;
                if (IsNamedCover(other)) namedCover[k] = other.Info.Id;
            }
        }

        public void Tick(WorldObject player)
        {
            PerfMark(-1);
            UpdateShopPreview(player);
            PerfMark(0);
            UpdateGroundAnimation();
            if (player != null) weather.Tick(ToWorld(player.Position), UnityEngine.Screen.height / (PixelsPerTile * Zoom), Time.deltaTime);
            PerfMark(1);
            long windowAt = System.Diagnostics.Stopwatch.GetTimestamp();
            if (player != null) OpenWindow(player.Position);
            frameTicks += System.Diagnostics.Stopwatch.GetTimestamp() - windowAt;
            PerfMark(9);
            if (player != null && (Time.time >= nextCull || buildsLeft || (player.Position - cullCenter).sqrMagnitude > TeleportCull * TeleportCull)) { nextCull = Time.time + 0.25f; Cull(player.Position); }
            else if (player != null && arrived.Count > 0) BuildArrived(player.Position);
            if (!buildsLeft && arrived.Count == 0 && builtFrame != Time.frameCount)
            {
                CharAnim.Warm((long)(0.5 * System.Diagnostics.Stopwatch.Frequency / 1000.0));
                if (!CharAnim.Warming) sheets.DecodeAheadStep((long)(0.5 * System.Diagnostics.Stopwatch.Frequency / 1000.0));
            }
            PerfMark(2);
            if (player != null) UpdateSight(player.Position);
            if (player != null) UpdateMiniNear(player.Position);
            UpdateMiniTexture();
            PerfMark(3);
            if (wallsDirty || wallsYaw.CompareTo(Yaw) != 0) RefreshWalls();
            drawShadows = Options.Bool("drawShadows", true);
            hidePlayers = Options.Bool("hidePlayers", false);
            PerfMark(4);
            for (int i = 0; i < near.Count; i++)
            {
                var o = near[i];
                if (o != player) o.Step();
                if (o.Anim != null) TrackMovement(o);
                if (o.Info != null && (o.StyleAnim != null || o.Anim == null && o.Info.Animations.Count > 0)) AnimateFrames(o);
                PerfMark(5);
                CheckUnseen(o);
                Place(o);
                PerfMark(6);
                if (IsMerchant(o)) ShopBalloon(o);
            }
            PerfMark(7);
            UpdateEffects(Time.deltaTime);
            PluginLooksView.Draw(this, root, player, Time.deltaTime);
            PluginBeneathView.Draw(this, root, player, Time.deltaTime);
            PluginTrailView.Draw(this, root);
            PluginEffectsView.Draw(root, player, Time.deltaTime);
            PerfMark(8);
            frameTicks = 0;
        }

        public static readonly string[] PerfNames = { "shop", "ground+mini+weather", "cull", "sight+minimap", "walls", "step+animate", "place", "balloons", "effects", "window" };
        public static readonly double[] PerfMs = new double[PerfNames.Length];
        private static readonly string[] PerfSites = { "world:shop", "world:ground+mini+weather", "world:cull", "world:sight+minimap", "world:walls", "world:step+animate", "world:place", "world:balloons", "world:effects", "world:window" };
        private static readonly System.Diagnostics.Stopwatch perfWatch = new System.Diagnostics.Stopwatch();
        [System.Diagnostics.Conditional("EXALTEDSANCTUM_TEST")]
        private static void PerfMark(int part)
        {
            if (part >= 0) { PerfMs[part] += perfWatch.Elapsed.TotalMilliseconds; FrameLog.Site(PerfSites[part]); }
            perfWatch.Restart();
        }

        public sealed class Balloon { public WorldObject Owner; public string Text, Sprite; public Color Ink; public float Until; }
        public List<Balloon> Balloons { get; } = new List<Balloon>();

        private void ShopBalloon(WorldObject shop)
        {
            if (Time.time < shop.ShopNext) return;
            shop.ShopNext = Time.time + 5f;
            int minutes = Stat(shop, StatsType.MerchantRemainingMinute, -1), left = Stat(shop, StatsType.MerchantRemainingCount, -1), off = Stat(shop, StatsType.MerchantDiscount, 0);
            var says = new List<int>();
            if (minutes == int.MaxValue) says.Add(1); else if (minutes >= 0 && minutes <= 5) says.Add(2);
            if (left >= 1 && left <= 2) says.Add(3);
            if (off > 0) says.Add(4);
            if (says.Count == 0) return;
            shop.ShopCycle = (shop.ShopCycle + 1) % says.Count;
            var b = new Balloon { Owner = shop, Until = Time.time + 6f };
            switch (says[shop.ShopCycle])
            {
                case 1: b.Text = "New!"; b.Sprite = "speech_normal"; b.Ink = Hex(0x5A8025); break;
                case 2: b.Text = minutes == 0 ? "Going soon!" : minutes == 1 ? "Going in 1 min!" : "Going in " + minutes + " mins!"; b.Sprite = "speech_merchant_red"; b.Ink = Hex(0xFC8642); break;
                case 3: b.Text = left + " left!"; b.Sprite = "speech_merchant_red"; b.Ink = Hex(0xFC8642); break;
                default: b.Text = off + "% off!"; b.Sprite = "speech_merchant_green"; b.Ink = Hex(0xFFFF8F); break;
            }
            for (int i = Balloons.Count - 1; i >= 0; i--) if (Balloons[i].Owner == shop) Balloons.RemoveAt(i);
            Balloons.Add(b);
        }

        private static Color Hex(int rgb) { return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); }

        private static bool IsNamedCover(WorldObject o) { return GameData.CoverNamed.Count > 0 && o.Info != null && o.Info.Static && GameData.CoverNamed.Contains(o.Info.Id); }

        public bool StopsShot(float serverX, float serverY, float radius, bool mine, bool passesCover, ProjectileInfo kind = null)
        {
            int x = Mathf.FloorToInt(serverX), y = Mathf.FloorToInt(serverY), ground, mask;
            long k = Key(x, y);
            bool overVoid = kind != null && kind.OverVoid && x >= 0 && y >= 0 && x < MapW && y < MapH;
            if (!overVoid && ShotCover.GroundStops(groundAt.TryGetValue(k, out ground) && ground != EmptyGround)) return true;
            if (kind != null && kind.Cover != "normal")
            {
                string named;
                return namedCover.TryGetValue(k, out named) && ShotCover.ProfileStops(kind.Cover, kind.CoverOnly.Contains(named), false)
                    && ShotCover.AtObject(serverX, serverY, x + 0.5, y + 0.5, radius);
            }
            return shotStops.TryGetValue(k, out mask) && (mask & ShotCover.Bit(mine, passesCover)) != 0
                && ShotCover.AtObject(serverX, serverY, x + 0.5, y + 0.5, radius);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
