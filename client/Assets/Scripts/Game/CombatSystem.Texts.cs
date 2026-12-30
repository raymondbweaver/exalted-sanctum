using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class CombatSystem
    {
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
            var m = System.Text.RegularExpressions.Regex.Match(raw, "\"data\"\\s*:\\s*\"([^\"]*)\"", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(1));
            if (m.Success) return m.Groups[1].Value;
            m = System.Text.RegularExpressions.Regex.Match(raw, "\"key\"\\s*:\\s*\"([^\"]*)\"", System.Text.RegularExpressions.RegexOptions.None, System.TimeSpan.FromSeconds(1));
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

    }
}
// Last modified by raymond at 11:49 AM EST December 30th, 2026
