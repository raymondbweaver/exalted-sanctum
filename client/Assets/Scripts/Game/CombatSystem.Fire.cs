using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {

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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
