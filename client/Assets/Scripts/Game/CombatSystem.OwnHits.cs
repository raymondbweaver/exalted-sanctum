using System.Collections.Generic;
using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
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
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
