using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Jobs;

namespace ExaltedSanctum.Game
{
    public interface ICombatHost
    {
        WorldObject Me { get; }
        Vector2 MyPosition { get; }
        int Stat(StatsType type);
        int NowMs { get; }
        void Send(ClientPacket packet);
        void SendNow(ClientPacket packet);
        void StartDash(Vector2 to, float tilesPerMs, int postCondMs, Color color);
        bool Dashing { get; }
        bool DashUnhittable { get; }
    }

    public sealed partial class CombatSystem
    {
        private sealed class Bullet
        {
            public int OwnerId;
            public byte BulletId;
            public ProjectileInfo Info;
            public Vector2 Start;
            public float Angle;
            public float StartTime;
            public bool Mine, Friendly;
            public float Spin;
            public float Correction;
            public float TrailDue;
            public ProjectilePath Flight;
            public float LifetimeMS;
            public GameObject Go;
            public SpriteRenderer Renderer;
            public Sprite Art;
            public Sprite[] Frames;
            public float[] FrameEnds;
            public int Frame = -1;
            public int Order;
            public int Slot = -1;
            public Vector2 Position;
            public float Z = ShotZ;
            public readonly HashSet<int> Hit = new HashSet<int>();
            public int Damage;
            public PredictedShot Prediction;
        }

        private sealed class PredictedShot
        {
            public int Item;
            public ProjectileInfo Info;
            public Vector2 Start;
            public float Angle, At;
            public Bullet Live;
            public readonly List<int> Hits = new List<int>();
        }

        public const int FxInCombat = 1 << 20, FxUnstable = 1 << 29, FxDarkness = 1 << 30;
        public const int Fx2Petrified = 1 << 3, Fx2Curse = 1 << 6, Fx2Silenced = 1 << 16, Fx2Exposed = 1 << 17, Fx2Energized = 1 << 18,
            Fx2Inspired = 1 << 27, Fx2Drought = 1 << 29, Fx2LethalStrike = 1 << 30;

        public enum TextKind { Negative, Positive, Condition, LevelUp, QuestComplete }

        private sealed class FloatingText
        {
            public TextKind Kind;
            public WorldObject Follow;
            public float Height;
            public Vector2 Position;
            public string Text;
            public Color Color;
            public float Born;
            public Vector2 Offset;
            public int Serial;
        }

        private readonly GameData data;
        private readonly SheetLibrary sheets;
        private readonly WorldView world;
        private readonly ICombatHost host;
        private readonly Transform root;
        private readonly List<Bullet> bullets = new List<Bullet>();
        private readonly Stack<Bullet> pool = new Stack<Bullet>();
        private readonly List<FloatingText> texts = new List<FloatingText>();
        private readonly Stack<FloatingText> freeTexts = new Stack<FloatingText>();
        internal static readonly bool NoTextPool = false;
        private byte nextBulletId = 1;

        internal static readonly bool OldFight = false;
        internal static readonly bool ShotShadowsOff = false;

        public int BulletCount { get { return bullets.Count; } }
        public int TextCount { get { return texts.Count; } }
        public float LastHitMe = -1f;

        public CombatSystem(GameData data, SheetLibrary sheets, WorldView world, ICombatHost host)
        {
            this.data = data; this.sheets = sheets; this.world = world; this.host = host;
            root = new GameObject("Bullets").transform;
            if (!OldFight)
            {
                Camera.onPreCull += c => { FinishPlacing(); UploadShadows(); };
                Application.quitting += DisposeSlots;
            }
        }

        public void Clear()
        {
            FinishPlacing();
            foreach (var b in bullets) { Hide(b); pool.Push(b); }
            bullets.Clear();
            for (int i = 0; i < texts.Count; i++) FreeText(texts[i]);
            texts.Clear();
            ownKills.Clear();
            world.Fx.Clear();
        }

        internal static int ShotSize(int size, int spriteHeight)
        {
            if (spriteHeight > 8) size = (int)System.Math.Round((float)size * 8f / spriteHeight, System.MidpointRounding.ToEven);
            return System.Math.Max(0, size);
        }

        private Bullet Spawn(int ownerId, byte bulletId, ProjectileInfo info, Vector2 start, float angle, bool mine, bool friendly, bool weapon = false)
        {
            FinishPlacing();
            Bullet b = pool.Count > 0 ? pool.Pop() : new Bullet();
            b.OwnerId = ownerId; b.BulletId = bulletId; b.Info = info; b.Start = start; b.Angle = angle; b.StartTime = Time.time; b.Mine = mine; b.Friendly = friendly; b.Position = start;
            b.Hit.Clear(); b.Spin = 0f; b.Correction = 0f; b.TrailDue = 0f; b.Z = ShotZ;
            b.Damage = 0; b.Prediction = null;
            float speed = 1f, life = 1f;
            if (friendly)
            {
                WorldObject shooter = mine ? host.Me : world.Find(ownerId);
                int s, l;
                if (shooter != null && shooter.Stats.TryGetValue(StatsType.ProjectileSpeedMult, out s) && s > 0) speed = s / 1000f;
                if (shooter != null && shooter.Stats.TryGetValue(StatsType.ProjectileLifeMult, out l) && l > 0) life = l / 1000f;
            }
            b.Flight = info.Flight.Boosted(speed, life);
            b.LifetimeMS = info.LifetimeMS * life;
            Sprite sp = null; ObjectInfo art;
            int artHeight = 8;
            bool found = data.ObjectsById.TryGetValue(info.ObjectId, out art);
            if (weapon)
            {
                WorldObject shooter = mine ? host.Me : world.Find(ownerId);
                int setShot; ObjectInfo setArt;
                if (shooter != null && !WorldView.SetLookHidden(shooter) && shooter.Stats.TryGetValue(StatsType.SetProjectile, out setShot) && setShot > 0 && data.Objects.TryGetValue(setShot, out setArt))
                { art = setArt; found = true; }
            }
            if (found)
            {
                if (art.Texture.IsValid) { sp = sheets.Get(art.Texture); artHeight = sheets.Height(art.Texture.Sheet, art.Texture.Index); }
                b.Spin = art.Rotation; b.Correction = art.AngleCorrection * 45f;
            }
            if (b.Go == null)
            {
                b.Go = new GameObject("bullet");
                b.Go.transform.SetParent(root, false);
                b.Renderer = b.Go.AddComponent<SpriteRenderer>();
                if (defaultShotMaterial == null) defaultShotMaterial = b.Renderer.sharedMaterial;
                if (!OldFight) b.Slot = AddSlot(b.Go.transform);
            }
            b.Go.SetActive(true);
            b.Renderer.enabled = true;
            b.Frames = found ? LoopFrames(art) : null;
            b.FrameEnds = b.Frames != null ? FrameEnds(art) : null;
            b.Frame = -1;
            if (b.Frames != null) sp = b.Frames[0];
            b.Art = sp;
            ShowArt(b);
            b.Renderer.drawMode = SpriteDrawMode.Simple;
            b.Order = int.MinValue;
            b.Go.transform.localScale = Vector3.one * (ShotSize(info.DrawSize, artHeight) / 100f) * WorldView.SpriteUnit;
            if (info.LaserDistance > 0f) DressLaser(b);
            DressShadow(b, found && info.LaserDistance <= 0f ? art : null, artHeight);
            bullets.Add(b);
            Place(b);
            return b;
        }

        private const int LaserLeftBorder = 16, LaserRightBorder = 11;
        private static readonly Dictionary<int, Sprite> laserSprites = new Dictionary<int, Sprite>();

        private static Sprite LaserSprite(int glow)
        {
            Sprite sp;
            if (laserSprites.TryGetValue(glow, out sp)) return sp;
            var src = ExaltUi.Tex("particleLaser");
            if (src != null)
            {
                var px = src.GetPixels32();
                int gr = (glow >> 16) & 255, gg = (glow >> 8) & 255, gb = glow & 255;
                for (int i = 0; i < px.Length; i++)
                    px[i] = new Color32((byte)Mathf.Min(255, px[i].r + gr), (byte)Mathf.Min(255, px[i].g + gg), (byte)Mathf.Min(255, px[i].b + gb), px[i].a);
                var t = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                t.SetPixels32(px);
                t.Apply();
                sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0f, 0.5f), t.height, 0, SpriteMeshType.FullRect,
                    new Vector4(LaserLeftBorder, 0, LaserRightBorder, 0));
            }
            laserSprites[glow] = sp;
            return sp;
        }

        private void DressLaser(Bullet b)
        {
            b.Spin = 0f; b.Correction = 0f;
            var sp = LaserSprite(b.Info.GlowColor);
            if (sp == null) return;
            float h = 0.14f * 18.1f * b.Info.SizePercent / 100f;
            b.Renderer.sprite = sp;
            b.Renderer.sharedMaterial = defaultShotMaterial;
            b.Renderer.drawMode = SpriteDrawMode.Sliced;
            b.Go.transform.localScale = Vector3.one * h;
            b.Renderer.size = new Vector2(b.Info.LaserDistance / h, 1f);
        }

        private static Vector2 PositionAt(Bullet b, float t)
        {
            double x, y;
            b.Flight.Position(b.Start.x, b.Start.y, b.Angle, b.BulletId, t * 1000.0, out x, out y);
            return new Vector2((float)x, (float)y);
        }

        private static float FacingAt(Bullet b, float t)
        {
            if (!b.Info.FaceDir && !b.Flight.TurnsSprite) return b.Angle;
            return (float)b.Flight.Facing(b.Start.x, b.Start.y, b.Angle, b.BulletId, t * 1000.0, b.Info.FaceDir);
        }

        public void Update()
        {
            FightPerf.Begin(FightPerf.Bullets);
            FinishPlacing();
            hitIndexBuilt = false;
            deferPlace = !OldFight && shotTransforms.isCreated;
            for (int i = bullets.Count - 1; i >= 0; i--)
            {
                var b = bullets[i];
                float t = Time.time - b.StartTime;
                if (t * 1000f > b.LifetimeMS) { Kill(i); continue; }
                if (b.Info.LaserDistance > 0f)
                {
                    if (b.Mine) { while (HitEnemies(b)) if (!b.Info.MultiHit) break; if (!b.Info.MultiHit && b.Hit.Count > 0) { Kill(i); continue; } }
                    else if (!b.Friendly && HitMe(b) && !b.Info.MultiHit) { Kill(i); continue; }
                    Place(b);
                    continue;
                }
                var from = b.Position;
                b.Position = PositionAt(b, t);

                Vector2 stop;
                FightPerf.BeginDetail(FightPerf.Walls);
                bool walled = WallBetween(b, from, b.Position, out stop);
                FightPerf.EndDetail(FightPerf.Walls);
                if (walled)
                {
                    b.Position = stop;
                    if (b.Friendly && b.Renderer != null) HitEffect(b.Position, ColoursOf(OldFight ? b.Renderer.sprite : b.Art), null, 100f, 3, b.Angle, b.Info.Speed);
                    Kill(i); continue;
                }

                FightPerf.BeginDetail(FightPerf.Hits);
                bool hit = b.Mine ? HitEnemies(b) : !b.Friendly && HitMe(b);
                FightPerf.EndDetail(FightPerf.Hits);
                if (hit && !b.Info.MultiHit) { Kill(i); continue; }
                FightPerf.BeginDetail(FightPerf.Place);
                Place(b);
                FightPerf.EndDetail(FightPerf.Place);
                if (b.Info.Trail && world.ShotSeen(b.Info, b.Position.x, b.Position.y)) Trail(b);
            }
            if (deferPlace)
            {
                deferPlace = false;
                placing = new PlaceShots { Pos = shotPos, Rot = shotRot, Moved = shotMoved }.Schedule(shotTransforms);
                if (shadowMesh != null)
                {
                    float yaw = WorldView.Yaw * Mathf.Deg2Rad;
                    placing = JobHandle.CombineDependencies(placing, new PlaceShadows { Ground = shadowGround, Width = shadowWidth, Cos = Mathf.Cos(yaw),
                        Sin = Mathf.Sin(yaw), Verts = shadowVerts }.Schedule(shotTransforms.length, 256));
                }
                placingScheduled = true;
                JobHandle.ScheduleBatchedJobs();
            }
            ExpireTexts();
            UpdateKills();
            FightPerf.End(FightPerf.Bullets);
        }
    }

}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
