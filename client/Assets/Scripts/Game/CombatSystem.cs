using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using Unity.Collections;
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

        private float noWeaponNoticeAt;

        public const float UnstableSpread = 0.26f * Mathf.Rad2Deg;

        public bool TryFire(float angle)
        {
            if ((host.Stat(StatsType.Effects) & ((1 << 6) | (1 << 21))) != 0) return false;
            if ((host.Stat(StatsType.Effects2) & Fx2Petrified) != 0) return false;
            var weaponType = host.Stat(StatsType.Inventory0);
            ObjectInfo weapon;
            if (weaponType <= 0 || weaponType == 0xffff)
            {
                if (Time.time >= noWeaponNoticeAt) { noWeaponNoticeAt = Time.time + 2f; Hud.AddToast("You do not have a weapon equipped!", new Color32(0xE0, 0x30, 0x30, 255)); }
                return false;
            }
            if (!data.Objects.TryGetValue(weaponType, out weapon) || weapon.Projectiles.Count == 0) return false;
            string enchantKey;
            weapon = EnchantWeapons.For(data, weapon, host.Me != null && host.Me.ItemData != null ? host.Me.ItemData[0] : null, out enchantKey);
            if (attacksFor != weaponType || attacksEnchant != enchantKey) { BuildAttacks(weaponType, weapon); attacksEnchant = enchantKey; }

            float dex = host.Stat(StatsType.Dexterity);
            int fxFire = host.Stat(StatsType.Effects);
            if ((fxFire & (1 << 5)) != 0) dex = 0f;
            float perSecond = AttacksPerSecond(dex, fxFire) * EnchantMult(StatsType.EnchantFireRate);

            if ((host.Stat(StatsType.Effects) & FxUnstable) != 0) angle += UnityEngine.Random.Range(-UnstableSpread, UnstableSpread) * Mathf.Deg2Rad;

            float now = Time.time;
            int fired = 0;
            foreach (var at in attacks)
            {
                if (now < at.Next) continue;
                var sub = at.Sub;
                float interval = Mathf.Floor(1000f / (perSecond * Mathf.Max(0.01f, sub.RateOfFire))) / 1000f;
                float pause = sub.BurstCount > 1 ? sub.BurstPause(dex) : 0f;
                bool burst = sub.BurstCount > 1;
                if (burst && at.BurstShots > 0 && now >= at.BurstStart + pause) at.BurstShots = 0;
                if (burst && at.BurstShots == 0) at.BurstStart = now;
                var shot = sub.Patterns.Count > 0 ? sub.Patterns[at.PatternAt++ % sub.Patterns.Count] : sub;
                int volley = FireVolley(weaponType, weapon, shot, angle + at.Turn * Mathf.Deg2Rad);
                fired += volley;
                if (volley > 0) AudioManager.Play(weapon.ShotSound, 0.75f, weapon: true);
                if (sub.AngleIncr != 0f) at.Turn = NextTurn(sub, at.Turn);
                at.Last = now;
                at.Next = now + interval;
                if (burst && ++at.BurstShots >= sub.BurstCount) { at.BurstShots = 0; at.Next = Mathf.Max(at.Next, at.BurstStart + pause); }
            }
            if (fired == 0) return false;
            if (host.Me != null) host.Me.SetAttack(angle, CharAnim.PlayerAttackMs(perSecond, weapon.RateOfFire));
            SessionStats.ShotsFired += fired;
            return true;
        }

        internal static float AttacksPerSecond(float dex, int effects)
        {
            float perSecond = 1.5f + 6.5f * (dex / 75f);
            if ((effects & (1 << 19)) != 0 && (effects & (1 << 5)) == 0) perSecond *= 1.25f;
            return perSecond;
        }

        private sealed class Attack
        {
            public SubattackInfo Sub;
            public float Next, Last = -1000f, BurstStart;
            public int BurstShots, PatternAt;
            public float Turn;
        }

        internal static float NextTurn(SubattackInfo sub, float turn)
        {
            float next = turn + sub.AngleIncr;
            if (sub.AngleIncrMin.CompareTo(sub.AngleIncrMax) == 0) return Mathf.Repeat(next, 360f);
            if (next > Mathf.Max(sub.AngleIncrMin, sub.AngleIncrMax) || next < Mathf.Min(sub.AngleIncrMin, sub.AngleIncrMax)) return sub.AngleIncrMin;
            return next;
        }
        private readonly List<Attack> attacks = new List<Attack>();
        private int attacksFor = -1;
        private string attacksEnchant = "";

        private void BuildAttacks(int weaponType, ObjectInfo weapon)
        {
            attacks.Clear();
            attacksFor = weaponType;
            nextBulletId |= 1;
            if (weapon.Subattacks.Count > 0)
                foreach (var s in weapon.Subattacks) attacks.Add(new Attack { Sub = s, Turn = s.AngleIncrMin });
            else if (weapon.Projectiles.Count > 1)
                for (int k = 0; k < weapon.Projectiles.Count; k++)
                    attacks.Add(new Attack { Sub = new SubattackInfo { ProjectileId = k, NumProjectiles = Mathf.Max(1, weapon.Projectiles[k].Shots), ArcGap = weapon.Projectiles[k].ArcGapDegrees, RateOfFire = weapon.RateOfFire } });
            else
                attacks.Add(new Attack { Sub = new SubattackInfo { NumProjectiles = Mathf.Max(1, weapon.NumProjectiles), ArcGap = weapon.ArcGapDegrees, RateOfFire = weapon.RateOfFire,
                    BurstCount = weapon.BurstCount, BurstDelay = weapon.BurstDelay, BurstMinDelay = weapon.BurstMinDelay } });
        }

        private static ProjectileInfo KindOf(ObjectInfo item, int kind)
        {
            foreach (var pi in item.Projectiles) if (pi.BulletType == kind) return pi;
            return kind >= 0 && kind < item.Projectiles.Count ? item.Projectiles[kind] : null;
        }

        private int FireVolley(int weaponType, ObjectInfo weapon, SubattackInfo shot, float aim)
        {
            var kind = KindOf(weapon, shot.ProjectileId);
            if (kind == null) return 0;
            int count = Mathf.Max(0, shot.NumProjectiles);
            for (int i = 0; i < count; i++)
            {
                Vector2 from;
                float a;
                VolleyShot(shot, weapon.ArcGapDegrees, host.MyPosition, aim, i, out from, out a);
                byte id = (byte)(nextBulletId++ & 0x7F);
                host.Send(new PlayerShootPacket { Time = host.NowMs, BulletId = id, ContainerType = (ushort)weaponType, Position = new Position(from.x, from.y), Angle = a, Kind = (byte)shot.ProjectileId });
                var b = Spawn(host.Me != null ? host.Me.Id : -1, id, kind, from, a, mine: true, friendly: true, weapon: true);
                b.Damage = ShotRoll.ShotDamage(ShotRoll.Roll(shotSeed, ++shotsSent, kind.MinDamage, kind.MaxDamage), MyAttackMult(), 0);
            }
            return count;
        }

        private uint shotSeed;
        private int shotsSent;
        private struct OwnHit { public FloatingText Text; public int TextSerial; public int Amount; public bool Pierced; public float At; }
        private readonly Dictionary<long, OwnHit> ownHits = new Dictionary<long, OwnHit>();

        private readonly Dictionary<int, KeyValuePair<float, float>> vulnerable = new Dictionary<int, KeyValuePair<float, float>>();

        private float VulnerableMult(int id)
        {
            KeyValuePair<float, float> v;
            return vulnerable.TryGetValue(id, out v) && Time.time < v.Value ? v.Key : 1f;
        }

        private void MakeVulnerable(int id, ProjectileInfo shot)
        {
            if (vulnerable.Count > 200) vulnerable.Clear();
            KeyValuePair<float, float> v;
            bool on = vulnerable.TryGetValue(id, out v) && Time.time < v.Value;
            float mult = on && v.Key > shot.VulnerableMult ? v.Key : shot.VulnerableMult;
            vulnerable[id] = new KeyValuePair<float, float>(mult, Mathf.Max(on ? v.Value : 0f, Time.time + shot.VulnerableSeconds));
        }
        private static long HitKey(int bulletId, int targetId) { return ((long)bulletId << 32) | (uint)targetId; }

        public void BeginConnection(uint seed)
        {
            shotSeed = seed; shotsSent = 0;
            ownHits.Clear(); predictedTrails.Clear(); ownKills.Clear(); hitsOnMe.Clear();
        }

        private float MyAttackMult()
        {
            int fx = host.Stat(StatsType.Effects);
            return ShotRoll.AttackMult(host.Stat(StatsType.Attack), (fx & (1 << 2)) != 0, (fx & (1 << 18)) != 0, (fx & (1 << 21)) != 0)
                * BloodRitual.Damage(host.Stat(StatsType.BloodRitual))
                * Mathf.Max(1000, host.Stat(StatsType.ExaltationDamage)) / 1000f
                * EnchantMult(StatsType.EnchantDamage);
        }

        private float EnchantMult(StatsType stat)
        {
            int v = host.Stat(stat);
            return v > 0 ? v / 1000f : 1f;
        }

        private bool ShowOwnHit(WorldObject e, byte bulletId, int damage, ProjectileInfo shot)
        {
            if (damage <= 0 || e.Dead || (e.Info != null && e.Info.Class == "Wall")) return false;
            int fx, fx2, def, hp;
            e.Stats.TryGetValue(StatsType.Effects, out fx);
            e.Stats.TryGetValue(StatsType.Effects2, out fx2);
            if (!e.Stats.TryGetValue(StatsType.Defense, out def)) def = e.Info != null ? e.Info.Defense : 0;
            bool knowsHp = e.Stats.TryGetValue(StatsType.HP, out hp);
            int maxHp;
            if (!e.Stats.TryGetValue(StatsType.MaximumHP, out maxHp)) maxHp = hp;
            hp -= Unanswered(e.Id);
            bool broken = (fx & (1 << 26)) != 0;
            float lethalFlat, lethalPerc;
            LethalStrike(shot, out lethalFlat, out lethalPerc);
            int amount = ShotRoll.AfterDefense(damage, shot.ArmorPiercing ? 0 : def, broken, (fx & (1 << 25)) != 0,
                (fx2 & Fx2Exposed) != 0, (fx2 & Fx2Petrified) != 0, (fx2 & Fx2Curse) != 0, lethalFlat, lethalPerc);
            amount = ShotRoll.Taken(amount, hp, maxHp, shot.CurrentHealthDamage, shot.MaxHealthDamage, VulnerableMult(e.Id));
            if (shot.VulnerableMult.CompareTo(1f) != 0 && shot.VulnerableSeconds > 0f) MakeVulnerable(e.Id, shot);
            bool keepsOne = e.Info != null && e.Info.AlwaysPositiveHealth;
            if (keepsOne && amount >= hp) amount = Mathf.Max(0, hp - 1);
            if (amount <= 0) return false;
            bool pierced = shot.ArmorPiercing || broken;
            bool killed = knowsHp && !keepsOne && e.Info != null && e.Info.IsEnemy && amount >= hp;
            var text = killed ? null : AddText(e.Position, DamageText(amount, hp - amount), DamageColor(pierced), TextKind.Negative, e);
            if (ownHits.Count > 200) ownHits.Clear();
            ownHits[HitKey(bulletId, e.Id)] = new OwnHit { Text = text, TextSerial = text != null ? text.Serial : 0, Amount = amount, Pierced = pierced, At = Time.time };
            if (killed) KillOnClient(e, bulletId, false);
            return killed;
        }

        private void LethalStrike(ProjectileInfo shot, out float flat, out float perc)
        {
            flat = perc = 0f;
            if ((host.Stat(StatsType.Effects2) & Fx2LethalStrike) == 0) return;
            ObjectInfo weapon;
            if (!data.Objects.TryGetValue(host.Stat(StatsType.Inventory0), out weapon) || !weapon.Projectiles.Contains(shot)) return;
            for (int slot = 1; slot < 4; slot++)
            {
                ObjectInfo worn;
                if (!data.Objects.TryGetValue(host.Stat((StatsType)((int)StatsType.Inventory0 + slot)), out worn)) continue;
                foreach (var p in worn.Procs)
                {
                    if (p.Kind != "LethalStrike" || !p.Runs) continue;
                    int id = GameData.StatId(p.Text("scalingStat"));
                    float over = id >= 0 ? Mathf.Max(0f, host.Stat((StatsType)id) - p.Number("statModScalingMin")) : 0f;
                    flat = p.Number("ignoreFlat") + p.Number("statModFlat") * over;
                    perc = p.Number("ignorePerc") + p.Number("statModPerc") * over;
                    return;
                }
            }
        }

        private sealed class OwnKill { public byte BulletId; public float ReviveAt; public bool Confirmed; public int Frame; }
        private readonly Dictionary<int, OwnKill> ownKills = new Dictionary<int, OwnKill>();
        private const float AnswerWait = 1f;
        private const float KillWait = 2f;
        private const float StaleWait = 1f;

        private int Unanswered(int targetId)
        {
            int sum = 0;
            foreach (var kv in ownHits)
                if ((int)(kv.Key & 0xffffffffL) == targetId && Time.time - kv.Value.At < AnswerWait) sum += kv.Value.Amount;
            return sum;
        }

        private void KillOnClient(WorldObject e, byte bulletId, bool confirmed)
        {
            world.SetDead(e, true);
            ownKills[e.Id] = new OwnKill { BulletId = bulletId, ReviveAt = Time.time + KillWait, Confirmed = confirmed, Frame = Time.frameCount };
            if (e.Info != null) AudioManager.Play(e.Info.DeathSound);
            DamageEffect(e, true, false, 0f, 0f);
        }

        private void Revive(WorldObject e)
        {
            ownKills.Remove(e.Id);
            world.SetDead(e, false);
        }

        private void AnswerKill(WorldObject e, byte bulletId, bool killed)
        {
            OwnKill k;
            if (!ownKills.TryGetValue(e.Id, out k)) return;
            if (killed) k.Confirmed = true;
            else if (k.BulletId == bulletId && !k.Confirmed) Revive(e);
        }

        public void OnStats(WorldObject o, ObjectStats s)
        {
            OwnKill k;
            if (!o.Dead || s.Stats == null || !ownKills.TryGetValue(o.Id, out k) || k.Confirmed) return;
            foreach (var v in s.Stats)
                if (!v.IsText && v.Type == StatsType.HP && v.Int >= 2) { k.ReviveAt = Mathf.Min(k.ReviveAt, Time.time + StaleWait); return; }
        }

        private readonly List<int> reviveDue = new List<int>();

        private void UpdateKills()
        {
            if (ownKills.Count == 0) return;
            reviveDue.Clear();
            foreach (var kv in ownKills) if ((!kv.Value.Confirmed && Time.time >= kv.Value.ReviveAt) || world.Find(kv.Key) == null) reviveDue.Add(kv.Key);
            foreach (var id in reviveDue)
            {
                var e = world.Find(id);
                if (e != null) Revive(e); else ownKills.Remove(id);
            }
        }

        internal static void VolleyShot(SubattackInfo shot, float weaponGap, Vector2 player, float aim, int i, out Vector2 from, out float angle)
        {
            int count = Mathf.Max(1, shot.NumProjectiles);
            float gap = (shot.ArcGap >= 0f ? shot.ArcGap : weaponGap) * Mathf.Deg2Rad;
            angle = aim + shot.DefaultAngle * Mathf.Deg2Rad + gap * (i - (count - 1) / 2f);
            var forward = new Vector2(Mathf.Cos(aim), Mathf.Sin(aim));
            var right = new Vector2(-forward.y, forward.x);
            from = player + right * shot.PosOffsetX + forward * (0.3f + shot.PosOffsetY);
        }

        public void OnEnemyShot(MultiShootPacket p, WorldObject owner)
        {
            ProjectileInfo info = null;
            if (owner != null && owner.Info != null)
            {
                foreach (var pi in owner.Info.Projectiles) if (pi.BulletType == p.BulletType) { info = pi; break; }
                if (info == null && p.BulletType < owner.Info.Projectiles.Count) info = owner.Info.Projectiles[p.BulletType];
            }
            if (info == null) return;
            if (owner != null) owner.SetAttack(p.Angle + p.AngleIncrement * (p.NumShots - 1) / 2f);
            for (int i = 0; i < p.NumShots; i++)
                Spawn(p.OwnerId, (byte)((p.BulletId + i) & 255), info, new Vector2(p.Position.X, p.Position.Y), p.Angle + p.AngleIncrement * i, mine: false, friendly: false)
                    .Damage = p.Damage;
        }

        public void OnAbilityShot(ShootPacket p, WorldObject owner, bool mine)
        {
            ObjectInfo item;
            bool pets = owner != null && owner.Info != null && owner.Info.Class == "Pet";
            if (!(pets ? data.PetShots : data.Objects).TryGetValue(p.ContainerType, out item) || item.Projectiles.Count == 0) return;
            int petOf;
            bool myPets = pets && host.Me != null && owner.Stats.TryGetValue(StatsType.PetOwner, out petOf) && petOf == host.Me.Id;
            if (!mine && !myPets && Options.Bool("noAllyShots", false)) return;
            var start = new Vector2(p.Position.X, p.Position.Y);
            if (mine && Adopt(p.ContainerType, start, p.Angle, p.BulletId, p.Damage, 0.5f)) return;
            var b = Spawn(p.OwnerId, p.BulletId, KindOf(item, p.Kind) ?? item.Projectiles[0], start, p.Angle, mine: mine, friendly: true);
            if (mine) b.Damage = p.Damage;
        }

        private readonly List<PredictedShot> predicted = new List<PredictedShot>();
        private readonly List<KeyValuePair<float, Vector2>> predictedTrails = new List<KeyValuePair<float, Vector2>>();
        private const float PredictionWait = 2f;

        public void PredictAbility(int itemType, ObjectInfo item, Vector2 at)
        {
            predicted.RemoveAll(s => Time.time - s.At > PredictionWait);
            predictedTrails.RemoveAll(t => Time.time - t.Key > PredictionWait);
            if (host.Me == null || item.AbilityNames.Length > 0 || item.Projectiles.Count == 0) return;
            foreach (var act in item.Activates)
            {
                if (act.Attributes.ContainsKey("statModNumShots")) continue;
                if (act.Kind == "BulletNova")
                {
                    int n = Mathf.Min(64, (int)act.Number("numShots") > 0 ? (int)act.Number("numShots") : item.NumProjectiles > 1 ? item.NumProjectiles : 20);
                    float total = item.ArcGapDegrees * n;
                    float step = total >= 350f && total <= 361f ? item.ArcGapDegrees * Mathf.Deg2Rad : Mathf.PI * 2f / n;
                    for (int i = 0; i < n; i++) Predict(itemType, item.Projectiles[0], at, i * step);
                    var me = host.Me;
                    world.Fx.ShowEffect(new ShowEffectPacket { EffectType = TrailEffect, TargetId = me.Id, PosA = new Position(at.x, at.y), A = 0xFF }, me);
                    predictedTrails.Add(new KeyValuePair<float, Vector2>(Time.time, at));
                }
                else if (act.Kind == "Shoot") ShootFrom(itemType, item, at);
            }
        }

        public void PredictShoot(int itemType, ObjectInfo item, Vector2 at)
        {
            predicted.RemoveAll(s => Time.time - s.At > PredictionWait);
            if (host.Me == null || item.AbilityNames.Length > 0 || item.Projectiles.Count == 0) return;
            ShootFrom(itemType, item, at);
        }

        private void ShootFrom(int itemType, ObjectInfo item, Vector2 at)
        {
            int n = Mathf.Max(1, item.NumProjectiles);
            float gap = item.ArcGapDegrees * Mathf.Deg2Rad;
            var from = host.MyPosition;
            float aim = Mathf.Atan2(at.y - from.y, at.x - from.x), first = aim - (n - 1) / 2f * gap;
            for (int i = 0; i < n; i++) Predict(itemType, item.Projectiles[0], from, first + gap * i);
            host.Me.SetAttack(aim);
        }

        private const byte TrailEffect = 7;

        private void Predict(int itemType, ProjectileInfo info, Vector2 start, float angle)
        {
            var b = Spawn(host.Me.Id, 0, info, start, angle, mine: true, friendly: true);
            var shot = new PredictedShot { Item = itemType, Info = info, Start = start, Angle = angle, At = Time.time, Live = b };
            b.Prediction = shot;
            predicted.Add(shot);
        }

        private bool Adopt(int itemType, Vector2 start, float angle, byte bulletId, int damage, float startSlack)
        {
            PredictedShot best = null;
            float bestTurn = 0.15f;
            foreach (var s in predicted)
            {
                if (s.Item != itemType || Time.time - s.At > PredictionWait || Vector2.Distance(s.Start, start) > startSlack) continue;
                float turn = Mathf.Abs(Mathf.DeltaAngle(s.Angle * Mathf.Rad2Deg, angle * Mathf.Rad2Deg)) * Mathf.Deg2Rad;
                if (turn <= bestTurn) { bestTurn = turn; best = s; }
            }
            if (best == null) return false;
            predicted.Remove(best);
            if (best.Live != null) { best.Live.Prediction = null; best.Live.BulletId = bulletId; best.Live.Damage = damage; }
            foreach (var id in best.Hits)
            {
                var e = world.Find(id);
                bool killed = e != null && ShowOwnHit(e, bulletId, damage, best.Info);
                host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = bulletId, TargetId = id, Killed = killed, Damage = 0 });
            }
            return true;
        }

        private bool TrailDrawn(ShowEffectPacket p)
        {
            if (p.EffectType != TrailEffect || host.Me == null || p.TargetId != host.Me.Id) return false;
            predictedTrails.RemoveAll(t => Time.time - t.Key > PredictionWait);
            int i = predictedTrails.FindIndex(t => Vector2.Distance(t.Value, new Vector2(p.PosA.X, p.PosA.Y)) < 0.5f);
            if (i < 0) return false;
            predictedTrails.RemoveAt(i);
            return true;
        }

        public void OnAllyShot(AllyShootPacket p, WorldObject owner, bool mine = false)
        {
            ObjectInfo weapon;
            if (owner == null || !data.Objects.TryGetValue(p.ContainerType, out weapon) || weapon.Projectiles.Count == 0) return;
            if (mine && Adopt(p.ContainerType, p.HasPosition ? new Vector2(p.Position.X, p.Position.Y) : owner.Position, p.Angle, p.BulletId, 0, 4f)) return;
            int dex, fx;
            if (owner.Stats.TryGetValue(StatsType.Dexterity, out dex))
            {
                owner.Stats.TryGetValue(StatsType.Effects, out fx);
                owner.SetAttack(p.Angle, CharAnim.PlayerAttackMs(AttacksPerSecond((fx & (1 << 5)) != 0 ? 0f : dex, fx), weapon.RateOfFire));
            }
            else owner.SetAttack(p.Angle);
            if (!mine && Options.Bool("noAllyShots", false)) return;
            var kind = KindOf(weapon, p.Kind) ?? weapon.Projectiles[0];
            Spawn(p.OwnerId, p.BulletId, kind, p.HasPosition ? new Vector2(p.Position.X, p.Position.Y) : owner.Position, p.Angle, mine: mine, friendly: true, weapon: true);
        }

        public void HitSparks(Vector2 at, int count, Color color) { world.Fx.HitSparks(at, count, color); }

        public void Explosion(Vector2 at, Color color) { world.Fx.Explosion(at, color); }

        private readonly Dictionary<Sprite, Color32[]> spriteColours = new Dictionary<Sprite, Color32[]>();
        private static readonly Color32[] NoColours = new Color32[0];

        private Color32[] ColoursOf(Sprite sp)
        {
            if (sp == null) return NoColours;
            Color32[] pix;
            if (spriteColours.TryGetValue(sp, out pix)) return pix;
            pix = NoColours;
            if (sp.texture != null && sp.texture.isReadable)
            {
                var r = sp.textureRect;
                var all = sp.texture.GetPixels((int)r.x, (int)r.y, (int)r.width, (int)r.height);
                var list = new List<Color32>();
                foreach (var c in all) if (c.a > 0f) { Color32 c32 = c; c32.a = 255; list.Add(c32); }
                pix = list.ToArray();
            }
            spriteColours[sp] = pix;
            return pix;
        }

        private Color32[] ColoursOf(WorldObject o)
        {
            Sprite sp = o.BaseSprite;
            if (sp == null && o.Info != null) { var t = o.Info.TextureFor(o.Id); if (t.IsValid) sp = sheets.Get(t.Sheet, t.Index); }
            if (sp == null && o.Renderer != null) sp = o.Renderer.sprite;
            return ColoursOf(sp);
        }

        private static Color Pick(Color32[] pix, ObjectInfo blood)
        {
            if (blood != null && blood.BloodProb > 0f && Random.value < blood.BloodProb) return blood.BloodColor;
            return pix[Random.Range(0, pix.Length)];
        }

        private void HitEffect(Vector2 at, Color32[] pix, ObjectInfo blood, float size, int count, float angle, float speed)
        {
            if (pix.Length == 0) return;
            var back = new Vector2(Mathf.Cos(angle + Mathf.PI), Mathf.Sin(angle + Mathf.PI)) * (speed / 600f);
            for (int i = 0; i < count; i++)
                world.Fx.Fleck(at, size, 0.2f + 0.1f * Random.value, Pick(pix, blood), back + new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 0.4f);
        }

        private void ExplosionEffect(Vector2 at, Color32[] pix, ObjectInfo blood, float size, int count)
        {
            if (pix.Length == 0) return;
            bool low = Particles.LowQuality;
            if (low) count = 2;
            for (int i = 0; i < count; i++)
                world.Fx.Fleck(at, size, low ? 0.05f + 0.1f * Random.value : 0.2f + 0.1f * Random.value, Pick(pix, blood), new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 8f);
        }

        public const string NoEnemyParticlesOption = "noEnemyParticles", NoPlayerHitParticlesOption = "noPlayerHitParticles";

        public void DamageEffect(WorldObject target, bool killed, bool byShot, float shotAngle, float shotSpeed)
        {
            if (target == null) return;
            bool player = target.Info != null && target.Info.IsPlayer;
            if (killed && !player) Hud.JourneyEnemyDied();
            if (Options.Bool(player ? NoPlayerHitParticlesOption : NoEnemyParticlesOption, false)) return;
            var pix = ColoursOf(target);
            float size = WorldView.SizePercent(target);
            if (killed) ExplosionEffect(target.Position, pix, target.Info, size, 30);
            else if (byShot) HitEffect(target.Position, pix, target.Info, size, 10, shotAngle, shotSpeed);
            else ExplosionEffect(target.Position, pix, target.Info, size, 10);
        }

        public void LevelUpEffect(WorldObject owner) { world.Fx.LevelUp(owner); }

        public void OnAoe(AOEPacket p)
        {
            if (Options.Bool(OptionRows.NoAoeOption, false)) return;
            world.Fx.Aoe(new Vector2(p.Position.X, p.Position.Y), p.Radius, p.Color);
        }

        public void OnShowEffect(ShowEffectPacket p, WorldObject target)
        {
            if (TrailDrawn(p)) return;
            world.Fx.ShowEffect(p, target);
        }

        internal const string StatusSheet = "exaltLofiInterface2";
        internal const string StatusSheet2 = "exaltLofiInterfaceBig";
        internal static string StatusSheetOf(int n) { return (n >= 40 && n <= 47) || (n >= 51 && n <= 58) ? StatusSheet2 : StatusSheet; }
        private static readonly int[] BoostCells = { 32, 33, 34, 35, 36, 38, 39, 37 };
        internal static readonly int[][] StatusIcons = BuildStatusIcons();
        private static int[][] BuildStatusIcons()
        {
            var t = new int[64][];
            t[2] = new[] { 32 };
            t[3] = new[] { 34, 35, 36, 37 };
            t[4] = new[] { 1 };
            t[5] = new[] { 39 };
            t[6] = new[] { 44 };
            t[7] = new[] { 45 };
            t[8] = new[] { 41 };
            t[9] = new[] { 42 };
            t[10] = new[] { 43 };
            t[11] = new[] { 2 };
            t[14] = new[] { 53, 54 };
            t[15] = new[] { 0 };
            t[16] = new[] { 46 };
            t[18] = new[] { 47 };
            t[19] = new[] { 49 };
            t[20] = new[] { 50 };
            t[25] = new[] { 17 };
            t[26] = new[] { 16 };
            t[27] = new[] { 55 };
            t[28] = new[] { 42 };
            t[30] = new[] { 56 };
            t[31] = new[] { 57 };
            t[38] = new[] { 58 };
            t[48] = new[] { 33 };
            t[49] = new[] { 59 };
            for (int i = 0; i < 8; i++) t[40 + i] = new[] { BoostCells[i] };
            t[50] = new[] { 60 };
            for (int i = 0; i < 8; i++) t[51 + i] = new[] { BoostCells[i] + 16 };
            t[59] = new[] { 62 };
            t[61] = new[] { 256 };
            t[62] = new[] { 257 };
            return t;
        }

        private static string HexSprite(int stacks)
        {
            return stacks >= 100 ? "Hex_100" : stacks >= 75 ? "Hex_75" : stacks >= 50 ? "Hex_50" : stacks >= 25 ? "Hex_25" : "Hex_0";
        }

        private const float HexIconTiles = 32f / 33f;

        private void DrawHexIcons(Camera cam)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            float size = HexIconTiles * WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            foreach (var e in world.Objects)
            {
                int stacks;
                if (e.Info == null || !e.Info.IsEnemy || e.Unseen || !e.Stats.TryGetValue(StatsType.HexStacks, out stacks) || stacks <= 0) continue;
                var tex = ExaltUi.Tex(HexSprite(stacks));
                if (tex == null) continue;
                var sc = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) + WorldView.Up * 0.4f);
                if (sc.z < 0) continue;
                GUI.color = Color.white;
                GuiBatch.DrawTexture(new Rect(sc.x - size / 2f, UnityEngine.Screen.height - sc.y - size / 2f, size, size), tex, ScaleMode.StretchToFill);
            }
            GUI.color = old;
        }

        private static readonly Vector2[] OutlineSteps = { new Vector2(-1, 0), new Vector2(1, 0), new Vector2(0, -1), new Vector2(0, 1) };

        private readonly List<Sprite> statusCells = new List<Sprite>();

        private void DrawStatusIcons(Camera cam)
        {
            if (Event.current.type != EventType.Repaint) return;
            var old = GUI.color;
            Vector2 me = host.MyPosition;
            var q0 = DrunkBlur.Project(cam, WorldView.ToWorld(me)); var q1 = DrunkBlur.Project(cam, WorldView.ToWorld(me + Vector2.right));
            float k0 = Mathf.Max(8f, Vector2.Distance(new Vector2(q0.x, q0.y), new Vector2(q1.x, q1.y))) / 50f;
            float g = Mathf.Max(14f, 16f * k0);
            if (Options.Bool(OptionRows.SmallIconsOption, false)) g *= 0.5f;
            bool allyIcons = Options.Bool(OptionRows.BuffIconsOption, true);
            int frame = (int)(Time.time * 2f);
            var cells = statusCells;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || e.Dead || e.Unseen || !(e.Info.IsEnemy || e.Info.IsPlayer)) continue;
                if (!allyIcons && e.Info.IsPlayer && e != host.Me) continue;
                int fx, fx2;
                e.Stats.TryGetValue(StatsType.Effects, out fx); e.Stats.TryGetValue(StatsType.Effects2, out fx2);
                if (fx == 0 && fx2 == 0) continue;
                cells.Clear();
                for (int bit = 1; bit < StatusIcons.Length; bit++)
                {
                    if (((bit < 32 ? fx >> (bit - 1) : fx2 >> (bit - 32)) & 1) == 0 || StatusIcons[bit] == null) continue;
                    var list = StatusIcons[bit];
                    var sp = sheets.Get(StatusSheetOf(bit), list[frame % list.Length]);
                    if (sp != null) cells.Add(sp);
                }
                if (cells.Count == 0) continue;
                var sc = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) + WorldView.Up * (WorldView.SpriteHeight(e)));
                if (sc.z < 0) continue;
                float x0 = sc.x - g * cells.Count / 2f, y = UnityEngine.Screen.height - sc.y - g * 1.4f;
                for (int i = 0; i < cells.Count; i++)
                {
                    var r = new Rect(x0 + i * g, y, g, g);
                    GUI.color = Color.black;
                    foreach (var d in OutlineSteps)
                        GuiBatch.DrawTexture(new Rect(r.x + d.x, r.y + d.y, g, g), cells[i].texture);
                    GUI.color = Color.white; GuiBatch.DrawTexture(r, cells[i].texture);
                }
            }
            GUI.color = old;
        }

        public void OnDamage(DamagePacket d)
        {
            bool me = host.Me != null && d.TargetId == host.Me.Id;
            bool mine = d.ObjectId == (host.Me != null ? host.Me.Id : -1);
            OwnHit own;
            if (mine && !me && ownHits.TryGetValue(HitKey(d.BulletId, d.TargetId), out own))
            {
                ownHits.Remove(HitKey(d.BulletId, d.TargetId));
                var hitTarget = world.Find(d.TargetId);
                int hpNow = 0; if (hitTarget != null) hitTarget.Stats.TryGetValue(StatsType.HP, out hpNow);
                if (own.Text != null && own.Text.Serial == own.TextSerial && (own.Amount != d.Damage || own.Pierced != d.ArmorPierce))
                {
                    own.Text.Text = DamageText(d.Damage, hpNow);
                    var c = DamageColor(d.ArmorPierce); c.a = own.Text.Color.a;
                    own.Text.Color = c;
                }
                if (hitTarget == null) return;
                if (hitTarget.Dead) AnswerKill(hitTarget, d.BulletId, d.Killed);
                else if (d.Killed) KillOnClient(hitTarget, d.BulletId, true);
                return;
            }
            bool byShot = false; float shotAngle = 0f, shotSpeed = 0f;
            if (!me && !mine)
                for (int i = bullets.Count - 1; i >= 0; i--)
                    if (bullets[i].OwnerId == d.ObjectId && bullets[i].BulletId == d.BulletId)
                    {
                        byShot = true; shotAngle = bullets[i].Angle; shotSpeed = bullets[i].Info.Speed;
                        if (!bullets[i].Info.MultiHit) Kill(i);
                        break;
                    }

            var target = world.Find(d.TargetId);
            if (target == null) return;
            if (target.Dead) { if (mine) AnswerKill(target, d.BulletId, d.Killed); return; }
            if (d.Damage == 0) return;
            if (me)
            {
                DamageShown += d.Damage;
                if (!AnswerHitOnMe(d)) ShowDamage(target, d.Damage, host.Stat(StatsType.HP) - DamageShown, d.ArmorPierce);
                return;
            }
            int targetHp; target.Stats.TryGetValue(StatsType.HP, out targetHp);
            if (!d.Killed && (mine || !Options.Bool("onlyMyDamage", false)))
                AddText(target.Position, DamageText(d.Damage, targetHp), DamageColor(d.ArmorPierce), TextKind.Negative, target);
            if (d.Killed && target.Info != null) AudioManager.Play(target.Info.DeathSound);
            else if (!mine && target.Info != null) AudioManager.Play(target.Info.HitSound);
            if (d.Killed || !mine) DamageEffect(target, d.Killed, byShot, shotAngle, shotSpeed);
        }

        public void ShowText(Vector2 where, string text, Color color, TextKind kind = TextKind.Positive) { AddText(where, text, color, kind); }
        public void ShowText(WorldObject target, string text, Color color, TextKind kind = TextKind.Positive) { AddText(target.Position, text, color, kind, target); }

        public void OnNotification(NotificationPacket n)
        {
            var o = world.Find(n.ObjectId);
            if (o == null) return;
            if (IsAlly(o) && Options.Bool(OptionRows.NoAllyNotificationsOption, false)) return;
            string text = NotificationText(n.Text);
            if (o == host.Me && (text == "Quest Complete!" || text == "Class Quest Completed!")) Notices.Add(text, Notices.Kind.Default);
            bool quest = text == "Quest Complete!" || text == "Class Quest Completed!";
            AddText(o.Position, text, new Color32(n.R, n.G, n.B, 255), text.StartsWith("-") ? TextKind.Negative : quest ? TextKind.QuestComplete : TextKind.Positive, o);
        }

        private static string NotificationText(string raw)
        {
            if (string.IsNullOrEmpty(raw) || raw[0] != '{') return raw;
            var m = System.Text.RegularExpressions.Regex.Match(raw, "\"data\"\\s*:\\s*\"([^\"]*)\"");
            if (m.Success) return m.Groups[1].Value;
            m = System.Text.RegularExpressions.Regex.Match(raw, "\"key\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : raw;
        }

        public int DamageShown;

        public void ShowDamage(WorldObject target, int amount, int healthLeft, bool pierced = false)
        {
            if (IsAlly(target) && Options.Bool(OptionRows.NoAllyDamageOption, false)) return;
            AddText(target.Position, DamageText(amount, healthLeft), DamageColor(pierced), TextKind.Negative, target);
        }

        private bool IsAlly(WorldObject o) { return o != host.Me && o.Info != null && o.Info.IsPlayer; }

        internal static Color DamageColor(bool pierced) { return pierced ? (Color)new Color32(0x90, 0x00, 0xFF, 255) : (Color)new Color32(0xFF, 0x00, 0x00, 255); }

        private static string DamageText(int amount, int healthLeft)
        {
            if (Options.Bool("damageInfo", false)) return "-" + amount + " [" + Mathf.Max(0, healthLeft) + "]";
            if (amount < 0 || amount >= NegativeTexts.Length) return "-" + amount;
            return NegativeTexts[amount] ?? (NegativeTexts[amount] = "-" + amount);
        }
        private static readonly string[] NegativeTexts = new string[10000];

        public void HoldAttackPose()
        {
            if ((host.Stat(StatsType.Effects) & ((1 << 6) | (1 << 21))) != 0) return;
            if (host.Me != null) host.Me.HoldAttack();
        }

        private FloatingText AddText(Vector2 where, string text, Color color, TextKind kind, WorldObject follow = null)
        {
            if (Options.Bool("noDamageText", false)) return null;
            if (follow != null)
            {
                int first = -1, count = 0;
                for (int i = 0; i < texts.Count; i++) if (texts[i].Follow == follow) { if (first < 0) first = i; count++; }
                if (count >= MaxTextsPerObject) { FreeText(texts[first]); texts.RemoveAt(first); }
            }
            var offset = kind == TextKind.Negative && follow != null ? StackDamage(follow, Time.time) : Vector2.zero;
            float born = kind == TextKind.Positive && follow != null ? QueueTime(follow, Time.time) : Time.time;
            var added = freeTexts.Count > 0 ? freeTexts.Pop() : new FloatingText();
            added.Serial++;
            added.Kind = kind; added.Position = where; added.Follow = follow; added.Height = follow != null ? WorldView.SpriteHeight(follow) + 0.2f : 1f;
            added.Text = text; added.Color = color; added.Born = born; added.Offset = offset;
            texts.Add(added);
            if (texts.Count > 60) { FreeText(texts[0]); texts.RemoveAt(0); }
            return added;
        }

        private void FreeText(FloatingText t)
        {
            if (NoTextPool) return;
            t.Follow = null; t.Text = null;
            freeTexts.Push(t);
        }

        private void ExpireTexts()
        {
            int kept = 0;
            for (int i = 0; i < texts.Count; i++)
            {
                var t = texts[i];
                if (Time.time - t.Born > TextLength(t.Kind)) FreeText(t);
                else texts[kept++] = t;
            }
            if (kept < texts.Count) texts.RemoveRange(kept, texts.Count - kept);
        }

        internal const float QueueGap = 0.5f;

        private float QueueTime(WorldObject follow, float now)
        {
            float at = now;
            foreach (var t in texts) if (t.Follow == follow && t.Kind == TextKind.Positive && t.Born + QueueGap > at) at = t.Born + QueueGap;
            return at;
        }

        internal const float RepelMs = 100f, FadeMs = 250f, RepelSpread = 0.4f, RepelReach = 0.3f;
        private static readonly Color FirstFade = new Color(0f, 0.1f, 0.15f, -0.25f), LaterFade = new Color(0f, 0.05f, 0.05f, -0.1f);

        private Vector2 StackDamage(WorldObject follow, float now)
        {
            var offset = Vector2.zero;
            bool young = false;
            foreach (var t in texts) if (t.Follow == follow && t.Kind == TextKind.Negative && (now - t.Born) * 1000f <= RepelMs) { young = true; break; }
            if (young)
            {
                var r = Random.insideUnitCircle * RepelSpread;
                offset = new Vector2(r.x, Mathf.Abs(r.y));
                var start = offset;
                foreach (var t in texts)
                {
                    if (t.Follow != follow || t.Kind != TextKind.Negative || (now - t.Born) * 1000f > RepelMs) continue;
                    var away = start - t.Offset;
                    float d = away.magnitude;
                    if (d > 0f && d < RepelReach) offset += away / d * RepelSpread;
                }
            }
            foreach (var t in texts)
            {
                if (t.Follow != follow || t.Kind != TextKind.Negative) continue;
                float age = (now - t.Born) * 1000f;
                if (age >= FadeMs) continue;
                if (t.Color.a > 0.99f) t.Color += FirstFade;
                else if (age >= 1f && t.Color.a > 0.4f) t.Color += LaterFade;
            }
            return offset;
        }

        private const int MaxTextsPerObject = 11;

        private static readonly float[] NegScale = { 0f, 1f, 0.033f, 1.75f, 0.167f, 1f }, NegRise = { 0f, 0f, 0.167f, 0.25f, 0.667f, 1f };
        private static readonly float[] PosScale = { 0f, 1f }, PosRise = { 0f, 0.25f, 0.167f, 0.5f, 0.667f, 1f };
        private static readonly float[] CondScale = { 0f, 0.8f, 0.05f, 2.5f, 0.167f, 1.5f, 1f, 1.2f }, CondRise = { 0f, 1f, 0.083f, 1.25f, 1f, 1.5f };
        private static readonly float[] LevelScale = { 0.483f, 1f, 0.5f, 2f, 1.333f, 1f }, LevelRise = { 0f, 0f, 0.5f, 0.5f, 2f, 1.5f };
        private static readonly float[] QuestScale = { 0f, 1f, 0.167f, 2f, 1f, 1f }, QuestRise = { 0f, 2f, 1f, 3f };

        private static float TextLength(TextKind k)
        {
            return k == TextKind.Negative ? 0.683f : k == TextKind.Positive ? 0.7f : k == TextKind.Condition || k == TextKind.QuestComplete ? 1.017f : 2.033f;
        }

        private static float Curve(float[] keys, float t)
        {
            if (t <= keys[0]) return keys[1];
            for (int i = 2; i < keys.Length; i += 2)
                if (t < keys[i]) return Mathf.Lerp(keys[i - 1], keys[i + 1], (t - keys[i - 2]) / (keys[i] - keys[i - 2]));
            return keys[keys.Length - 1];
        }

        private static void TextPose(TextKind k, float age, out float scale, out float rise, out float glow)
        {
            float[] s = k == TextKind.Negative ? NegScale : k == TextKind.Positive ? PosScale : k == TextKind.Condition ? CondScale : k == TextKind.QuestComplete ? QuestScale : LevelScale;
            float[] r = k == TextKind.Negative ? NegRise : k == TextKind.Positive ? PosRise : k == TextKind.Condition ? CondRise : k == TextKind.QuestComplete ? QuestRise : LevelRise;
            scale = Curve(s, age); rise = Curve(r, age);
            bool blink = k == TextKind.Condition ? age < 0.083f : k == TextKind.LevelUp && age >= 0.5f && age < 1.333f;
            glow = blink ? Mathf.Sin((age - 0.5f) / 0.833f * Mathf.PI) * (0.5f - 0.5f * Mathf.Cos(age * 2f * Mathf.PI * 3f)) : 0f;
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
                if (b.Info.Trail) Trail(b);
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

        private bool WallBetween(Bullet b, Vector2 from, Vector2 to, out Vector2 at)
        {
            at = to;
            if (float.IsNaN(to.x) || float.IsNaN(to.y)) { at = from; return true; }
            float radius = 0.5f * b.Info.CollisionMult, step = Mathf.Clamp(radius, 0.05f, 0.25f);
            Vector2 d = to - from;
            int steps = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / step));
            for (int i = 1; i <= steps; i++)
            {
                Vector2 p = from + d * ((float)i / steps);
                if (world.StopsShot(p.x, p.y, radius, b.Mine, b.Info.PassesCover)) { at = p; return true; }
            }
            return false;
        }

        private void Trail(Bullet b)
        {
            if (Options.Bool("noParticles", false)) return;
            if (!b.Mine && b.Info.TrailIntensity < 0f) return;
            b.TrailDue = Mathf.Min(b.TrailDue + Time.deltaTime * 180f, 12f);
            for (; b.TrailDue >= 1f; b.TrailDue -= 1f)
                world.Fx.Spark(b.Position, 100f, b.Info.TrailLifetimeMS / 1000f, b.Info.TrailColor, 0.5f, 3f);
        }

        private const int FxStasis = 1 << 21, FxInvincible = 1 << 23, FxInvulnerable = 1 << 24;

        public static float HitHalf(WorldObject o) { return 0.5f * (o != null && o.Info != null ? o.Info.HitboxScale : 1f); }

        internal static float HitHalf(WorldObject o, ProjectileInfo shot) { return HitHalf(o) * (shot != null ? shot.CollisionMult : 1f); }

        internal static bool OutOfHitList(WorldObject e)
        {
            int fx;
            e.Stats.TryGetValue(StatsType.Effects, out fx);
            bool unseen = e.Info != null && e.Info.Invincible &&
                WorldView.SizePercent(e) <= 0f;
            return (e.Info != null && e.Info.Immune) || unseen || (fx & (FxInvincible | FxStasis)) != 0;
        }

        internal WorldObject FindHit(Vector2 at, ProjectileInfo shot, HashSet<int> skip)
        {
            WorldObject best = null;
            float bestD = float.MaxValue;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || !e.Info.IsEnemy || e.Dead || (skip != null && skip.Contains(e.Id)) || OutOfHitList(e)) continue;
                int hpNow;
                bool hasHp = e.Stats.TryGetValue(StatsType.HP, out hpNow);
                if (hasHp && hpNow <= 0) continue;
                float dx = e.Position.x - at.x, dy = e.Position.y - at.y;
                float half = e.Info.Class == "Wall" ? 0.5f : HitHalf(e, shot);
                if (Mathf.Abs(dx) > half || Mathf.Abs(dy) > half) continue;
                float d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        internal static bool InLaser(Vector2 start, float angle, ProjectileInfo shot, Vector2 p)
        {
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float along = Vector2.Dot(p - start, dir);
            if (along < 0f || along > shot.LaserDistance) return false;
            float half = shot.SizePercent / 100f * 0.5f;
            return (p - (start + dir * along)).sqrMagnitude <= half * half;
        }

        private WorldObject FindLaserHit(Bullet b)
        {
            WorldObject best = null;
            float bestD = float.MaxValue;
            foreach (var e in world.Objects)
            {
                if (e.Info == null || !e.Info.IsEnemy || e.Dead || b.Hit.Contains(e.Id) || OutOfHitList(e)) continue;
                int hpNow;
                if (e.Stats.TryGetValue(StatsType.HP, out hpNow) && hpNow <= 0) continue;
                if (!InLaser(b.Start, b.Angle, b.Info, e.Position)) continue;
                float d = (e.Position - b.Start).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        private bool HitEnemies(Bullet b)
        {
            var best = b.Info.LaserDistance > 0f ? IndexedLaserHit(b) : IndexedHit(b.Position, b.Info, b.Hit);
            if (best == null) return false;
            {
                var e = best;
                b.Hit.Add(e.Id);
                int fx; e.Stats.TryGetValue(StatsType.Effects, out fx);
                var report = HitReportFor(fx, e.Info != null && e.Info.Immune);
                if (report == HitReport.Silent) return true;
                if (report == HitReport.NoDamage)
                {
                    if (b.Prediction == null)
                        host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = b.BulletId, TargetId = e.Id, Killed = false, Damage = 0 });
                    return true;
                }

                SessionStats.Hits++;
                if (b.Prediction != null) { b.Prediction.Hits.Add(e.Id); HitShows(e, b); return true; }
                bool killed = ShowOwnHit(e, b.BulletId, b.Damage, b.Info);
                host.Send(new EnemyHitPacket { Time = host.NowMs, BulletId = b.BulletId, TargetId = e.Id, Killed = killed, Damage = 0 });
                if (!killed) HitShows(e, b);
                return true;
            }
        }
        internal enum HitReport { Normal, NoDamage, Silent }

        internal static HitReport HitReportFor(int effects, bool immuneHazard)
        {
            if (immuneHazard || (effects & FxInvincible) != 0) return HitReport.Silent;
            if ((effects & (FxInvulnerable | FxStasis)) != 0) return HitReport.NoDamage;
            return HitReport.Normal;
        }

        private void HitShows(WorldObject e, Bullet b)
        {
            DamageEffect(e, false, true, b.Angle, b.Info.Speed);
            AudioManager.Play(e.Info.HitSound);
        }

        public System.Action PetStasisHit;

        internal static bool CarriesPetStasis(ProjectileInfo p)
        {
            if (p == null) return false;
            foreach (var e in p.Effects) if (e.Key == "Stasis") return true;
            return false;
        }

        private bool HitMe(Bullet b)
        {
            if (host.Me == null || b.Hit.Contains(host.Me.Id)) return false;
            if (host.DashUnhittable) return false;
            float half = HitHalf(host.Me, b.Info);
            if (b.Info.LaserDistance > 0f) { if (!InLaser(b.Start, b.Angle, b.Info, host.MyPosition)) return false; }
            else if (Mathf.Abs(host.MyPosition.x - b.Position.x) >= half || Mathf.Abs(host.MyPosition.y - b.Position.y) >= half) return false;
            b.Hit.Add(host.Me.Id);
            if (host.Me.Info != null && (host.Stat(StatsType.Effects) & (FxInvulnerable | FxInvincible)) == 0)
            {
                AudioManager.Play(host.Me.Info.HitSound); LastHitMe = Time.time;
                DamageEffect(host.Me, false, true, b.Angle, b.Info.Speed);
            }
            host.Send(new PlayerHitPacket { BulletId = b.BulletId, ObjectId = b.OwnerId });
            if (PetStasisHit != null && CarriesPetStasis(b.Info)) PetStasisHit();
            ShowHitOnMe(b);
            return true;
        }

        private struct HitOnMe { public int OwnerId; public FloatingText Text; public int TextSerial; public int Amount; public bool Pierced; public float At; }
        private readonly List<HitOnMe> hitsOnMe = new List<HitOnMe>();

        private void ShowHitOnMe(Bullet b)
        {
            int fx = host.Stat(StatsType.Effects), fx2 = host.Stat(StatsType.Effects2);
            if (host.Me == null || b.Damage <= 0 || (fx & (FxStasis | FxInvincible | FxInvulnerable)) != 0) return;
            bool broken = (fx & (1 << 26)) != 0, pierced = b.Info.ArmorPiercing || broken;
            int amount = b.Info.ArmorPiercing ? b.Damage : ShotRoll.AfterDefense(b.Damage, host.Stat(StatsType.Defense), broken, (fx & (1 << 25)) != 0,
                (fx2 & Fx2Exposed) != 0, (fx2 & Fx2Petrified) != 0, (fx2 & Fx2Curse) != 0, 0f, 0f);
            amount = Mathf.Max(1, amount);
            int hp = host.Stat(StatsType.HP) - DamageShown - UnansweredOnMe();
            hitsOnMe.RemoveAll(h => Time.time - h.At > HitOnMeWait);
            var text = AddText(host.Me.Position, DamageText(amount, hp - amount), DamageColor(pierced), TextKind.Negative, host.Me);
            hitsOnMe.Add(new HitOnMe { OwnerId = b.OwnerId, Text = text, TextSerial = text != null ? text.Serial : 0, Amount = amount, Pierced = pierced, At = Time.time });
        }
        private const float HitOnMeWait = 1.5f;

        private int UnansweredOnMe()
        {
            int n = 0;
            foreach (var h in hitsOnMe) if (Time.time - h.At <= HitOnMeWait) n += h.Amount;
            return n;
        }

        private bool AnswerHitOnMe(DamagePacket d)
        {
            int i = -1;
            for (int j = 0; j < hitsOnMe.Count; j++) if (hitsOnMe[j].OwnerId == d.ObjectId && Time.time - hitsOnMe[j].At <= HitOnMeWait) { i = j; break; }
            if (i < 0) return false;
            var h = hitsOnMe[i];
            hitsOnMe.RemoveAt(i);
            if (h.Text != null && h.Text.Serial == h.TextSerial && (h.Amount != d.Damage || h.Pierced != d.ArmorPierce))
            {
                h.Text.Text = DamageText(d.Damage, host.Stat(StatsType.HP) - DamageShown);
                var c = DamageColor(d.ArmorPierce); c.a = h.Text.Color.a;
                h.Text.Color = c;
            }
            return true;
        }

        private void Kill(int index)
        {
            if (!deferPlace) FinishPlacing();
            var b = bullets[index];
            if (b.Prediction != null) { b.Prediction.Live = null; b.Prediction = null; }
            Hide(b);
            pool.Push(b);
            bullets.RemoveAt(index);
        }

        internal const float ShotZ = 0.5f;

        private static AnimDef LoopAnim(ObjectInfo art)
        {
            foreach (var a in art.Animations)
                if (a.Id == null && a.PeriodMs == 0 && a.Prob >= 1f && a.Frames.Count > 0) return a;
            return null;
        }

        private Sprite[] LoopFrames(ObjectInfo art)
        {
            var a = LoopAnim(art);
            if (a == null) return null;
            var all = new Sprite[a.Frames.Count];
            for (int i = 0; i < all.Length; i++)
            {
                var t = a.Frames[i].Textures.Count > 0 ? a.Frames[i].Textures[0] : art.Texture;
                all[i] = sheets.Get(t);
                if (all[i] == null) return null;
            }
            return all;
        }

        private static float[] FrameEnds(ObjectInfo art)
        {
            var a = LoopAnim(art);
            var ends = new float[a.Frames.Count];
            float t = 0f;
            for (int i = 0; i < ends.Length; i++) { t += Mathf.Max(1, a.Frames[i].TimeMs) / 1000f; ends[i] = t; }
            return ends;
        }

        private void Animate(Bullet b)
        {
            if (b.Frames == null || b.Renderer == null) return;
            float loop = b.FrameEnds[b.FrameEnds.Length - 1], t = (Time.time - b.StartTime) % loop;
            int k = 0;
            while (k < b.FrameEnds.Length - 1 && t >= b.FrameEnds[k]) k++;
            if (k == b.Frame) return;
            b.Frame = k;
            b.Art = b.Frames[k];
            ShowArt(b);
        }

        private void Place(Bullet b)
        {
            if (b.Go == null) return;
            Animate(b);
            if (OldFight) { PlaceAsBefore(b); return; }
            var ground = WorldView.ToWorld(b.Position);
            var w = ground + new Vector3(0f, 0f, -b.Z);
            int order = WorldView.DepthOrder(w) + 3;
            if (order != b.Order && b.Renderer != null) { b.Order = order; b.Renderer.sortingOrder = order; }
            var turn = ShotTurn(b);
            if (deferPlace && b.Slot >= 0)
            {
                shotPos[b.Slot] = w; shotRot[b.Slot] = turn; shotMoved[b.Slot] = 1;
                if (shadowMesh != null) shadowGround[b.Slot] = ground;
                return;
            }
            FinishPlacing();
            b.Go.transform.SetPositionAndRotation(w, turn);
            PlaceShadow(b, ground);
        }

        private void Hide(Bullet b)
        {
            if (b.Go != null) b.Go.SetActive(false);
            if (shadowMesh != null && b.Slot >= 0 && shadowWidth[b.Slot] > 0f)
            {
                FinishPlacing();
                shadowWidth[b.Slot] = 0f;
                Quad(b.Slot, Vector3.zero, 0f, 1f, 0f, shadowVerts);
            }
        }

        private void DressShadow(Bullet b, ObjectInfo art, int artHeight)
        {
            bool on = art != null && art.ShadowSize > 0f && WorldView.DrawShadows && !ShotShadowsOff && b.Slot >= 0;
            if (b.Slot < 0 || (!on && shadowMesh == null)) return;
            if (shadowMesh == null) MakeShadowMesh();
            FinishPlacing();
            float w = on ? 1.2f * (artHeight / 8f) * art.ShadowSize / 400f : 0f;
            shadowWidth[b.Slot] = w;
            if (!on) return;
            int light = art.ShadowColor;
            var c = light == 0 ? new Color32(0, 0, 0, 255) : new Color32((byte)(light >> 16), (byte)(light >> 8), (byte)light, 255);
            for (int k = 0; k < 4; k++) shadowColors[b.Slot * 4 + k] = c;
            shadowColorsChanged = true;
        }

        private void PlaceShadow(Bullet b, Vector3 ground)
        {
            if (shadowMesh == null || b.Slot < 0) return;
            shadowGround[b.Slot] = ground;
            float yaw = WorldView.Yaw * Mathf.Deg2Rad;
            Quad(b.Slot, ground, shadowWidth[b.Slot], Mathf.Cos(yaw), Mathf.Sin(yaw), shadowVerts);
        }

        private static void Quad(int i, Vector3 g, float w, float cos, float sin, NativeArray<Vector3> v)
        {
            float hx = w * 0.5f, hy = w * 0.25f;
            float ax = cos * hx, ay = sin * hx, bx = -sin * hy, by = cos * hy;
            v[i * 4] = new Vector3(g.x - ax - bx, g.y - ay - by, g.z);
            v[i * 4 + 1] = new Vector3(g.x + ax - bx, g.y + ay - by, g.z);
            v[i * 4 + 2] = new Vector3(g.x - ax + bx, g.y - ay + by, g.z);
            v[i * 4 + 3] = new Vector3(g.x + ax + bx, g.y + ay + by, g.z);
        }

        private TransformAccessArray shotTransforms;
        private NativeArray<Vector3> shotPos;
        private NativeArray<Quaternion> shotRot;
        private NativeArray<byte> shotMoved;
        private JobHandle placing;
        private bool placingScheduled, deferPlace;

        private struct PlaceShots : IJobParallelForTransform
        {
            [ReadOnly] public NativeArray<Vector3> Pos;
            [ReadOnly] public NativeArray<Quaternion> Rot;
            public NativeArray<byte> Moved;
            public void Execute(int i, TransformAccess t)
            {
                if (Moved[i] == 0) return;
                Moved[i] = 0;
                t.SetPositionAndRotation(Pos[i], Rot[i]);
            }
        }

        private NativeArray<Vector3> shadowGround;
        private NativeArray<float> shadowWidth;
        private NativeArray<Vector3> shadowVerts;
        private NativeArray<Color32> shadowColors;
        private Mesh shadowMesh;
        private int shadowMeshQuads, shadowUploaded = -1;
        private bool shadowColorsChanged;

        private struct PlaceShadows : IJobParallelFor
        {
            [ReadOnly] public NativeArray<Vector3> Ground;
            [ReadOnly] public NativeArray<float> Width;
            public float Cos, Sin;
            [NativeDisableParallelForRestriction] public NativeArray<Vector3> Verts;
            public void Execute(int i) { Quad(i, Ground[i], Width[i], Cos, Sin, Verts); }
        }

        private void MakeShadowMesh()
        {
            shadowMesh = new Mesh { name = "shot shadows", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            shadowMesh.MarkDynamic();
            var g = new GameObject("shot shadows");
            g.transform.SetParent(root, false);
            g.AddComponent<MeshFilter>().sharedMesh = shadowMesh;
            var r = g.AddComponent<MeshRenderer>();
            r.sharedMaterial = new Material(defaultShotMaterial) { mainTexture = WorldView.ShadowSprite().texture };
            r.sortingOrder = WorldView.ShadowOrder;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void UploadShadows()
        {
            if (shadowMesh == null || shadowUploaded == Time.frameCount) return;
            shadowUploaded = Time.frameCount;
            int quads = shotPos.Length;
            if (quads != shadowMeshQuads)
            {
                shadowMeshQuads = quads;
                shadowMesh.Clear();
                shadowMesh.SetVertices(shadowVerts, 0, quads * 4);
                var uv = new Vector2[quads * 4];
                var index = new int[quads * 6];
                for (int i = 0; i < quads; i++)
                {
                    uv[i * 4] = new Vector2(0f, 0f); uv[i * 4 + 1] = new Vector2(1f, 0f); uv[i * 4 + 2] = new Vector2(0f, 1f); uv[i * 4 + 3] = new Vector2(1f, 1f);
                    index[i * 6] = i * 4; index[i * 6 + 1] = i * 4 + 2; index[i * 6 + 2] = i * 4 + 1;
                    index[i * 6 + 3] = i * 4 + 2; index[i * 6 + 4] = i * 4 + 3; index[i * 6 + 5] = i * 4 + 1;
                }
                shadowMesh.SetUVs(0, uv);
                shadowMesh.SetColors(shadowColors, 0, quads * 4);
                shadowMesh.SetIndices(index, MeshTopology.Triangles, 0, false);
                shadowMesh.bounds = new Bounds(Vector3.zero, new Vector3(100000f, 100000f, 1000f));
                shadowColorsChanged = false;
                return;
            }
            shadowMesh.SetVertices(shadowVerts, 0, quads * 4, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices);
            if (shadowColorsChanged) { shadowColorsChanged = false; shadowMesh.SetColors(shadowColors, 0, quads * 4); }
        }

        private int AddSlot(Transform t)
        {
            FinishPlacing();
            if (!shotTransforms.isCreated) shotTransforms = new TransformAccessArray(256);
            int slot = shotTransforms.length;
            shotTransforms.Add(t);
            if (slot >= shotPos.Length)
            {
                int size = Mathf.Max(256, shotPos.Length * 2);
                Grow(ref shotPos, size); Grow(ref shotRot, size); Grow(ref shotMoved, size);
                Grow(ref shadowGround, size); Grow(ref shadowWidth, size); Grow(ref shadowVerts, size * 4); Grow(ref shadowColors, size * 4);
            }
            return slot;
        }

        private static void Grow<T>(ref NativeArray<T> a, int size) where T : struct
        {
            var bigger = new NativeArray<T>(size, Allocator.Persistent, NativeArrayOptions.ClearMemory);
            if (a.IsCreated) { NativeArray<T>.Copy(a, bigger, a.Length); a.Dispose(); }
            a = bigger;
        }

        private void FinishPlacing()
        {
            if (!placingScheduled) return;
            placingScheduled = false;
            placing.Complete();
        }

        private void DisposeSlots()
        {
            FinishPlacing();
            if (shotTransforms.isCreated) shotTransforms.Dispose();
            if (shotPos.IsCreated) shotPos.Dispose();
            if (shotRot.IsCreated) shotRot.Dispose();
            if (shotMoved.IsCreated) shotMoved.Dispose();
            if (shadowGround.IsCreated) shadowGround.Dispose();
            if (shadowWidth.IsCreated) shadowWidth.Dispose();
            if (shadowVerts.IsCreated) shadowVerts.Dispose();
            if (shadowColors.IsCreated) shadowColors.Dispose();
        }

        private static Quaternion ShotTurn(Bullet b)
        {
            float t = Time.time - b.StartTime;
            float spin = b.Spin != 0f ? t * 1000f / b.Spin * Mathf.Rad2Deg : 0f;
            float angle = FacingAt(b, t);
            return WorldView.CamRotation * Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg - WorldView.Yaw - b.Correction - spin);
        }

        private void PlaceAsBefore(Bullet b)
        {
            if (b.Go == null) return;
            b.Go.transform.position = WorldView.ToWorld(b.Position) + new Vector3(0f, 0f, -b.Z);
            if (b.Renderer != null)
            {
                b.Renderer.sortingOrder = WorldView.DepthOrder(b.Go.transform.position) + 3;
            }
            float t = Time.time - b.StartTime;
            float spin = b.Spin != 0f ? t * 1000f / b.Spin * Mathf.Rad2Deg : 0f;
            float angle = FacingAt(b, t);
            b.Go.transform.rotation = WorldView.CamRotation * Quaternion.Euler(0, 0, -angle * Mathf.Rad2Deg - WorldView.Yaw - b.Correction - spin);
        }

        private const int AtlasSize = 1024;
        private Material defaultShotMaterial;
        private static readonly bool ShotPagesOff = false;
        private sealed class PageCopy { public Texture2D TriedOn; public Sprite Sprite; }
        private readonly Dictionary<Sprite, PageCopy> pageShots = new Dictionary<Sprite, PageCopy>();

        private void ShowArt(Bullet b)
        {
            var sp = b.Art;
            Sprite drawn = null;
            Material m = defaultShotMaterial;
            if (OldFight) drawn = sp;
            else
            {
                if (!ShotPagesOff) { drawn = PageShot(sp); if (drawn != null) m = WorldView.ShotMaterial; }
                if (drawn == null) drawn = AtlasSprite(sp) ?? sp;
            }
            b.Renderer.sprite = drawn;
            if (m != null && b.Renderer.sharedMaterial != m) b.Renderer.sharedMaterial = m;
        }

        private Sprite PageShot(Sprite sp)
        {
            if (sp == null) return null;
            var page = PictureAtlas.ShotPage;
            if (page == null) return null;
            PageCopy c;
            if (!pageShots.TryGetValue(sp, out c)) { c = new PageCopy(); pageShots[sp] = c; }
            if (c.TriedOn == page) return c.Sprite;
            c.TriedOn = page;
            var fresh = PictureAtlas.Shot(sp);
            if (fresh != null) c.Sprite = fresh;
            return c.Sprite;
        }

        private readonly Dictionary<Sprite, Sprite> atlasSprites = new Dictionary<Sprite, Sprite>();
        private readonly List<Texture2D> atlasPages = new List<Texture2D>();
        private int atlasX, atlasY, atlasRow;

        private Sprite AtlasSprite(Sprite sp)
        {
            if (sp == null) return null;
            Sprite copy;
            if (atlasSprites.TryGetValue(sp, out copy)) return copy;
            copy = null;
            var tex = sp.texture;
            var r = sp.textureRect;
            int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height), sx = Mathf.RoundToInt(r.x), sy = Mathf.RoundToInt(r.y);
            if (tex != null && w > 0 && h > 0 && w + 2 <= AtlasSize && h + 2 <= AtlasSize && tex.format == TextureFormat.RGBA32 && tex.mipmapCount == 1
                && sp.packed == false && r.width.CompareTo(w) == 0 && r.height.CompareTo(h) == 0 && sp.rect == r
                && SystemInfo.copyTextureSupport != UnityEngine.Rendering.CopyTextureSupport.None
                && SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                if (atlasPages.Count == 0) NewPage();
                if (atlasX + w + 2 > AtlasSize) { atlasX = 0; atlasY += atlasRow; atlasRow = 0; }
                if (atlasY + h + 2 > AtlasSize) NewPage();
                var page = atlasPages[atlasPages.Count - 1];
                int dx = atlasX + 1, dy = atlasY + 1;
                Graphics.CopyTexture(tex, 0, 0, sx, sy, w, h, page, 0, 0, dx, dy);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, 1, h, page, 0, 0, dx - 1, dy);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy, 1, h, page, 0, 0, dx + w, dy);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, w, 1, page, 0, 0, dx, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx, sy + h - 1, w, 1, page, 0, 0, dx, dy + h);
                Graphics.CopyTexture(tex, 0, 0, sx, sy, 1, 1, page, 0, 0, dx - 1, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy, 1, 1, page, 0, 0, dx + w, dy - 1);
                Graphics.CopyTexture(tex, 0, 0, sx, sy + h - 1, 1, 1, page, 0, 0, dx - 1, dy + h);
                Graphics.CopyTexture(tex, 0, 0, sx + w - 1, sy + h - 1, 1, 1, page, 0, 0, dx + w, dy + h);
                atlasX += w + 2; atlasRow = Mathf.Max(atlasRow, h + 2);
                copy = Sprite.Create(page, new Rect(dx, dy, w, h), new Vector2(sp.pivot.x / w, sp.pivot.y / h), sp.pixelsPerUnit, 0, SpriteMeshType.FullRect);
            }
            atlasSprites[sp] = copy;
            return copy;
        }

        private void NewPage()
        {
            var page = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "shot atlas" };
            page.Apply(false, true);
            atlasPages.Add(page);
            atlasX = atlasY = atlasRow = 0;
        }

        internal static readonly Color HpBarBack = new Color(0.2196f, 0.0627f, 0.0588f), HpBarFill = new Color32(0x20, 0xFE, 0x06, 255),
            HpBarHalf = new Color32(0xFF, 0x80, 0x10, 255), HpBarLow = new Color32(0xDE, 0x38, 0x3D, 255);
        internal static readonly Color BreathBarBack = new Color(0.1294f, 0.1569f, 0.3843f), BreathBarFill = new Color(0.149f, 0.7922f, 1f);
        internal static readonly Color FrostBarFill = Color.white;
        internal static readonly Color HpBarCombat = new Color(0.996f, 0.827f, 0.188f);

        internal static bool HasHpBar(WorldObject e, WorldObject me, int option, out float scale)
        {
            scale = 1f;
            if (e.Info == null || option == 3) return false;
            if (e.Info.IsPlayer) return e == me ? option == 0 || option == 1 || option == 4 : option == 4 || option == 5;
            if (option == 1 || option == 5 || e.Info.HealthBar < 0) return false;
            if (!e.Info.IsEnemy && e.Info.HealthBar <= 0) return false;
            if (e.Info.DrawOnGround) return false;
            if (Invisible(e)) return false;
            if (e.Info.IsEnemy && Invulnerable(e)) return false;
            if (e.Info.IsEnemy && (e.Info.NoMiniMap || e.Info.Invincible || HasInvincible(e))) return e.Info.HealthBar > 0;
            if (e.Info.IsEnemy && e.Info.Class == "Character") return true;
            if (e.Info.HealthBar > 0 || e.Info.IsEnemy) { scale = 1.25f; return true; }
            return false;
        }

        internal static bool Invisible(WorldObject e)
        {
            return e.ClearPicture || WorldView.SizePercent(e) <= 0f;
        }

        private static bool HasInvincible(WorldObject e)
        {
            int fx;
            return e.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & FxInvincible) != 0;
        }

        private static bool Invulnerable(WorldObject e)
        {
            int fx;
            return e.Stats.TryGetValue(StatsType.Effects, out fx) && (fx & FxInvulnerable) != 0;
        }

        internal Rect BreathBarDrawn;
        internal Rect FrostBarDrawn;

        public void DrawOverlays(Camera cam)
        {
            BreathBarDrawn = new Rect();
            FrostBarDrawn = new Rect();
            var white = Texture2D.whiteTexture;
            var old = GUI.color;
            DrawStatusIcons(cam);
            DrawHexIcons(cam);
            FightPerf.Begin(FightPerf.Bars);
            int bars = Options.Int("hpBars", 0);
            bool dynamicHp = Options.Bool(OptionRows.HpColorsPlayerOption, true);
            float tile = WorldView.ScreenPixelsPerTile * WorldView.Zoom;
            foreach (var e in world.Objects)
            {
                float k;
                if (e.Dead || e.Unseen) continue;
                bool hpBar = HasHpBar(e, host.Me, bars, out k);
                int breath = 0;
                bool breathBar = e == host.Me && e.Stats.TryGetValue(StatsType.OxygenBar, out breath);
                int frost = 0;
                bool frostBar = e == host.Me && e.Stats.TryGetValue(StatsType.Blizzard, out frost);
                if (frostBar && !breathBar) { breathBar = true; breath = frost; }
                else frostBar = false;
                if (!hpBar && !breathBar) continue;
                if (EntranceFx.Hiding(e)) continue;
                int hp, max;
                if (!e.Stats.TryGetValue(StatsType.HP, out hp) || !e.Stats.TryGetValue(StatsType.MaximumHP, out max) || max <= 0) continue;
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(e.Position) - WorldView.Up * (0.1f * k));
                if (sp.z < 0) continue;
                float w = 0.9f * tile * k, h = Mathf.Max(2f, 0.1f * tile * k), ring = Mathf.Max(1f, Mathf.Round(0.025f * tile * k));
                float x = sp.x - w / 2f, y = UnityEngine.Screen.height - sp.y;
                if (hpBar)
                {
                    int fxBar; e.Stats.TryGetValue(StatsType.Effects, out fxBar);
                    GUI.color = (fxBar & FxInCombat) != 0 ? HpBarCombat : Color.black;
                    GuiBatch.DrawTexture(new Rect(x - ring, y - ring, w + 2f * ring, h + 2f * ring), white);
                    GUI.color = HpBarBack; GuiBatch.DrawTexture(new Rect(x, y, w, h), white);
                    float hf = Mathf.Clamp01(hp / (float)max);
                    GUI.color = e == host.Me && dynamicHp ? (hf >= 0.5f ? HpBarFill : hf >= 0.2f ? HpBarHalf : HpBarLow) : HpBarFill;
                    GuiBatch.DrawTexture(new Rect(x, y, w * hf, h), white);
                }
                if (breathBar)
                {
                    float by = hpBar ? y + h + ring : y;
                    GUI.color = Color.black;
                    GuiBatch.DrawTexture(hpBar ? new Rect(x - ring, by, w + 2f * ring, h + ring) : new Rect(x - ring, by - ring, w + 2f * ring, h + 2f * ring), white);
                    GUI.color = BreathBarBack; GuiBatch.DrawTexture(new Rect(x, by, w, h), white);
                    GUI.color = frostBar ? FrostBarFill : BreathBarFill; GuiBatch.DrawTexture(new Rect(x, by, w * Mathf.Clamp01(breath / 100f), h), white);
                    BreathBarDrawn = new Rect(x, by, w, h);
                    if (frostBar) FrostBarDrawn = new Rect(x, by, w * Mathf.Clamp01(breath / 100f), h);
                }
            }
            FightPerf.End(FightPerf.Bars);
            FightPerf.Begin(FightPerf.Texts);

            float textPx = Mathf.Max(12f, UiText.Px(UiText.DamageNumber, WorldView.ScreenPixelsPerTile * WorldView.Zoom));
            var oldMatrix = GUI.matrix;
            foreach (var t in texts)
            {
                float age = Time.time - t.Born, scale, rise, glow;
                if (age < 0f) continue;
                TextPose(t.Kind, age, out scale, out rise, out glow);
                if (t.Follow != null && (t.Follow.Dead || t.Follow.Go == null)) t.Follow = null;
                if (t.Follow != null)
                {
                    t.Position = t.Follow.Position;
                    if (t.Follow.Renderer != null) t.Height = WorldView.SpriteHeight(t.Follow) + 0.2f;
                }
                var sp = DrunkBlur.Project(cam, WorldView.ToWorld(t.Position) + WorldView.Up * (t.Height + rise));
                float cx = sp.x + t.Offset.x * tile, cy = UnityEngine.Screen.height - sp.y - t.Offset.y * tile;
                var rect = new Rect(cx - 150, cy - 12, 300, 24);
                var tint = glow > 0f ? Color.Lerp(t.Color, new Color(1f, 1f, 1f, t.Color.a), glow * 0.6f) : t.Color;
                if (TmpGui.Enabled && !OldFight)
                {
                    TmpGui.Pop(scale, new Vector2(cx, cy));
                    UiText.Draw(rect, t.Text, UiText.DamageNumber, tint, textPx);
                    TmpGui.EndPop();
                    continue;
                }
                GUI.matrix = oldMatrix;
                GUIUtility.ScaleAroundPivot(new Vector2(scale, scale), new Vector2(cx, cy));
                UiText.Draw(rect, t.Text, UiText.DamageNumber, tint, textPx);
            }
            GUI.matrix = oldMatrix;
            GUI.color = old;
            FightPerf.End(FightPerf.Texts);
        }
    }

}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
