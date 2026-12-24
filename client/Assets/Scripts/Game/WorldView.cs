using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;
using UnityEngine.Tilemaps;
using TileData = ExaltedSanctum.Protocol.TileData;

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
            if (Culled) { motion.Snap(target.x, target.y); Position = target; return; }
            motion.X = Position.x; motion.Y = Position.y;
            motion.OnTick(target.x, target.y, tickMs, tickId, lastTickId, nowMs);
            Position = new Vector2(motion.X, motion.Y);
        }

        public void Snap(Vector2 p) { Position = p; motion.Snap(p.x, p.y); }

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

        public readonly Particles Fx;

        public static float ScreenPixelsPerTile { get { return PixelsPerTile; } }

        public const float WallHeight = 1f;
        private const float ModelHeight = 1f;
        public static float Zoom = 1.5f;
        public const float SpriteUnit = 0.8f;
        public static float Yaw;
        public static float QuakeStart = -1f;
        private static Vector2 quakeAt, quakeGoal;
        private static float quakeNext;

        private const float CamDistance = 50f;

        public static Quaternion CamRotation { get { return Quaternion.Euler(0f, 0f, Yaw); } }
        public static Vector3 Up { get { return CamRotation * Vector3.up; } }
        public static Vector2 GroundUp { get { float r = Yaw * Mathf.Deg2Rad; return new Vector2(-Mathf.Sin(r), Mathf.Cos(r)); } }

        private static Sprite shadowSprite;
        internal static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int n = 32;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(0.56f - 0.566f * d)));
                }
            t.Apply();
            shadowSprite = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            return shadowSprite;
        }

        public static float SizePercent(WorldObject o)
        {
            int s;
            if (SetLookHidden(o)) return o.Info != null ? Mathf.Max(0f, o.Info.Scale * 100f) : 100f;
            if (o.Stats.TryGetValue(StatsType.Size, out s)) return Mathf.Max(0, s);
            return o.Info != null ? Mathf.Max(0f, o.Info.Scale * 100f) : 100f;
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
        private bool wallsDirty;
        private float wallsYaw = float.NaN;

        public static float PlayerScreenY { get { return UnityEngine.Screen.height * (Options.Bool("centerOnPlayer", true) ? 0.5f : 0.5f - OffCentre); } }
        public const float OffCentre = 3f / Options.ZoomTilesHigh;

        public static int ViewRadiusNeeded()
        {
            float ppt = PixelsPerTile * Zoom;
            if (ppt <= 0f) return MapSightRadius;
            float halfW = (UnityEngine.Screen.width - Sidebar.PixelWidth) / 2f / ppt;
            float up = PlayerScreenY / ppt, down = (UnityEngine.Screen.height - PlayerScreenY) / ppt;
            float v = Mathf.Max(up, down);
            return Mathf.CeilToInt(Mathf.Sqrt(halfW * halfW + v * v) + 1f);
        }

        public static void AimCamera(Camera cam, Vector3 target)
        {
            if (QuakeStart >= 0f)
            {
                if (Time.time >= quakeNext) { quakeGoal = Random.insideUnitCircle * 0.3f; quakeNext = Time.time + Random.Range(0.001f, 0.0683f); }
                quakeAt = Vector2.Lerp(quakeGoal, quakeAt, Mathf.Exp(-20f * Time.deltaTime));
                target += new Vector3(quakeAt.x, quakeAt.y, 0f);
            }
            cam.orthographic = true;
            float size = Mathf.Max(1f, UnityEngine.Screen.height / 2f / (PixelsPerTile * Zoom));
            cam.orthographicSize = size;
            cam.transform.SetPositionAndRotation(CameraSpot(target) + new Vector3(0f, 0f, -CamDistance), CamRotation);
            {
                cam.transparencySortMode = TransparencySortMode.CustomAxis;
                cam.transparencySortAxis = GroundUp;
            }
            float widthTiles, f, below;
            ViewEdges(out widthTiles, out f, out below);
            var ortho = Matrix4x4.Ortho(-f * widthTiles, (1f - f) * widthTiles, -size + below, size + below, 0.1f, 200f);
            var shear = Matrix4x4.identity;
            shear.m12 = 1f;
            shear.m13 = CamDistance;
            cam.projectionMatrix = ortho * shear;
            priorityStep = 8f * PriorityPixels / (UnityEngine.Screen.height / (2f * size));
            Shader.SetGlobalFloat("_SpriteOutlinePixels", Mathf.Round(UnityEngine.Screen.height / (2f * size) / 47.06f));
            bool halos = GraphicsPreset.Halos;
            if (halos != halosShown || !halosSet) { halosShown = halos; halosSet = true; if (halos) Shader.DisableKeyword("ROTMG_NO_SHADOW"); else Shader.EnableKeyword("ROTMG_NO_SHADOW"); }
        }

        private static bool halosShown, halosSet;

        public static void AimSmall(Camera cam, Vector3 target, float w, float h)
        {
            cam.orthographic = true;
            cam.orthographicSize = h / 2f;
            cam.transform.SetPositionAndRotation(target + new Vector3(0f, 0f, -CamDistance), CamRotation);
            cam.transparencySortMode = TransparencySortMode.CustomAxis;
            cam.transparencySortAxis = GroundUp;
            var shear = Matrix4x4.identity;
            shear.m12 = 1f; shear.m13 = CamDistance;
            cam.projectionMatrix = Matrix4x4.Ortho(-w / 2f, w / 2f, -h / 2f, h / 2f, 0.1f, 200f) * shear;
        }

        private static void ViewEdges(out float widthTiles, out float f, out float below)
        {
            widthTiles = UnityEngine.Screen.width / (PixelsPerTile * Zoom);
            f = (UnityEngine.Screen.width - Sidebar.PixelWidth) / 2f / UnityEngine.Screen.width;
            below = (UnityEngine.Screen.height / 2f - PlayerScreenY) / (PixelsPerTile * Zoom);
        }

        public static Vector3 CameraSpot(Vector3 target)
        {
            float ppt = PixelsPerTile * Zoom;
            float size = Mathf.Max(1f, UnityEngine.Screen.height / 2f / ppt);
            float widthTiles, f, below;
            ViewEdges(out widthTiles, out f, out below);
            var rot = CamRotation;
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up;
            float left = Vector3.Dot(target, right) - f * widthTiles, bottom = Vector3.Dot(target, up) - size + below;
            return target + right * (Mathf.Round(left * ppt) / ppt - left) + up * (Mathf.Round(bottom * ppt) / ppt - bottom);
        }

        private const int GroundOrder = -32000, FloorOrder = -30000, UnderOrder = -26100;
        internal const int ShadowOrder = -23190;

        public static int DepthOrder(Vector3 world) { return -(int)(Vector2.Dot(new Vector2(world.x, world.y), GroundUp) * 8f); }

        private void RefreshWalls()
        {
            wallsYaw = Yaw; wallsDirty = false;
            foreach (var k in rejoin)
            {
                WorldObject w;
                if (joinedWalls.TryGetValue(k, out w)) BuildJoinedWall(w);
            }
            rejoin.Clear();
            Shader.SetGlobalVector("_ModelView", new Vector4(GroundUp.x, GroundUp.y, 1f, 0f));
            foreach (var m in models)
            {
                if (m.Culled) continue;
                if (m.Info != null && m.Info.IsConnectedShape)
                {
                    int mx = Mathf.FloorToInt(m.Position.x), my = Mathf.FloorToInt(m.Position.y);
                    m.Model.BlackFacesToward((dx, dy) => !HasGround(mx + dx, my - dy));
                }
                m.Model.Refresh();
                m.ModelRenderer.sortingOrder = DepthOrder(ToWorld(m.Position)) + 1;
            }
            var fwd = -GroundUp;
            foreach (var w in walls)
            {
                if (w.Culled) continue;
                int order = DepthOrder(ToWorld(w.Position));
                int tx = Mathf.FloorToInt(w.Position.x), ty = Mathf.FloorToInt(w.Position.y);
                w.Faces[0].sortingOrder = order + 1;
                w.Faces[0].enabled = true; w.Faces[0].color = Color.white;
                for (int k = 0; k < 4; k++)
                {
                    var n = SideNormals[k];
                    int nx = tx + (int)n.x, ny = ty - (int)n.y;
                    bool visible = Vector2.Dot(n, fwd) > 0.001f && !wallTiles.Contains(Key(nx, ny));
                    w.Faces[k + 1].enabled = visible;
                    w.Faces[k + 1].color = HasGround(nx, ny) ? Color.white : Color.black;
                    w.Faces[k + 1].sortingOrder = order;
                }
            }
        }

        private bool HasGround(int x, int y) { int t; return groundAt.TryGetValue(Key(x, y), out t) && t != EmptyGround; }

        private void BuildJoinedWall(WorldObject o)
        {
            if (o.ModelRenderer == null) return;
            int x = Mathf.FloorToInt(o.Position.x), y = Mathf.FloorToInt(o.Position.y), turn;
            int shape = WallShapes.Pick(JoinsTo(o, x, y - 1), JoinsTo(o, x + 1, y), JoinsTo(o, x, y + 1), JoinsTo(o, x - 1, y), out turn);
            int code = shape * 4 + turn;
            if (code == o.ConnectShape) return;
            o.ConnectShape = code;
            if (o.Model != null) Object.Destroy(o.Model.Mesh);
            o.Model = o.Info.Class == "CaveWall" ? WallShapes.BuildCave(x, y, shape, turn) : WallShapes.BuildConnected(o.Info, shape, turn);
            o.ModelRenderer.GetComponent<MeshFilter>().sharedMesh = o.Model.Mesh;
            var side = sheets.Get(o.Info.TextureFor(o.Id));
            if (side == null) return;
            side.texture.wrapMode = o.Info.WallTextureRepeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            var topRef = o.Info.ShapeTops[shape].IsValid ? o.Info.ShapeTops[shape] : o.Info.TopFor(o.Id);
            var top = sheets.Get(topRef.Sheet, topRef.Index) ?? side;
            o.ModelRenderer.sharedMaterials = new[] { ModelData.ModelMaterial(side.texture, null), ModelData.ModelMaterial(top.texture, null) };
        }

        private bool JoinsTo(WorldObject o, int x, int y)
        {
            if (joinedWalls.ContainsKey(Key(x, y))) return true;
            return o.Info.Class == "ConnectedWall" && o.Info.BaseHalf < 0.45f && wallTiles.Contains(Key(x, y));
        }

        private void RejoinBeside(int x, int y)
        {
            for (int i = 0; i < 4; i++)
            {
                long k = Key(x + (i == 1 ? 1 : i == 3 ? -1 : 0), y + (i == 0 ? -1 : i == 2 ? 1 : 0));
                if (joinedWalls.ContainsKey(k)) { rejoin.Add(k); wallsDirty = true; }
            }
        }

        private void JoinWall(int x, int y)
        {
            rejoin.Add(Key(x, y)); rejoin.Add(Key(x + 1, y)); rejoin.Add(Key(x - 1, y)); rejoin.Add(Key(x, y + 1)); rejoin.Add(Key(x, y - 1));
            wallsDirty = true;
        }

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
        }

        private const int MiniBlock = 32, MiniBlocksAFrame = 8;
        private int miniBlocksX;
        private bool[] miniBlockDirty;
        private readonly List<int> miniDirtyBlocks = new List<int>();
        private Texture2D miniStaging;
        private readonly Color32[] miniStagingPixels = new Color32[MiniBlock * MiniBlock];

        private void MiniChanged(int i)
        {
            miniDirty = true;
            int b = (i / MapW) / MiniBlock * miniBlocksX + (i % MapW) / MiniBlock;
            if (miniBlockDirty[b]) return;
            miniBlockDirty[b] = true;
            miniDirtyBlocks.Add(b);
        }

        private void SetMini(int x, int y, Color32 c)
        {
            if (!hasMini || x < 0 || y < 0 || x >= MapW || y >= MapH) return;
            c.a = 255;
            int i = (MapH - 1 - y) * MapW + x;
            byte s = miniState[i];
            miniState[i] = (byte)((s & MiniSeenBit) | MiniSentBit | (c.r & 3) | (c.g & 3) << 2 | (c.b & 3) << 4);
            mini[i] = (s & MiniSeenBit) != 0 ? c : Undiscovered(c);
            MiniChanged(i);
        }

        private static Color32 Undiscovered(Color32 c)
        {
            return new Color32((byte)(c.r / 4), (byte)(c.g / 4), (byte)(c.b / 4), 255);
        }

        private void MarkMiniSeen(int x, int y)
        {
            if (!hasMini || x < 0 || y < 0 || x >= MapW || y >= MapH) return;
            int i = (MapH - 1 - y) * MapW + x;
            byte s = miniState[i];
            if ((s & MiniSeenBit) != 0) return;
            miniState[i] = (byte)(s | MiniSeenBit);
            if ((s & MiniSentBit) == 0) return;
            var q = mini[i];
            mini[i] = new Color32((byte)(q.r * 4 | s & 3), (byte)(q.g * 4 | s >> 2 & 3), (byte)(q.b * 4 | s >> 4 & 3), 255);
            MiniChanged(i);
        }

        private static Color Average(Sprite sp, Color none)
        {
            if (sp == null) return Color.gray;
            float r = 0, g = 0, b = 0, n = 0;
            foreach (var p in sp.texture.GetPixels()) if (p.a > 0.5f) { r += p.r; g += p.g; b += p.b; n++; }
            return n > 0 ? new Color(r / n, g / n, b / n, 1f) : none;
        }

        private static Color Average(Sprite sp) { return Average(sp, Color.gray); }

        private Color32 GroundColor(int type)
        {
            Color32 c;
            if (groundColors.TryGetValue(type, out c)) return c;
            GroundInfo g;
            if (data.Grounds.TryGetValue(type, out g) && g.HasMapColor) c = g.MapColor;
            else c = g != null && g.Texture.IsValid ? (Color32)Average(sheets.Get(g.Texture.Sheet, g.Texture.Index), Color.black) : new Color32(60, 60, 60, 255);
            groundColors[type] = c;
            return c;
        }

        public Color MapColor(ObjectInfo info)
        {
            Color c;
            if (objectColors.TryGetValue(info.Type, out c)) return c;
            if (info.HasMapColor) c = info.MapColor;
            else c = info.Texture.IsValid ? Average(sheets.Get(info.Texture.Sheet, info.Texture.Index)) : Color.gray;
            objectColors[info.Type] = c;
            return c;
        }

        private void UpdateMiniTexture()
        {
            if (!miniDirty || MiniTex == null) return;
            bool blocks = (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) != 0;
            if ((!blocks || MiniHalfSecond) && Time.time - miniApplied < 0.5f) return;
            miniApplied = Time.time;
            int n = blocks && !MiniHalfSecond ? Mathf.Min(MiniBlocksAFrame, miniDirtyBlocks.Count) : miniDirtyBlocks.Count;
            if (!blocks)
            {
                MiniTex.Apply();
            }
            else
            {
                if (miniStaging == null) miniStaging = new Texture2D(MiniBlock, MiniBlock, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                for (int k = 0; k < n; k++)
                {
                    int b = miniDirtyBlocks[k];
                    int x0 = b % miniBlocksX * MiniBlock, row0 = b / miniBlocksX * MiniBlock;
                    int w = Mathf.Min(MiniBlock, MapW - x0), h = Mathf.Min(MiniBlock, MapH - row0);
                    for (int r = 0; r < h; r++) Unity.Collections.NativeArray<Color32>.Copy(mini, (row0 + r) * MapW + x0, miniStagingPixels, r * MiniBlock, w);
                    miniStaging.SetPixels32(miniStagingPixels);
                    miniStaging.Apply(false);
                    Graphics.CopyTexture(miniStaging, 0, 0, 0, 0, w, h, MiniTex, 0, 0, x0, row0);
                }
            }
            for (int k = 0; k < n; k++) miniBlockDirty[miniDirtyBlocks[k]] = false;
            miniDirtyBlocks.RemoveRange(0, n);
            miniDirty = miniDirtyBlocks.Count > 0;
        }

        public void Clear()
        {
            tilemap.ClearAllTiles();
            animTilemap.ClearAllTiles(); animatedSet.Clear();
            ClearTops();
            ResetWindow();
            nextCull = 0f;
            groundAt.Clear();
            blocked.Clear(); staticBlockers.Clear(); fullOccupied.Clear(); shotStops.Clear();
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

        private readonly TileData[] oneTile = new TileData[1];

        public void SetTile(int x, int y, int groundType)
        {
            oneTile[0] = new TileData { X = (short)x, Y = (short)y, Tile = (ushort)groundType };
            SetTiles(oneTile);
        }

        private readonly Dictionary<long, int> oldGrounds = new Dictionary<long, int>();
        private readonly HashSet<long> redraw = new HashSet<long>();
        private bool batching;
        private readonly List<Vector3Int> stillPos = new List<Vector3Int>(), animPos = new List<Vector3Int>();
        private readonly List<TileBase> stillTiles = new List<TileBase>(), animTiles = new List<TileBase>();

        public void SetTiles(TileData[] tiles)
        {
            oldGrounds.Clear();
            foreach (var t in tiles)
            {
                long k = Key(t.X, t.Y);
                int oldType;
                if (!oldGrounds.ContainsKey(k)) oldGrounds[k] = groundAt.TryGetValue(k, out oldType) ? oldType : -1;
                groundAt[k] = t.Tile;
                if (keptWalls.Count > 0) DropKeptWall(k);
                SightKnown(k, SightGroundBit, true);
                SetMini(t.X, t.Y, GroundColor(t.Tile));
            }
            redraw.Clear();
            bool defer = Windowed && !GroundAtOnce && oldGrounds.Count > DrawAtOnceTiles && !RimBatch();
            foreach (var kv in oldGrounds)
            {
                int x = KeyX(kv.Key), y = KeyY(kv.Key), oldType = kv.Value, groundType = groundAt[kv.Key];
                for (int i = 0; i < 9 && !wallsDirty; i++)
                    if (wallTiles.Contains(Key(x + i % 3 - 1, y + i / 3 - 1)) || joinedWalls.ContainsKey(Key(x + i % 3 - 1, y + i / 3 - 1))) wallsDirty = true;
                if (!IsOpen(kv.Key)) Wait(kv.Key);
                else if (defer) Queue(kv.Key);
                else redraw.Add(kv.Key);
                if (oldType == groundType) continue;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nt;
                        GroundInfo ng;
                        if ((dx != 0 || dy != 0) && IsOpen(Key(x + dx, y + dy)) && groundAt.TryGetValue(Key(x + dx, y + dy), out nt) && data.Grounds.TryGetValue(nt, out ng)
                            && (ng.Edge.IsValid || nt == CompositeGround || NewBlendsInto(groundType, ng) || (oldType >= 0 && NewBlendsInto(oldType, ng))))
                        {
                            if (defer) Queue(Key(x + dx, y + dy)); else redraw.Add(Key(x + dx, y + dy));
                        }
                    }
            }
            DrawRedraw();
        }

        public bool WindowTiles = true;
        private bool Windowed { get { return WindowTiles && MapW * MapH > 128 * 128; } }
        private readonly HashSet<long> openChunks = new HashSet<long>();
        private readonly Dictionary<long, List<long>> waitingTiles = new Dictionary<long, List<long>>();
        private int winX0 = 1, winX1 = 0, winY0, winY1;
        private bool aheadLeft;
        private TilemapRenderer groundRenderer, animRenderer;
        internal static bool OpenAhead = true;
        internal static bool SmallChunks = true;
        internal static bool GroundAtOnce;
        internal static bool MiniHalfSecond, WindowScreenOnly, RimOff;
        private const int DrawAtOnceTiles = 64, DrainStep = 96;
        private const int RimAtOnceTiles = 192, RimFrom = MapSightRadius - 6;
        private Vector2 windowCenter; private bool windowCentered;

        private bool RimBatch()
        {
            if (!windowCentered || RimOff || oldGrounds.Count > RimAtOnceTiles) return false;
            foreach (var k in oldGrounds.Keys)
            {
                float dx = KeyX(k) + 0.5f - windowCenter.x, dy = KeyY(k) + 0.5f - windowCenter.y;
                if (dx * dx + dy * dy < RimFrom * RimFrom) return false;
            }
            return true;
        }

        public double GroundBudgetMs = DrainBudgetMs;
        public const double DrainBudgetMs = 2.0;
        private readonly HashSet<long> drainChunks = new HashSet<long>();
        public bool GroundDrawn { get { return drainChunks.Count == 0; } }

        internal void GroundChunks()
        {
            var size = SmallChunks ? new Vector3Int(16, 16, 1) : new Vector3Int(32, 32, 1);
            if (groundRenderer != null) groundRenderer.chunkSize = size;
            if (animRenderer != null) animRenderer.chunkSize = size;
        }
        private long lastChunk = long.MinValue; private bool lastOpen;
        private static long ChunkOf(long k) { return Key(KeyX(k) >> 4, KeyY(k) >> 4); }

        private bool IsOpen(long k)
        {
            if (!Windowed) return true;
            long c = ChunkOf(k);
            if (c != lastChunk) { lastChunk = c; lastOpen = openChunks.Contains(c); }
            return lastOpen;
        }

        private void Wait(long k)
        {
            long c = ChunkOf(k);
            List<long> wait;
            if (!waitingTiles.TryGetValue(c, out wait)) waitingTiles[c] = wait = new List<long>();
            wait.Add(k);
        }

        private void Queue(long k)
        {
            if (!queued.Add(k)) return;
            Wait(k);
            drainChunks.Add(ChunkOf(k));
        }
        private readonly HashSet<long> queued = new HashSet<long>();

        private void ResetWindow()
        {
            openChunks.Clear(); waitingTiles.Clear(); drainChunks.Clear(); queued.Clear();
            winX0 = 1; winX1 = 0; lastChunk = long.MinValue; aheadLeft = false; windowCentered = false;
        }

        private void OpenWindow(Vector2 center)
        {
            if (!Windowed) return;
            windowCenter = center; windowCentered = true;
            float h = UnityEngine.Screen.height / (PixelsPerTile * Zoom), w = UnityEngine.Screen.width / (PixelsPerTile * Zoom);
            int r = Mathf.CeilToInt(0.5f * Mathf.Sqrt(h * h + w * w) + 0.25f * h) + 4;
            if (!WindowScreenOnly) r = Mathf.Max(r, MapSightRadius + 1);
            int cx = Mathf.FloorToInt(center.x), cy = Mathf.FloorToInt(center.y);
            int x0 = (cx - r) >> 4, x1 = (cx + r) >> 4, y0 = (cy - r) >> 4, y1 = (cy + r) >> 4;
            redraw.Clear();
            if (x0 != winX0 || x1 != winX1 || y0 != winY0 || y1 != winY1)
            {
                winX0 = x0; winX1 = x1; winY0 = y0; winY1 = y1;
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) OpenChunk(Key(x, y));
                aheadLeft = OpenAhead;
            }
            else if (aheadLeft)
            {
                long best = 0; int bestD = int.MaxValue, ccx = cx >> 4, ccy = cy >> 4;
                for (int y = y0 - 1; y <= y1 + 1; y++)
                    for (int x = x0 - 1; x <= x1 + 1; x++)
                    {
                        if (x >= x0 && x <= x1 && y >= y0 && y <= y1) continue;
                        long ck = Key(x, y);
                        if (openChunks.Contains(ck)) continue;
                        int d = (x - ccx) * (x - ccx) + (y - ccy) * (y - ccy);
                        if (d < bestD) { bestD = d; best = ck; }
                    }
                if (bestD == int.MaxValue) aheadLeft = false;
                else OpenChunk(best);
            }
            lastChunk = long.MinValue;
            if (redraw.Count > 0) DrawRedraw();
            if (drainChunks.Count > 0) Drain(cx >> 4, cy >> 4);
        }

        private void OpenChunk(long ck)
        {
            List<long> wait;
            if (!openChunks.Add(ck)) return;
            if (!waitingTiles.TryGetValue(ck, out wait)) return;
            if (GroundAtOnce) { redraw.UnionWith(wait); waitingTiles.Remove(ck); }
            else drainChunks.Add(ck);
        }

        private void Drain(int ccx, int ccy)
        {
            long began = System.Diagnostics.Stopwatch.GetTimestamp();
            double budgetTicks = GroundBudgetMs * System.Diagnostics.Stopwatch.Frequency / 1000.0;
            while (drainChunks.Count > 0)
            {
                long best = 0; int bestD = int.MaxValue;
                foreach (long ck in drainChunks)
                {
                    int dx = KeyX(ck) - ccx, dy = KeyY(ck) - ccy, d = dx * dx + dy * dy;
                    if (d < bestD) { bestD = d; best = ck; }
                }
                List<long> wait;
                if (!waitingTiles.TryGetValue(best, out wait) || wait.Count == 0) { drainChunks.Remove(best); waitingTiles.Remove(best); continue; }
                int n = Mathf.Min(DrainStep, wait.Count);
                redraw.Clear();
                for (int i = wait.Count - n; i < wait.Count; i++) { redraw.Add(wait[i]); queued.Remove(wait[i]); }
                wait.RemoveRange(wait.Count - n, n);
                if (wait.Count == 0) { drainChunks.Remove(best); waitingTiles.Remove(best); }
                DrawRedraw();
                if (System.Diagnostics.Stopwatch.GetTimestamp() - began >= budgetTicks) break;
            }
            redraw.Clear();
        }

        private void DrawRedraw()
        {
            batching = true;
            foreach (var k in redraw) RefreshTile(KeyX(k), KeyY(k));
            batching = false;
            if (stillPos.Count > 0) { tilemap.SetTiles(stillPos.ToArray(), stillTiles.ToArray()); stillPos.Clear(); stillTiles.Clear(); }
            if (animPos.Count > 0) { animTilemap.SetTiles(animPos.ToArray(), animTiles.ToArray()); animPos.Clear(); animTiles.Clear(); }
            SightRedrawn(redraw);
        }

        public bool AllGroundKnown { get { return MapW > 0 && groundAt.Count >= MapW * MapH; } }

        public int GroundCount { get { return groundAt.Count; } }

        private sealed class GroundAnim
        {
            public GroundInfo Info;
            public Tile Tile;
            public int Slot;
        }

        private const int MaxGroundAnims = 64;
        private static readonly int AnimOffsetsId = Shader.PropertyToID("_AnimOffsets");
        private readonly Vector4[] animOffsets = new Vector4[MaxGroundAnims];
        private readonly Dictionary<int, GroundAnim> groundAnims = new Dictionary<int, GroundAnim>();
        private readonly List<GroundAnim> animList = new List<GroundAnim>();
        private readonly HashSet<long> animatedSet = new HashSet<long>();

        private GroundAnim GroundAnimFor(GroundInfo g)
        {
            GroundAnim ga;
            if (groundAnims.TryGetValue(g.Type, out ga)) return ga;
            var sp = sheets.Get(g.Texture.Sheet, g.Texture.Index);
            if (sp != null && animList.Count < MaxGroundAnims)
            {
                int n = sp.texture.width;
                var all = new Color[n * n];
                for (int i = 0; i < all.Length; i++) all[i] = new Color(1f, 0f, 0f, 1f);
                ga = new GroundAnim { Info = g, Slot = animList.Count };
                var own = sp.texture.GetPixels();
                if (!g.Alpha) own = OpaquePixels(own);
                ga.Tile = AnimatedTile(AnimatedPicture(n, own, null, null, all, null), ga.Slot);
                animList.Add(ga);
            }
            groundAnims[g.Type] = ga;
            return ga;
        }

        private static Sprite AnimatedPicture(int n, Color[] own, Color[] slideA, Color[] slideB, Color[] weights, Color[] still)
        {
            var blocks = new[] { own, slideA, slideB, weights, still };
            var px = new Color[5 * n * n];
            for (int k = 0; k < blocks.Length; k++)
                if (blocks[k] != null)
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++) px[y * 5 * n + k * n + x] = blocks[k][y * n + x];
            var t = new Texture2D(5 * n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(false, false);
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n, 0, SpriteMeshType.FullRect);
        }

        private static Tile AnimatedTile(Sprite sp, int slot)
        {
            var t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sp;
            t.colliderType = Tile.ColliderType.None;
            t.color = new Color(1f, 1f, 1f, slot / 255f);
            return t;
        }

        private void UpdateGroundAnimation()
        {
            if (animList.Count == 0) return;
            float t = Time.time;
            for (int i = 0; i < animList.Count; i++)
            {
                var g = animList[i].Info;
                float u = g.AnimateKind == 1 ? Mathf.Sin(g.AnimateDx * t) : g.AnimateDx * t;
                float v = g.AnimateKind == 1 ? Mathf.Sin(g.AnimateDy * t) : g.AnimateDy * t;
                animOffsets[i] = new Vector4(Mathf.Repeat(u, 1f), Mathf.Repeat(v, 1f), 0f, 0f);
            }
            animMaterial.SetVectorArray(AnimOffsetsId, animOffsets);
        }

        private void PutTile(int x, int y, TileBase tile, bool animated)
        {
            var pos = new Vector3Int(x, -y - 1, 0);
            if (animated)
            {
                if (batching) { animPos.Add(pos); animTiles.Add(tile); } else animTilemap.SetTile(pos, tile);
                if (animatedSet.Add(Key(x, y))) { if (batching) { stillPos.Add(pos); stillTiles.Add(null); } else tilemap.SetTile(pos, null); }
            }
            else
            {
                if (batching) { stillPos.Add(pos); stillTiles.Add(tile); } else tilemap.SetTile(pos, tile);
                if (animatedSet.Remove(Key(x, y))) { if (batching) { animPos.Add(pos); animTiles.Add(null); } else animTilemap.SetTile(pos, null); }
            }
        }

        private readonly int[] blendScratch = new int[9];
        private readonly int[] sideScratch = new int[4];
        private readonly Dictionary<BlendKey, TileBase> blendedTiles = new Dictionary<BlendKey, TileBase>();

        private struct BlendKey : System.IEquatable<BlendKey>
        {
            private readonly ulong a, b, c;
            public BlendKey(int[] t, int[] v)
            {
                a = (ulong)(uint)(t[0] & 0xffff) | (ulong)(uint)(t[1] & 0xffff) << 16 | (ulong)(uint)(t[2] & 0xffff) << 32 | (ulong)(uint)(t[3] & 0xffff) << 48;
                b = (ulong)(uint)(t[4] & 0xffff) | (ulong)(uint)(t[5] & 0xffff) << 16 | (ulong)(uint)(t[6] & 0xffff) << 32 | (ulong)(uint)(t[7] & 0xffff) << 48;
                c = (ulong)(uint)(t[8] & 0xffff) | (ulong)(uint)(v[0] | v[1] << 2 | v[2] << 4 | v[3] << 6) << 16;
            }
            public bool Equals(BlendKey o) { return a == o.a && b == o.b && c == o.c; }
            public override bool Equals(object o) { return o is BlendKey && Equals((BlendKey)o); }
            public override int GetHashCode()
            {
                unchecked { ulong h = a * 0x9E3779B97F4A7C15UL ^ b * 0xC2B2AE3D27D4EB4FUL ^ c * 0x165667B19E3779F9UL; return (int)(h ^ (h >> 32)); }
            }
        }
        private readonly Dictionary<int, Color[]> groundPixels = new Dictionary<int, Color[]>();

        private bool NewBlendsInto(int newType, GroundInfo neighbour)
        {
            GroundInfo ng;
            return data.Grounds.TryGetValue(newType, out ng) && Outranks(ng, neighbour);
        }

        private static bool Outranks(GroundInfo over, GroundInfo under)
        {
            return !under.NoBlend && over.BlendPriority > under.BlendPriority;
        }

        private bool BlendTypes(int x, int y, GroundInfo g, int[] t)
        {
            bool any = false;
            for (int i = 0; i < 9; i++)
            {
                int nt; GroundInfo ng;
                if (i == 4) { t[i] = g.Type; continue; }
                if (groundAt.TryGetValue(Key(x + i % 3 - 1, y + i / 3 - 1), out nt) && data.Grounds.TryGetValue(nt, out ng) && Outranks(ng, g))
                {
                    t[i] = nt;
                    if (nt != g.Type) any = true;
                }
                else t[i] = g.Type;
            }
            return any;
        }

        private Color[] PixelsOfGround(int type)
        {
            Color[] px;
            if (groundPixels.TryGetValue(type, out px)) return px;
            GroundInfo g;
            if (data.Grounds.TryGetValue(type, out g) && g.Texture.IsValid)
            {
                var sp = sheets.Get(g.Texture.Sheet, g.Texture.Index);
                if (sp != null && sp.texture.width == 8) px = sp.texture.GetPixels();
            }
            groundPixels[type] = px;
            return px;
        }

        private static float[][][][] blendMasks;

        private static float[] Turn4(float[] a, int quarterTurns)
        {
            int n = ((quarterTurns % 4) + 4) % 4;
            for (; n > 0; n--)
            {
                var d = new float[16];
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) d[x * 4 + (3 - y)] = a[y * 4 + x];
                a = d;
            }
            return a;
        }

        private static List<float[]> LoadMask(string name)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(AssetFiles.ReadBytes("Masks/" + name + ".png"), false);
            var px = tex.GetPixels();
            var list = new List<float[]>();
            for (int v = 0; v < tex.width / 4; v++)
            {
                var a = new float[16];
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++) a[y * 4 + x] = px[(tex.height - 1 - y) * tex.width + v * 4 + x].a;
                list.Add(a);
            }
            return list;
        }

        private static void EnsureMasks()
        {
            if (blendMasks != null) return;
            var inner = LoadMask("inner"); var sides = LoadMask("sides"); var outer = LoadMask("outer"); var p1 = LoadMask("innerP1"); var p2 = LoadMask("innerP2");
            int[] rots = { -1, 0, 2, 1 };
            blendMasks = new float[4][][][];
            for (int q = 0; q < 4; q++)
            {
                int r = rots[q];
                blendMasks[q] = new float[6][][];
                blendMasks[q][0] = inner.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][1] = sides.ConvertAll(m => Turn4(m, r - 1)).ToArray();
                blendMasks[q][2] = sides.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][3] = outer.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][4] = p1.ConvertAll(m => Turn4(m, r)).ToArray();
                blendMasks[q][5] = p2.ConvertAll(m => Turn4(m, r)).ToArray();
            }
        }

        private static void ApplyMask(Color[] dst, Color[] src, int qx, int qy, float[] mask)
        {
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    int i = (7 - (qy + y)) * 8 + qx + x;
                    var mixed = Color.Lerp(dst[i], src[i], mask[y * 4 + x]);
                    mixed.a = dst[i].a;
                    dst[i] = mixed;
                }
        }

        private static readonly int[][] BlendQuarters = { new[] { 3, 0, 1 }, new[] { 1, 2, 5 }, new[] { 7, 6, 3 }, new[] { 5, 8, 7 } };

        private static int SideVariant(int x, int y, int quarter) { return TileHash(x * 4 + quarter, y * 4 + quarter) % 3; }

        private Sprite ComposeBlended(int[] t, int[] sideVariant)
        {
            var own = PixelsOfGround(t[4]);
            if (own == null) return null;
            var px = (Color[])own.Clone();
            BlendLayers(t, sideVariant, (ground, qx, qy, mask) =>
            {
                var s = PixelsOfGround(ground);
                if (s != null) ApplyMask(px, s, qx, qy, mask);
            });
            return TileAtlas.Make(px, 8, 8, 8);
        }

        private Tile AnimatedBlendTile(int[] t, int[] sideVariant, GroundAnim ga)
        {
            var own = PixelsOfGround(t[4]);
            if (own == null) return null;
            var weights = new Color[64];
            var still = new Color[64];
            for (int i = 0; i < 64; i++) weights[i] = new Color(1f, 0f, 0f, 1f);
            Color[] slideA = null, slideB = null;
            int typeA = -1, typeB = -1;
            BlendLayers(t, sideVariant, (ground, qx, qy, mask) =>
            {
                var s = PixelsOfGround(ground);
                if (s == null) return;
                GroundInfo ng;
                int channel = 0;
                if (data.Grounds.TryGetValue(ground, out ng) && ng.AnimateKind != 0 && ng.AnimateDx != 0)
                {
                    if (typeA < 0 || typeA == ground) { typeA = ground; slideA = s; channel = 1; }
                    else if (typeB < 0 || typeB == ground) { typeB = ground; slideB = s; channel = 2; }
                }
                for (int y = 0; y < 4; y++)
                    for (int x = 0; x < 4; x++)
                    {
                        int i = (7 - (qy + y)) * 8 + qx + x;
                        float m = mask[y * 4 + x], keep = 1f - m;
                        var w = weights[i];
                        w.r *= keep; w.g *= keep; w.b *= keep;
                        var c = still[i] * keep;
                        if (channel == 1) w.g += m;
                        else if (channel == 2) w.b += m;
                        else c += s[i] * m;
                        weights[i] = w; still[i] = c;
                    }
            });
            return AnimatedTile(AnimatedPicture(8, own, slideA, slideB, weights, still), ga.Slot);
        }

        private static void BlendLayers(int[] t, int[] sideVariant, System.Action<int, int, int, float[]> draw)
        {
            EnsureMasks();
            int layers = 0;
            System.Action<int, int, int, float[]> layer = (ground, qx, qy, mask) => { if (layers++ < 6) draw(ground, qx, qy, mask); };
            for (int q = 0; q < 4; q++)
            {
                int a = t[BlendQuarters[q][0]], d = t[BlendQuarters[q][1]], b = t[BlendQuarters[q][2]], c = t[4];
                if (a == c && b == c && d == c) continue;
                int qx = (q % 2) * 4, qy = (q / 2) * 4;
                var m = blendMasks[q];
                if (c == a && c == b) layer(d, qx, qy, m[3][0]);
                else if (c == a) layer(b, qx, qy, m[2][sideVariant[q] % m[2].Length]);
                else if (c == b) layer(a, qx, qy, m[1][sideVariant[q] % m[1].Length]);
                else if (a == b) layer(a, qx, qy, m[0][0]);
                else { layer(a, qx, qy, m[4][0]); layer(b, qx, qy, m[5][0]); }
            }
        }

        private const int AllSame = 0x1EF;

        private static readonly int[] TileHashPrimes = { 26171, 44789, 20333, 70429, 98257, 59393, 33961 };

        private static int TileHash(int x, int y)
        {
            long seed = (uint)((x << 16) | y) ^ 81397550u;
            return (int)(seed * TileHashPrimes[(x + y) % 7] % 0xFFFF);
        }

        private void RefreshTile(int x, int y)
        {
            int groundType = groundAt[Key(x, y)];
            GroundInfo g;
            data.Grounds.TryGetValue(groundType, out g);
            RefreshTop(x, y, g);

            if (groundType == CompositeGround)
            {
                PutTile(x, y, CompositeTile(x, y), false);
                return;
            }

            TileBase tile = null;
            bool slides = g != null && g.AnimateKind != 0 && !g.Edge.IsValid && g.Texture.IsValid;
            int mask = AllSame;
            if (g != null && g.Edge.IsValid)
            {
                mask = 0;
                for (int i = 0; i < 9; i++)
                {
                    if (i == 4) continue;
                    int nt;
                    bool same = !groundAt.TryGetValue(Key(x + i % 3 - 1, y + i / 3 - 1), out nt) || (g.SameTypeEdge ? nt == groundType : nt != EmptyGround);
                    if (same) mask |= 1 << i;
                }
            }

            if (g != null && (!g.Edge.IsValid || mask == AllSame) && g.Texture.IsValid)
            {
                var around = blendScratch;
                if (BlendTypes(x, y, g, around))
                {
                    var variants = sideScratch;
                    for (int q = 0; q < 4; q++) variants[q] = SideVariant(x, y, q);
                    var key = new BlendKey(around, variants);
                    var ga = slides ? GroundAnimFor(g) : null;
                    TileBase blended;
                    if (!blendedTiles.TryGetValue(key, out blended))
                    {
                        if (ga != null) blended = AnimatedBlendTile(around, variants, ga);
                        else
                        {
                            var bsp = ComposeBlended(around, variants);
                            if (bsp != null) { var bt = ScriptableObject.CreateInstance<Tile>(); bt.sprite = bsp; bt.colliderType = Tile.ColliderType.None; blended = bt; }
                        }
                        blendedTiles[key] = blended;
                    }
                    if (blended != null) { PutTile(x, y, blended, ga != null); return; }
                }
            }

            if (slides)
            {
                var ga = GroundAnimFor(g);
                if (ga != null) { PutTile(x, y, ga.Tile, true); return; }
            }

            int variant = g != null && mask == AllSame && g.Textures.Count > 1 ? TileHash(x, y) % g.Textures.Count : 0;
            int offset = g != null && mask == AllSame && g.RandomOffset ? (TileHash(y, x) & 63) + 1 : 0;
            long cacheKey = ((long)offset << 48) | ((long)variant << 40) | ((long)groundType << 16) | (uint)mask;
            if (!edgedTiles.TryGetValue(cacheKey, out tile))
            {
                Sprite sp = null;
                if (mask == AllSame || g == null)
                {
                    var picture = g != null && g.Textures.Count > 1 ? g.Textures[variant] : g != null ? g.Texture : new TextureRef();
                    if (picture.IsValid) sp = sheets.Get(picture.Sheet, picture.Index);
                    bool opaque = g != null && !g.Alpha;
                    if (sp != null && offset != 0) sp = ShiftedPicture(sp, (offset - 1) & 7, (offset - 1) >> 3, opaque);
                    else if (sp != null && opaque) sp = OpaqueTile(sp);
                }
                else sp = ComposeEdged(g, mask);
                if (sp != null)
                {
                    var t = ScriptableObject.CreateInstance<Tile>();
                    t.sprite = sp;
                    t.colliderType = Tile.ColliderType.None;
                    tile = t;
                }
                edgedTiles[cacheKey] = tile;
            }
            PutTile(x, y, tile, false);
        }

        private const int CompositeGround = 0xfd, EmptyGround = 0xff;
        private readonly Dictionary<string, TileBase> compositeTiles = new Dictionary<string, TileBase>();

        private int CompositeRank(int x, int y, out int type)
        {
            GroundInfo g;
            if (groundAt.TryGetValue(Key(x, y), out type) && data.Grounds.TryGetValue(type, out g)) return g.CompositePriority;
            type = -1;
            return -1;
        }

        private int CompositeQuarter(int x, int y, int dx, int dy)
        {
            int across, along, corner;
            int acrossRank = CompositeRank(x, y + dy, out across), alongRank = CompositeRank(x + dx, y, out along);
            if (acrossRank < 0 && alongRank < 0) return CompositeRank(x + dx, y + dy, out corner) < 0 ? -1 : corner;
            return acrossRank < alongRank ? along : across;
        }

        private TileBase CompositeTile(int x, int y)
        {
            int topLeft = CompositeQuarter(x, y, -1, -1), topRight = CompositeQuarter(x, y, 1, -1);
            int bottomLeft = CompositeQuarter(x, y, -1, 1), bottomRight = CompositeQuarter(x, y, 1, 1);
            string key = topLeft + "," + topRight + "," + bottomLeft + "," + bottomRight;
            TileBase tile;
            if (compositeTiles.TryGetValue(key, out tile)) return tile;

            var px = new Color[64];
            for (int row = 0; row < 8; row++)
                for (int col = 0; col < 8; col++)
                {
                    int type = row >= 4 ? (col < 4 ? topLeft : topRight) : (col < 4 ? bottomLeft : bottomRight);
                    var from = type >= 0 ? PixelsOfGround(type) : null;
                    px[row * 8 + col] = from != null ? from[row * 8 + col] : Color.black;
                }
            var made = ScriptableObject.CreateInstance<Tile>();
            made.sprite = TileAtlas.Make(px, 8, 8, 8);
            made.colliderType = Tile.ColliderType.None;
            compositeTiles[key] = made;
            return made;
        }

        private sealed class EdgeSet { public Color[] Base; public Color[][] Edge = new Color[9][], Corner = new Color[9][], Inner = new Color[9][]; public int Size; }
        private readonly Dictionary<int, EdgeSet> edgeSets = new Dictionary<int, EdgeSet>();
        private readonly Dictionary<long, TileBase> edgedTiles = new Dictionary<long, TileBase>();

        private Color[] Pixels(TextureRef r)
        {
            var sp = sheets.Get(r.Sheet, r.Index);
            return sp != null ? sp.texture.GetPixels() : null;
        }

        private static Color[] Turn(Color[] src, int size, int n)
        {
            for (; n > 0; n--)
            {
                var dst = new Color[src.Length];
                for (int py = 0; py < size; py++)
                    for (int px = 0; px < size; px++) dst[(size - 1 - px) * size + py] = src[py * size + px];
                src = dst;
            }
            return src;
        }

        private static void Quarters(Color[][] set, Color[] first, int size, int[] slots)
        {
            for (int k = 0; k < 4; k++) set[slots[k]] = Turn(first, size, k);
        }

        private EdgeSet GetEdgeSet(GroundInfo g)
        {
            EdgeSet e;
            if (edgeSets.TryGetValue(g.Type, out e)) return e;
            e = new EdgeSet { Base = Pixels(g.Texture) };
            if (e.Base != null)
            {
                e.Size = Mathf.RoundToInt(Mathf.Sqrt(e.Base.Length));
                var edge = Pixels(g.Edge);
                if (edge != null && edge.Length == e.Base.Length) Quarters(e.Edge, edge, e.Size, new[] { 3, 1, 5, 7 });
                var corner = g.Corner.IsValid ? Pixels(g.Corner) : null;
                if (corner != null && corner.Length == e.Base.Length) Quarters(e.Corner, corner, e.Size, new[] { 0, 2, 8, 6 });
                var inner = g.InnerCorner.IsValid ? Pixels(g.InnerCorner) : null;
                if (inner != null && inner.Length == e.Base.Length) Quarters(e.Inner, inner, e.Size, new[] { 0, 2, 8, 6 });
            }
            edgeSets[g.Type] = e;
            return e;
        }

        private static void Overlay(Color[] pixels, Color[] over)
        {
            if (over == null) return;
            for (int i = 0; i < pixels.Length; i++)
            {
                var o = over[i];
                if (o.a <= 0f) continue;
                var b = pixels[i];
                float a = o.a + b.a * (1f - o.a);
                pixels[i] = new Color(o.r * o.a + b.r * (1f - o.a), o.g * o.a + b.g * (1f - o.a), o.b * o.a + b.b * (1f - o.a), a);
            }
        }

        private readonly Dictionary<Sprite, Sprite> opaqueTiles = new Dictionary<Sprite, Sprite>();

        private Sprite OpaqueTile(Sprite sp)
        {
            Sprite made;
            if (opaqueTiles.TryGetValue(sp, out made)) return made;
            made = sp;
            var r = sp.textureRect;
            if (sp.texture.isReadable)
            {
                var px = sp.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
                if (System.Array.Exists(px, c => c.a < 1f)) made = TileAtlas.Make(OpaquePixels(px), (int)r.width, (int)r.height, sp.pixelsPerUnit);
            }
            opaqueTiles[sp] = made;
            return made;
        }

        private static Color[] OpaquePixels(Color[] px)
        {
            var o = new Color[px.Length];
            for (int i = 0; i < px.Length; i++) o[i] = new Color(px[i].r * px[i].a, px[i].g * px[i].a, px[i].b * px[i].a, 1f);
            return o;
        }

        private Sprite ShiftedPicture(Sprite sp, int ox, int oy, bool opaque)
        {
            var r = sp.textureRect;
            int w = (int)r.width, h = (int)r.height;
            if (!sp.texture.isReadable || w % 8 != 0 || h % 8 != 0) return opaque ? OpaqueTile(sp) : sp;
            var src = sp.texture.GetPixels((int)r.x, (int)r.y, w, h);
            var px = new Color[src.Length];
            int dx = ox * w / 8, dy = oy * h / 8;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) px[y * w + x] = src[((y + dy) % h) * w + (x + dx) % w];
            return TileAtlas.Make(opaque ? OpaquePixels(px) : px, w, h, sp.pixelsPerUnit);
        }

        private Sprite ComposeEdged(GroundInfo g, int mask)
        {
            var e = GetEdgeSet(g);
            if (e.Base == null) return null;
            System.Func<int, bool> same = i => (mask & (1 << i)) != 0;
            var px = (Color[])e.Base.Clone();
            foreach (int i in new[] { 1, 3, 5, 7 }) if (!same(i)) Overlay(px, e.Edge[i]);
            if (e.Corner[0] != null)
            {
                if (same(3) && same(1) && !same(0)) Overlay(px, e.Corner[0]);
                if (same(1) && same(5) && !same(2)) Overlay(px, e.Corner[2]);
                if (same(5) && same(7) && !same(8)) Overlay(px, e.Corner[8]);
                if (same(3) && same(7) && !same(6)) Overlay(px, e.Corner[6]);
            }
            if (e.Inner[0] != null)
            {
                if (!same(3) && !same(1)) Overlay(px, e.Inner[0]);
                if (!same(1) && !same(5)) Overlay(px, e.Inner[2]);
                if (!same(5) && !same(7)) Overlay(px, e.Inner[8]);
                if (!same(3) && !same(7)) Overlay(px, e.Inner[6]);
            }
            return TileAtlas.Make(px, e.Size, e.Size, e.Size);
        }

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
            }
        }

        private const int ItemDataSlots = 28;

        public static void ApplyStats(WorldObject o, ObjectStats s)
        {
            o.LookVersion++;
            foreach (var v in s.Stats)
            {
                if (v.IsText)
                {
                    if (v.Type == StatsType.Name) o.Name = v.Str;
                    else if (v.Type == StatsType.InvData9 && o.Info != null && o.Info.Class == "Pet") o.Name = v.Str;
                    else if (v.Type == StatsType.Guild) o.Guild = v.Str ?? "";
                    else if (v.Type == StatsType.DungeonModifiers) o.DungeonMods = v.Str;
                    else if (v.Type >= StatsType.InvData0 && v.Type <= StatsType.InvData11)
                    {
                        int slot = v.Type - StatsType.InvData0;
                        if (o.ItemData == null) { o.ItemData = new ItemDataInfo[ItemDataSlots]; o.ItemDataRaw = new string[ItemDataSlots]; }
                        if (!string.Equals(o.ItemDataRaw[slot], v.Str)) { o.ItemDataRaw[slot] = v.Str; o.ItemData[slot] = ItemDataInfo.Parse(v.Str); }
                    }
                    else if (v.Type == StatsType.BackpackData)
                    {
                        if (o.ItemData == null) { o.ItemData = new ItemDataInfo[ItemDataSlots]; o.ItemDataRaw = new string[ItemDataSlots]; }
                        var parts = (v.Str ?? "").Split('\u001e');
                        for (int k = 0; k < ItemDataSlots - 12; k++)
                        {
                            string json = k < parts.Length ? parts[k] : "{}";
                            if (!string.Equals(o.ItemDataRaw[12 + k], json)) { o.ItemDataRaw[12 + k] = json; o.ItemData[12 + k] = ItemDataInfo.Parse(json); }
                        }
                    }
                }
                else
                {
                    o.Stats[v.Type] = v.Int;
                    if (StatValue.IsQuickSlot(v.Type)) o.QuickCounts[v.Type - StatsType.QuickSlot0] = v.Second;
                }
            }
            if (Current != null) Current.UpdateLook(o);
        }

        private static int Stat(WorldObject o, StatsType type, int fallback) { int v; return o.Stats.TryGetValue(type, out v) ? v : fallback; }

        private void UpdateLook(WorldObject o)
        {
            o.LookVersion++;
            if (o.Info == null || o.Renderer == null) return;
            if (IsMerchant(o)) { UpdateMerchandise(o); return; }
            int tex1 = Stat(o, StatsType.Texture1, o.Info.Tex1), tex2 = Stat(o, StatsType.Texture2, o.Info.Tex2), skin = Stat(o, StatsType.Skin, -1);
            if (o.Info.Class == "Pet") skin = Stat(o, StatsType.PetSkin, -1);
            if (o.IsSelf && dyePreview != null)
            {
                if (dyePreview.HasTex1) tex1 = dyePreview.Tex1;
                if (dyePreview.HasTex2) tex2 = dyePreview.Tex2;
            }
            if (SetLookHidden(o)) skin = Stat(o, StatsType.BaseSkin, -1);
            if (o.IsSelf && skinPreview > 0) skin = skinPreview;
            bool hexChange = HexLook(o, ref skin, ref tex1, ref tex2);
            if (PetStasisLook(o, ref skin)) hexChange = true;
            int style = Stat(o, StatsType.PresentationStyle, 0);
            if (style != o.ShownStyle) { o.ShownStyle = style; RunStyle(o, style); }
            int alt = o.StyleAlt >= 0 ? o.StyleAlt : Stat(o, StatsType.AltTextureIndex, 0);
            if (tex1 == o.ShownTex1 && tex2 == o.ShownTex2 && skin == o.ShownSkin && alt == o.ShownAlt) return;
            int burst;
            if (skin != o.ShownSkin && o.ShownSkin != -1 && skin > 0 && !hexChange && data.SetSkinColors.TryGetValue(skin, out burst))
            {
                SetSkinBursts++;
                Fx.LevelUp(o, new Color(((burst >> 16) & 255) / 255f, ((burst >> 8) & 255) / 255f, (burst & 255) / 255f));
            }
            o.ShownTex1 = tex1; o.ShownTex2 = tex2; o.ShownSkin = skin; o.ShownAlt = alt;
            var picture = o.Info.TextureFor(o.Id);
            TextureRef altPicture;
            if (alt != 0 && o.Info.AltTextures != null && o.Info.AltTextures.TryGetValue(alt, out altPicture)) picture = altPicture;
            ObjectInfo worn;
            if (skin > 0 && data.Objects.TryGetValue(skin, out worn) && worn.Texture.IsValid) picture = worn.Texture;
            o.ClearPicture = picture.Sheet == "invisible";
            if (picture.Animated)
            {
                var anim = CharAnim.Get(sheets, picture.Sheet, picture.Index, tex1, tex2);
                if (anim != null) o.Anim = anim;
                return;
            }
            if (o.Flat && !o.Info.DrawOnGround) return;
            o.Anim = null;
            o.BaseSprite = sheets.Get(picture.Sheet, picture.Index, !o.Flat);
            ShowPicture(o, o.BaseSprite);
        }

        private List<int> hexForms;

        private bool HexLook(WorldObject o, ref int skin, ref int tex1, ref int tex2)
        {
            bool wasHex = o.HexSkin != 0 && o.ShownSkin == o.HexSkin;
            if (!o.Info.IsPlayer || (Stat(o, StatsType.Effects, 0) & (1 << 27)) == 0) { o.HexSkin = 0; return wasHex; }
            if (o.HexSkin == 0)
            {
                if (hexForms == null)
                {
                    hexForms = new List<int>();
                    foreach (var info in data.Objects.Values) if (info.Group == "Hexable" && info.Texture.IsValid) hexForms.Add(info.Type);
                    hexForms.Sort();
                }
                if (hexForms.Count == 0) return wasHex;
                o.HexSkin = hexForms[Random.Range(0, hexForms.Count)];
            }
            skin = o.HexSkin; tex1 = 0; tex2 = 0;
            return true;
        }

        public const int DisabledPetSkin = 0x8090;
        private const int FxStasis = 1 << 21, FxStasisImmune = 1 << 22;

        private bool PetStasisLook(WorldObject o, ref int skin)
        {
            int fx = o.Info.Class == "Pet" ? Stat(o, StatsType.Effects, 0) : 0;
            o.StasisGrey = (fx & FxStasis) != 0;
            if ((fx & (FxStasis | FxStasisImmune)) == 0) return o.ShownSkin == DisabledPetSkin && skin != DisabledPetSkin;
            skin = DisabledPetSkin;
            return o.ShownSkin != DisabledPetSkin;
        }

        private static void RunStyle(WorldObject o, int style)
        {
            o.StyleAlt = -1; o.StyleAnim = null; o.StyleArcane = null; o.StyleOffMap = false;
            StyleDef sd;
            if (style == 0 || o.Info.Styles == null || !o.Info.Styles.TryGetValue(style, out sd)) return;
            foreach (var step in sd.Steps)
            {
                AnimDef anim;
                string arcane;
                if (step.Action == "SetAltTexture") o.StyleAlt = step.AltTextureId;
                else if (step.Action == "SetHud") o.StyleOffMap = !step.Visible;
                else if (step.Action == "SetArcaneStyle" && step.AnimId != null && o.Info.ArcaneStyleIds != null && o.Info.ArcaneStyleIds.TryGetValue(step.AnimId, out arcane))
                    o.StyleArcane = arcane;
                else if (step.Action == "SetAnimation" && step.AnimId != null && o.Info.NamedAnimations != null && o.Info.NamedAnimations.TryGetValue(step.AnimId, out anim))
                {
                    o.StyleAnim = anim; o.StyleAnimPlays = step.Plays; o.StyleAnimPeriodMs = step.PeriodMs;
                    o.StyleAnimStartMs = (int)(Time.time * 1000f);
                }
            }
        }

        private ObjectInfo dyePreview;
        private int skinPreview = -1;
        private static readonly Dictionary<Sprite, Sprite> merchandiseSprites = new Dictionary<Sprite, Sprite>();
        private static bool IsMerchant(WorldObject o) { return o.Info != null && o.Info.Class == "Merchant" && !o.SellsNothing; }

        private void UpdateMerchandise(WorldObject merchant)
        {
            int type = Stat(merchant, StatsType.MerchantMerchandiseType, -1);
            if (type == merchant.ShownMerchandise) return;
            if (merchant.ShownMerchandise == -1 && Stat(merchant, StatsType.MerchantRemainingMinute, -1) == int.MaxValue) merchant.AppearStart = Time.time;
            merchant.ShownMerchandise = type;
            ObjectInfo item; Sprite picture = null;
            if (data.Objects.TryGetValue(type, out item) && item.Texture.IsValid)
            {
                var source = sheets.Picture(item);
                if (source != null && !merchandiseSprites.TryGetValue(source, out picture))
                {
                    picture = Sprite.Create(source.texture, source.rect, new Vector2(0.5f, 0f), source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                    merchandiseSprites[source] = picture;
                }
            }
            merchant.BaseSprite = picture; ShowPicture(merchant, picture);
        }

        private void UpdateShopPreview(WorldObject player)
        {
            dyePreview = null; skinPreview = -1;
            if (player == null) return;
            float distance = 1f;
            foreach (var merchant in near)
            {
                if (!IsMerchant(merchant)) continue;
                float d = (merchant.Position - player.Position).sqrMagnitude;
                if (d >= distance) continue;
                distance = d; dyePreview = null; skinPreview = -1;
                ObjectInfo item, worn;
                if (!data.Objects.TryGetValue(Stat(merchant, StatsType.MerchantMerchandiseType, -1), out item)) continue;
                foreach (var activation in item.Activates)
                {
                    if (activation.Kind == "Dye") dyePreview = item;
                    else if (activation.Kind == "UnlockSkin")
                    {
                        int skin = (int)activation.Number("skinType", -1f);
                        if (data.Objects.TryGetValue(skin, out worn) && worn.PlayerClass == player.Type) skinPreview = skin;
                    }
                }
            }
            UpdateLook(player);
        }

        public Sprite PictureOf(WorldObject o)
        {
            if (o.Anim != null && o.Anim.Portrait != null) return o.Anim.PortraitNow;
            return o.Info != null && o.Info.Texture.IsValid ? sheets.Picture(o.Info) : null;
        }

        private void UpdateEffects(float dt)
        {
            for (int i = 0; i < near.Count; i++)
            {
                var o = near[i];
                if (o.Dead || o.Unseen) continue;
                if (o.Info != null && (o.Info.Effect.Length > 0 || o.Info.AltEffects != null) && o.Go != null) Fx.Emit(o, dt);
                int fx, fx2;
                if (o.Go != null && ((o.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & (1 << 17)) != 0) ||
                    (o.Stats.TryGetValue(StatsType.Effects2, out fx2) && (fx2 & CombatSystem.Fx2Energized) != 0)))
                    Fx.Healing(o, dt);
                else o.HealingClock = 0f;
            }
            FrameLog.Site("fx:emit");
            Fx.Update(dt);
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

        public bool StopsShot(float serverX, float serverY, float radius, bool mine, bool passesCover)
        {
            int x = Mathf.FloorToInt(serverX), y = Mathf.FloorToInt(serverY), ground, mask;
            long k = Key(x, y);
            if (ShotCover.GroundStops(groundAt.TryGetValue(k, out ground) && ground != EmptyGround)) return true;
            return shotStops.TryGetValue(k, out mask) && (mask & ShotCover.Bit(mine, passesCover)) != 0
                && ShotCover.AtObject(serverX, serverY, x + 0.5, y + 0.5, radius);
        }

        private int Jitter(AnimDef d)
        {
            return d.JitterMs == 0 ? d.PeriodMs : (d.PeriodMs - d.JitterMs) + (int)(2f * Random.value * d.JitterMs);
        }

        private int NextStart(AnimDef d, int now)
        {
            if (d.Sync && d.PeriodMs > 0) return (now / d.PeriodMs) * d.PeriodMs + d.PeriodMs;
            return now + Jitter(d);
        }

        private bool RunningFrame(WorldObject o, AnimDef d, int now)
        {
            var st = o.Frames;
            var frame = d.Frames[st.FrameId];
            while (now - st.FrameStart > frame.TimeMs)
            {
                if (st.FrameId >= d.Frames.Count - 1)
                {
                    if (d.Once) break;
                    return false;
                }
                st.FrameStart += frame.TimeMs;
                st.FrameId++;
                frame = d.Frames[st.FrameId];
                st.HasFrame = false;
            }
            if (!st.HasFrame)
            {
                st.Frame = frame.Textures[Random.Range(0, frame.Textures.Count)];
                st.HasFrame = true;
            }
            return true;
        }

        private static bool StyleFrame(WorldObject o, WorldObject.AnimState st, int now)
        {
            var d = o.StyleAnim;
            int total = 0;
            foreach (var f in d.Frames) total += f.TimeMs;
            int t = now - o.StyleAnimStartMs;
            if (t >= total)
            {
                if (o.StyleAnimPeriodMs <= 0 && total > 0 && (o.StyleAnimPlays <= 0 || t < (long)total * o.StyleAnimPlays)) t %= total;
                else if (o.StyleAnimPeriodMs > 0)
                {
                    if (t >= o.StyleAnimPeriodMs) { o.StyleAnimStartMs += o.StyleAnimPeriodMs; t -= o.StyleAnimPeriodMs; }
                    if (t >= total) return false;
                }
                else { o.StyleAnim = null; return false; }
            }
            int i = 0;
            while (i < d.Frames.Count - 1 && t >= d.Frames[i].TimeMs) { t -= d.Frames[i].TimeMs; i++; }
            var frame = d.Frames[i];
            if (!st.HasFrame || !frame.Textures.Contains(st.Frame))
            {
                st.Frame = frame.Textures[Random.Range(0, frame.Textures.Count)];
                st.HasFrame = true;
            }
            return true;
        }

        private void AnimateFrames(WorldObject o)
        {
            var defs = o.Info.Animations;
            int now = (int)(Time.time * 1000f);
            if (o.Frames == null)
            {
                o.Frames = new WorldObject.AnimState { Next = new int[defs.Count] };
                for (int i = 0; i < defs.Count; i++)
                    o.Frames.Next[i] = defs[i].Sync && defs[i].PeriodMs > 0 ? (now / defs[i].PeriodMs) * defs[i].PeriodMs : now + Jitter(defs[i]) + (int)(200f * Random.value);
            }
            var st = o.Frames;
            bool showing = o.StyleAnim != null && StyleFrame(o, st, now);
            if (!showing && st.Running >= 0)
            {
                showing = RunningFrame(o, defs[st.Running], now);
                if (!showing) st.Running = -1;
            }
            if (!showing)
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    if (now <= st.Next[i]) continue;
                    int start = st.Next[i];
                    st.Next[i] = NextStart(defs[i], now);
                    if (defs[i].Prob.CompareTo(1f) != 0 && Random.value > defs[i].Prob) continue;
                    st.Running = i; st.FrameId = 0; st.FrameStart = start; st.HasFrame = false;
                    showing = RunningFrame(o, defs[i], now);
                    if (!showing) st.Running = -1;
                    break;
                }
            }

            if (o.Faces != null)
            {
                var sprite = sheets.Get(showing ? st.Frame : o.Info.TextureFor(o.Id));
                if (sprite != null) for (int k = 1; k < o.Faces.Length; k++) if (o.Faces[k] != null && o.Faces[k].sprite != sprite) o.Faces[k].sprite = sprite;
            }
            else if (o.ModelRenderer != null && o.Model != null && !string.IsNullOrEmpty(o.Info.Model))
            {
                var sprite = sheets.Get(showing ? st.Frame : o.Info.TextureFor(o.Id));
                if (sprite != null) o.ModelRenderer.sharedMaterial = ModelData.ModelMaterial(sprite.texture, o.Info.Model);
            }
            else if (o.Renderer != null && o.Renderer.sprite != null || o.Renderer != null && showing)
            {
                var sprite = showing ? sheets.Get(st.Frame, !o.Flat) : o.BaseSprite;
                if (sprite != null) ShowPicture(o, sprite);
            }
        }

        private static void TrackMovement(WorldObject o)
        {
            var d = o.Position - o.LastPos;
            o.LastPos = o.Position;
            if (d.sqrMagnitude < 1e-9f) return;
            float len = d.magnitude / (Mathf.Max(Time.deltaTime, 0.0001f) * 1000f);
            if (len > 0.05f) return;
            o.MoveLen = o.MoveLen > 0f ? Mathf.Lerp(o.MoveLen, len, 0.2f) : len;
            o.MoveVec = Vector2.Lerp(o.MoveVec.sqrMagnitude > 0f && Time.time - o.LastMoveTime < 0.12f ? o.MoveVec : d.normalized, d.normalized, 0.15f);
            o.MoveAngle = Mathf.Atan2(o.MoveVec.y, o.MoveVec.x);
            o.LastMoveTime = Time.time;
        }

        private static Sprite AnimFrame(WorldObject o) { return AnimFrameAt(o, (int)(Time.time * 1000f)); }

        internal static Sprite AnimFrameAt(WorldObject o, int now)
        {
            int action = CharAnim.Stand;
            float p = 0f;
            bool player = o.Info != null && o.Info.IsPlayer;
            if (now < o.AttackStartMs + o.AttackPeriodMs || now < o.AttackHoldUntilMs)
            {
                if (o.Info == null || !o.Info.DontFaceAttacks) o.Facing = o.AttackAngle;
                action = CharAnim.Attack;
                p = ((now - o.AttackStartMs) % o.AttackPeriodMs) / (float)o.AttackPeriodMs;
            }
            else if (now / 1000f - o.LastMoveTime < 0.12f)
            {
                if (o.Info == null || !o.Info.DontFaceMovement) o.Facing = o.MoveAngle;
                action = player ? CharAnim.PlayerWalk : CharAnim.Walk;
                float period = !player ? CharAnim.WalkPeriodMs(o.MoveLen) : o.WalkPeriodMs > 0f ? o.WalkPeriodMs : CharAnim.PlayerWalkPeriodMs(o.MoveLen);
                p = (now % period) / period;
            }
            return o.Anim.Pick(o.Facing + Yaw * Mathf.Deg2Rad, action, p, ref o.Sector);
        }

        public static bool Hallucinating;
        public static WorldView Current;
        private List<ObjectInfo> hallPool;

        private void Hallucinate(WorldObject o)
        {
            if (o.Renderer == null) return;
            if (hallPool == null)
            {
                hallPool = new List<ObjectInfo>();
                foreach (var info in data.Objects.Values)
                    if (info.Texture.IsValid && string.IsNullOrEmpty(info.Model) && !info.Static && !info.DrawOnGround && (info.IsEnemy || info.IsPlayer || info.Class == "Character")) hallPool.Add(info);
            }
            if (hallPool.Count == 0) return;
            if (o.HallSprite == null || Time.time > o.HallNext)
            {
                o.HallNext = Time.time + 0.8f + Random.value * 1.2f;
                var cur = o.Shown ?? o.Renderer.sprite;
                float want = cur != null && o.Info != null ? cur.bounds.size.x * o.Info.Scale : 0f;
                for (int tries = 0; tries < 25; tries++)
                {
                    var pick = hallPool[Random.Range(0, hallPool.Count)];
                    var sp = sheets.Get(pick.Texture.Sheet, pick.Texture.Index, true);
                    if (sp == null) continue;
                    float size = sp.bounds.size.x * pick.Scale;
                    if (want > 0f && Mathf.Abs(size - want) > want * 0.25f) continue;
                    o.HallSprite = sp; break;
                }
            }
            if (o.HallSprite != null && o.Shown != o.HallSprite) ShowPicture(o, o.HallSprite);
        }

        private static void ShowPicture(WorldObject o, Sprite sprite, int sunkRows = 0)
        {
            if (o.Flat || sprite == null)
            {
                o.Shown = null;
                if (o.Renderer.sprite == sprite) return;
                o.Renderer.sprite = sprite;
                o.Renderer.forceRenderingOff = Blank(sprite);
                return;
            }
            if (sprite == o.Shown && sunkRows == o.ShownSunk) return;
            o.Shown = sprite; o.ShownSunk = sunkRows;
            var drawn = Padded(sprite);
            if (sunkRows > 0) drawn = Sunk(drawn, sunkRows + Pad * TexelScale(sprite));
            o.Renderer.sprite = drawn;
            o.Renderer.forceRenderingOff = Blank(sprite);
            if (o.StyleShown != 0) o.LookApplied = false;
            var m = SpriteMaterial(sprite);
            if (o.Renderer.sharedMaterial != m) o.Renderer.sharedMaterial = m;
        }

        private static readonly Dictionary<int, Material> spriteMaterials = new Dictionary<int, Material>();
        private static MaterialPropertyBlock flashBlock;
        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor"), FlashAmountId = Shader.PropertyToID("_FlashAmount");

        private static int TexelScale(Sprite sp) { return Mathf.Max(1, Mathf.RoundToInt(sp.pixelsPerUnit / 8f)); }

        private static Material SpriteMaterial(Sprite sp) { return SpriteMaterial(TexelScale(sp)); }

        internal static Material ShotMaterial { get { return SpriteMaterial(1); } }

        private static Material SpriteMaterial(int scale)
        {
            int key = scale;
            Material m;
            if (spriteMaterials.TryGetValue(key, out m)) return m;
            var shader = Shader.Find("ExaltedSanctum/Sprite Outline");
            if (shader == null) { Debug.LogError("ExaltedSanctum/Sprite Outline shader is missing from the build"); shader = Shader.Find("Sprites/Default"); }
            m = new Material(shader);
            m.SetFloat("_TexelScale", scale);
            m.SetFloat("_FlashAmount", 0f);
            spriteMaterials[key] = m;
            return m;
        }

        private static readonly Dictionary<Sprite, bool> blank = new Dictionary<Sprite, bool>();

        internal static bool Blank(Sprite sp)
        {
            if (sp == null) return false;
            bool b;
            if (blank.TryGetValue(sp, out b)) return b;
            b = false;
            try
            {
                var t = sp.texture;
                var r = sp.textureRect;
                int w = t.width, x0 = Mathf.FloorToInt(r.x), y0 = Mathf.FloorToInt(r.y), x1 = Mathf.CeilToInt(r.xMax), y1 = Mathf.CeilToInt(r.yMax);
                if (t.format == TextureFormat.RGBA32 && t.isReadable)
                {
                    var px = t.GetPixelData<Color32>(0);
                    b = true;
                    for (int y = y0; y < y1 && b; y++)
                        for (int x = x0; x < x1; x++)
                            if (px[y * w + x].a != 0) { b = false; break; }
                }
            }
            catch (System.Exception) { b = false; }
            blank[sp] = b;
            return b;
        }

        private static readonly Dictionary<Sprite, Sprite> outlined = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> padded = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<Sprite, Sprite> halos = new Dictionary<Sprite, Sprite>();
        private static readonly Dictionary<KeyValuePair<Sprite, int>, Sprite> sunk = new Dictionary<KeyValuePair<Sprite, int>, Sprite>();

        private const int Pad = 2;

        private static Sprite Padded(Sprite sp)
        {
            Sprite result;
            if (padded.TryGetValue(sp, out result)) return result;
            int p = Pad * TexelScale(sp), w = (int)sp.rect.width, h = (int)sp.rect.height, bw = w + 2 * p, bh = h + 2 * p;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            var px = new Color[bw * bh];
            for (int y = 0; y < h; y++) System.Array.Copy(src, y * w, px, (y + p) * bw + p, w);
            result = PictureAtlas.Make(px, bw, bh, new Vector2((sp.pivot.x + p) / bw, (sp.pivot.y + p) / bh), sp.pixelsPerUnit, TexelScale(sp), FilterMode.Point, Color.clear,
                CharAnim.MovingFrames.Contains(sp));
            padded[sp] = result;
            if (CharAnim.Redyed == null) CharAnim.Redyed = Repad;
            return result;
        }

        private static void Repad(Sprite sp, Color[] px)
        {
            Sprite result;
            if (!padded.TryGetValue(sp, out result)) return;
            int p = Pad * TexelScale(sp), w = (int)sp.rect.width, h = (int)sp.rect.height;
            PictureAtlas.Rewrite(result, p, p, w, h, px.Length == w * h ? px : sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h));
        }

        internal static Sprite OutlinedPicture(Sprite sp)
        {
            Sprite result;
            if (outlined.TryGetValue(sp, out result)) return result;
            int w = (int)sp.rect.width, h = (int)sp.rect.height;
            const int k = 4;
            int bw = w * k + 2, bh = h * k + 2;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            System.Func<int, int, bool> solid = (x, y) => x >= 0 && y >= 0 && x < bw - 2 && y < bh - 2 && src[(y / k) * w + x / k].a > 0f;
            var px = new Color[bw * bh];
            for (int y = 0; y < bh; y++)
                for (int x = 0; x < bw; x++)
                {
                    int sx = x - 1, sy = y - 1;
                    if (solid(sx, sy)) px[y * bw + x] = src[(sy / k) * w + sx / k];
                    else if (solid(sx - 1, sy) || solid(sx + 1, sy) || solid(sx, sy - 1) || solid(sx, sy + 1)) px[y * bw + x] = new Color(0f, 0f, 0f, 0.64f);
                }
            var t = new Texture2D(bw, bh, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(px);
            t.Apply(false, false);
            var pivot = new Vector2((sp.pivot.x * k + 1f) / bw, (sp.pivot.y * k + 1f) / bh);
            result = Sprite.Create(t, new Rect(0, 0, bw, bh), pivot, sp.pixelsPerUnit * k, 0, SpriteMeshType.FullRect);
            outlined[sp] = result;
            return result;
        }

        private static Sprite Halo(Sprite sp)
        {
            Sprite result;
            if (halos.TryGetValue(sp, out result)) return result;
            const float perUnit = 16f;
            const int pad = 7, radius = 2, passes = 2;
            int w = (int)sp.rect.width, h = (int)sp.rect.height;
            int sw = Mathf.CeilToInt(w / sp.pixelsPerUnit * perUnit), sh = Mathf.CeilToInt(h / sp.pixelsPerUnit * perUnit);
            int bw = sw + pad * 2, bh = sh + pad * 2;
            var src = sp.texture.GetPixels((int)sp.rect.x, (int)sp.rect.y, w, h);
            var a = new float[bw * bh];
            for (int y = 0; y < sh; y++)
                for (int x = 0; x < sw; x++)
                    a[(y + pad) * bw + x + pad] = src[Mathf.Min(h - 1, y * h / sh) * w + Mathf.Min(w - 1, x * w / sw)].a;
            for (int pass = 0; pass < passes * 2; pass++)
            {
                int dx = pass % 2 == 0 ? 1 : 0, dy = 1 - dx;
                var b = new float[a.Length];
                for (int y = 0; y < bh; y++)
                    for (int x = 0; x < bw; x++)
                    {
                        float sum = 0f;
                        for (int r = -radius; r <= radius; r++)
                        {
                            int nx = x + dx * r, ny = y + dy * r;
                            if (nx >= 0 && ny >= 0 && nx < bw && ny < bh) sum += a[ny * bw + nx];
                        }
                        b[y * bw + x] = sum / (radius * 2 + 1);
                    }
                a = b;
            }
            var px = new Color[a.Length];
            for (int i = 0; i < a.Length; i++) px[i] = new Color(1f, 1f, 1f, Mathf.Clamp01(a[i] * 2f));
            var pivot = new Vector2((sp.pivot.x / sp.pixelsPerUnit * perUnit + pad) / bw, (sp.pivot.y / sp.pixelsPerUnit * perUnit + pad) / bh);
            result = PictureAtlas.Make(px, bw, bh, pivot, perUnit, 1, FilterMode.Bilinear, new Color(1f, 1f, 1f, 0f));
            halos[sp] = result;
            return result;
        }

        private static Sprite Sunk(Sprite sp, int rows)
        {
            var key = new KeyValuePair<Sprite, int>(sp, rows);
            Sprite result;
            if (sunk.TryGetValue(key, out result)) return result;
            result = Sprite.Create(sp.texture, new Rect(sp.rect.x, sp.rect.y + rows, sp.rect.width, sp.rect.height - rows), new Vector2(0.5f, 0f), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            sunk[key] = result;
            return result;
        }

        public int OwnSinkLevel;
        public const int SinkMax = 18;
        private const float SinkFull = 0.25f, SinkMaskTop = 0.04f;

        internal int SinkOf(WorldObject o)
        {
            if (o.Info == null || FlyingNow(o) || o.Info.Static) return 0;
            if (noSink.Contains(Key(Mathf.FloorToInt(o.Position.x), Mathf.FloorToInt(o.Position.y)))) return 0;
            var tile = GroundAt(o.Position.x, o.Position.y);
            int square = tile != null && tile.Sink ? (tile.Edge.IsValid ? 6 : 12) : 0;
            return square + (o.IsSelf ? OwnSinkLevel : Stat(o, StatsType.SinkOffset, 0));
        }

        internal static float SinkCutTiles(WorldObject o)
        {
            if (o.Shown == null || o.ShownSunk <= 0 || o.Go == null) return 0f;
            return o.ShownSunk / o.Shown.pixelsPerUnit * o.Go.transform.localScale.y;
        }

        internal static float SinkDepthOf(int sink) { return Mathf.Min(sink, SinkMax) * SinkFull / SinkMax; }

        private static int SinkRows(float depth, Sprite frame)
        {
            if (depth <= SinkMaskTop || frame == null) return 0;
            float texels = (depth - SinkMaskTop) * 8f / SpriteUnit;
            return Mathf.Min(Mathf.RoundToInt(texels * TexelScale(frame)), (int)frame.rect.height - 1);
        }

        private void UpdateGlow(WorldObject o)
        {
            int color = Stat(o, StatsType.Glowing, -1);
            if (color <= 0) { if (o.Glow != null) o.Glow.enabled = false; return; }
            if (o.Glow == null)
            {
                var g = new GameObject("glow");
                g.transform.SetParent(o.Go.transform, false);
                o.Glow = g.AddComponent<SpriteRenderer>();
            }
            o.Glow.enabled = true;
            if (color != o.GlowColor)
            {
                o.GlowColor = color;
                o.Glow.color = new Color(((color >> 16) & 255) / 255f, ((color >> 8) & 255) / 255f, (color & 255) / 255f, 0.3f);
            }
            if (o.Renderer.sprite != null) o.Glow.sprite = Halo(o.Renderer.sprite);
            o.Glow.sortingOrder = o.Renderer.sortingOrder - 2;
        }

        internal static void AppearFactors(float t, out float fade, out float size, ref float start)
        {
            fade = Mathf.Clamp01(t / 0.5f);
            if (t >= 1f) { size = 1f; fade = 1f; start = -1f; return; }
            if (t < 0.5f) { float k = t / 0.5f; size = Mathf.Lerp(1f, 1.5f, 1f - (1f - k) * (1f - k)); }
            else { float k = (t - 0.5f) / 0.5f; size = Mathf.Lerp(1.5f, 1f, k * k); }
        }

        private static float priorityStep = 8f;
        internal static float PriorityStepForCheck { get { return priorityStep; } }
        private const float PriorityPixels = 144f;

        internal static bool MovingNow(WorldObject o) { return Time.time - o.LastMoveTime < 0.12f; }

        internal static float ZOf(WorldObject o)
        {
            var i = o.Info;
            if (i == null) return 0f;
            return i.HasWhileMoving && MovingNow(o) ? i.MovingZ : i.Z;
        }

        internal static bool FlyingNow(WorldObject o)
        {
            var i = o.Info;
            if (i == null) return false;
            return i.HasWhileMoving && MovingNow(o) ? i.MovingFlying : i.Flying;
        }

        private static readonly int GlowAlphaId = Shader.PropertyToID("_GlowAlpha"), OutlineColorId = Shader.PropertyToID("_OutlineColor");
        private static readonly int OutlineColor2Id = Shader.PropertyToID("_OutlineColor2");
        private static readonly int GreyscaleId = Shader.PropertyToID("_Greyscale");
        private static readonly Color ShockOutline = new Color(0f, 0f, 0f, 1f), ShockOutline2 = new Color(0.49f, 0.976f, 1f, 1f);

        private static void ApplyLook(WorldObject o)
        {
            if (flashBlock == null) flashBlock = new MaterialPropertyBlock();
            o.Renderer.GetPropertyBlock(flashBlock);
            if (o.Info.NoGlow) flashBlock.SetFloat(GlowAlphaId, 0f);
            if (o.Info.NoOutline) flashBlock.SetColor(OutlineColorId, Color.clear);
            if (o.ShockShown) { flashBlock.SetColor(OutlineColorId, ShockOutline); flashBlock.SetColor(OutlineColor2Id, ShockOutline2); }
            flashBlock.SetFloat(GreyscaleId, o.GreyShown ? 1f : 0f);
            if (Current != null) StyleLook(flashBlock, Current.data.ArcaneStyles.Find(o.StyleShown));
            if (o.StyleShown != 0) StyleRect(flashBlock, o);
            o.Renderer.SetPropertyBlock(flashBlock);
            o.LookApplied = true;
        }

        private static readonly int InnerGlowId = Shader.PropertyToID("_InnerGlow"), PulseColorId = Shader.PropertyToID("_PulseColor"),
            PulseSpeedId = Shader.PropertyToID("_PulseSpeed"), HoloColorId = Shader.PropertyToID("_HoloColor"),
            HoloFrequencyId = Shader.PropertyToID("_HoloFrequency"), HoloSpeedId = Shader.PropertyToID("_HoloSpeed");

        internal static void StyleLook(MaterialPropertyBlock block, ExaltedSanctum.Protocol.ArcaneStyles.Style s)
        {
            bool on = s != null && s.Drawable;
            block.SetColor(InnerGlowId, on ? StyleColour(s.InnerGlow) : Color.clear);
            block.SetColor(PulseColorId, on ? StyleColour(s.Pulse) : Color.clear);
            block.SetColor(HoloColorId, on ? StyleColour(s.Holo) : Color.clear);
            block.SetFloat(PulseSpeedId, on ? s.PulseSpeed : 1f);
            block.SetFloat(HoloFrequencyId, on ? s.HoloFrequency : 0.7f);
            block.SetFloat(HoloSpeedId, on ? s.HoloSpeed : 10f);
            ArcaneStyleLook.Set(block, on ? s : null);
        }

        internal static Color StyleColour(float[] c) { return c == null ? Color.clear : new Color(c[0], c[1], c[2], c[3]); }

        internal static bool OldPlace;
        private static bool drawShadows = true, hidePlayers;
        internal static bool DrawShadows { get { return drawShadows; } }

        private static void PlaceAt(WorldObject o, Vector3 pos, Transform t = null)
        {
            if (!OldPlace && pos.x.CompareTo(o.PlacedAt.x) == 0 && pos.y.CompareTo(o.PlacedAt.y) == 0 && pos.z.CompareTo(o.PlacedAt.z) == 0) return;
            (t != null ? t : o.Go.transform).position = pos; o.PlacedAt = pos;
        }

        private static bool Place(WorldObject o)
        {
            if (o.Go == null) return false;
            var at = ToWorld(o.Position);
            var pos = o.IsSelf ? CameraSpot(at) : at;
            if (o.Flat)
            {
                PlaceAt(o, pos);
                if (o.Info == null || !o.Info.DrawOnGround) return false;
                float size = ObjectScale(o);
                if (size.CompareTo(o.PlacedScale) != 0) { o.Go.transform.localScale = Vector3.one * size; o.PlacedScale = size; }
                return false;
            }
            float z = ZOf(o);
            if (z != 0f) pos += new Vector3(0f, 0f, -z);
            float now = Time.time;
            bool still = !OldPlace && o.Info != null && o.Info.Static && o.Anim == null && o.StyleAnim == null && o.Info.Animations.Count == 0 &&
                !o.Info.IsPlayer && !o.IsSelf && o.AppearStart < 0f && !Hallucinating && !o.ColorFlashing && now >= o.ColorFlashEnd &&
                o.Shocks <= 0 && !o.ShockShown && !IsMerchant(o);
            if (still && o.StillSeen == o.LookVersion && pos == o.StillAt && Mathf.Approximately(o.PlacedYaw, Yaw) &&
                o.StillShadows == drawShadows && Mathf.Approximately(o.StillStep, priorityStep) && o.StillCurrent == Current) return true;
            var t = o.Go.transform;
            float pop = 1f, fade = 1f;
            if (o.AppearStart >= 0f) AppearFactors(now - o.AppearStart, out fade, out pop, ref o.AppearStart);
            bool arriving = o.Info != null && o.Info.IsPlayer && EntranceFx.Arriving(o, ref fade, ref pop);
            if (o.Info != null)
            {
                var scale = Vector3.one * ObjectScale(o) * pop * SpriteUnit;
                if (OldPlace || scale.x.CompareTo(o.PlacedScale) != 0) { t.localScale = scale; o.PlacedScale = scale.x; }
            }
            bool hall = Hallucinating && o.Info != null && (o.Info.IsEnemy || o.Info.IsPlayer) && !o.IsSelf;
            if (hall) { if (Current != null) Current.Hallucinate(o); }
            else if (o.HallSprite != null) o.HallSprite = null;
            o.SinkDepth = Current != null ? SinkDepthOf(Current.SinkOf(o)) : 0f;
            if (o.Anim != null && !hall && o.StyleAnim == null)
            {
                var frame = AnimFrame(o);
                if (frame != null) ShowPicture(o, frame, SinkRows(o.SinkDepth, frame));
            }
            else if (!hall && o.Anim == null && o.BaseSprite != null && Current != null && o.Info != null && o.Info.Animations.Count == 0 && o.StyleAnim == null) ShowPicture(o, o.BaseSprite, SinkRows(o.SinkDepth, o.BaseSprite));
            int fx; float alpha = o.Info != null && o.Info.IsPlayer && o.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & (1 << 12)) != 0 ? 0.4f : 1f;
            alpha *= fade;
            if (hall)
            {
                var tint = Color.HSVToRGB(Mathf.Repeat(o.Id * 0.137f + now * 0.6f, 1f), 0.6f, 1f); tint.a = alpha;
                o.Renderer.color = tint; o.HallTint = true;
            }
            else if (o.HallTint)
            {
                o.HallTint = false; o.Alpha = -1f;
                if (o.Anim == null && o.BaseSprite != null) ShowPicture(o, o.BaseSprite);
            }
            bool pulsing = !hall && now < o.ColorFlashEnd;
            if (pulsing)
            {
                float since = (now - o.ColorFlashStart) / o.ColorFlashPeriod, phase = Mathf.Repeat(since, 1f);
                float k = now < o.ColorFlashStart ? 0f : o.ColorFlashBlink ? (((int)since & 1) == 0 ? 1f : 0f) : 0.5f * Mathf.Sin(Mathf.PI * phase);
                if (flashBlock == null) flashBlock = new MaterialPropertyBlock();
                o.Renderer.GetPropertyBlock(flashBlock);
                flashBlock.SetColor(FlashColorId, o.ColorFlashColor); flashBlock.SetFloat(FlashAmountId, k);
                o.Renderer.SetPropertyBlock(flashBlock);
                o.Renderer.color = new Color(1f, 1f, 1f, alpha); o.ColorFlashing = true;
            }
            else if (o.ColorFlashing) { o.ColorFlashing = false; o.Alpha = -1f; o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            if ((o.Shocks > 0) != o.ShockShown)
            {
                o.ShockShown = o.Shocks > 0;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            int style = o.Info != null && (o.Info.IsPlayer || o.Info.Class == "Pet") ? Stat(o, StatsType.ArcaneStyle, 0) : ObjectArcaneStyle(o);
            if (style != o.StyleShown)
            {
                o.StyleShown = style;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            if (o.StasisGrey != o.GreyShown)
            {
                o.GreyShown = o.StasisGrey;
                if (!o.ColorFlashing) { o.Renderer.SetPropertyBlock(null); o.LookApplied = false; }
            }
            if (!o.LookApplied && o.Info != null && (o.Info.NoGlow || o.Info.NoOutline || o.ShockShown || o.StyleShown != 0 || o.GreyShown) && !o.ColorFlashing) ApplyLook(o);
            if (!hall && !pulsing && alpha.CompareTo(o.Alpha) != 0)
            {
                o.Alpha = alpha;
                o.Renderer.color = new Color(1f, 1f, 1f, alpha);
                if (o.Shadow != null) o.Shadow.color = new Color(o.ShadowBase.r, o.ShadowBase.g, o.ShadowBase.b, alpha);
            }
            bool turned = OldPlace || o.PlacedYaw.CompareTo(Yaw) != 0;
            if (turned) { t.rotation = CamRotation; o.PlacedYaw = Yaw; }
            int depth = DepthOrder(pos);
            int order = o.Info != null && o.Info.DrawUnder ? UnderOrder + depth / 8 : depth + (o.Info != null && o.Info.RenderPriority != 0 ? Mathf.RoundToInt(o.Info.RenderPriority * priorityStep) : 0);
            if (o.IsSelf && Current != null) order = Current.PlayerOnTopOrder(o.Position, order);
            if (OldPlace || order != o.PlacedOrder) { o.Renderer.sortingOrder = order; o.PlacedOrder = order; }
            var stillAt = pos;
            if (o.SinkDepth > 0f) pos += CamRotation * new Vector3(0f, SinkCutTiles(o) - o.SinkDepth, 0f);
            PlaceAt(o, pos, t);
            bool isPlayer = o.Info != null && o.Info.IsPlayer, show = !isPlayer || (!arriving && (o.IsSelf || !hidePlayers));
            if (o.Shadow != null)
            {
                if (turned || at.x.CompareTo(o.ShadowAt.x) != 0 || at.y.CompareTo(o.ShadowAt.y) != 0)
                {
                    o.Shadow.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, Yaw));
                    o.ShadowAt = at;
                    o.Shadow.sortingOrder = ShadowOrder;
                }
                bool shadow = drawShadows && show;
                if (o.ShadowOn != (shadow ? 1 : 0)) { o.ShadowOn = (sbyte)(shadow ? 1 : 0); o.Shadow.enabled = shadow; }
            }
            if (isPlayer && o.BodyOn != (show ? 1 : 0)) { o.BodyOn = (sbyte)(show ? 1 : 0); o.Renderer.enabled = show; }
            if (Current != null) Current.UpdateGlow(o);
            if (arriving && o.Glow != null) o.Glow.enabled = false;
            if (still) { o.StillSeen = o.LookVersion; o.StillAt = stillAt; o.StillShadows = drawShadows; o.StillStep = priorityStep; o.StillCurrent = Current; }
            else o.StillSeen = -1;
            return false;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
