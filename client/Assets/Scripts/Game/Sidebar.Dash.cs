using ExaltedSanctum.Protocol;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private int dashItem = -1, dashCharges;
        private float channelEnd, dashWindowEnd, dashNext;
        private bool channelPending;
        private ActivateInfo dashChannel;

        private void StartChannel(ObjectInfo item)
        {
            dashChannel = item.Activates.Find(a => a.Kind == "ChannelDash");
            if (dashChannel == null) return;
            dashItem = item.Type;
            dashCharges = 0;
            channelPending = true;
            channelEnd = Time.time + dashChannel.Number("channelTime", 500f) / 1000f;
            dashWindowEnd = channelEnd + dashChannel.Number("duration");
            dashNext = channelEnd;
            var me = host.Me;
            if (me != null)
                world.Fx.ShowEffect(new ShowEffectPacket { EffectType = 37, TargetId = me.Id, Duration = channelEnd - Time.time, A = 0xFF, R = 0xFF, G = 0xFF, B = 0xFF }, me);
        }

        public bool ChannelConfirmed()
        {
            if (!channelPending || dashChannel == null) return false;
            channelPending = false;
            dashCharges = Mathf.Max(1, (int)dashChannel.Number("amount", 1f));
            return true;
        }

        private void TryDash(Vector2 aim)
        {
            ObjectInfo item;
            var me = host.Me;
            if (me == null) return;
            bool held = (Stat(me, StatsType.Effects) & ((1 << 20) | (1 << 21) | (1 << 13))) != 0 || (Stat(me, StatsType.Effects2) & CombatSystem.Fx2Petrified) != 0;
            if (dashCharges <= 0 || Time.time < channelEnd || Time.time < dashNext || host.Dashing || held
                || !data.Objects.TryGetValue(dashItem, out item) || item.Dash == null)
            {
                AudioManager.Play("error");
                return;
            }
            var dash = item.Dash;
            Vector2 from = host.MyPosition, to = DashEnd(from, aim, dash.Number("minDistance", 1f), dash.Number("maxDistance", 5f));
            if (Vector2.Distance(from, to) < dash.Number("minDistance", 1f)) { AudioManager.Play("error"); return; }
            dashCharges--;
            int rgb;
            string c = dash.Text("color", "0xffffff").Trim().ToLowerInvariant();
            if (!int.TryParse(c.StartsWith("0x") ? c.Substring(2) : c, System.Globalization.NumberStyles.HexNumber, null, out rgb)) rgb = 0xffffff;
            host.SendNow(new DashStartPacket { Time = host.NowMs, Start = new Position(from.x, from.y), End = new Position(to.x, to.y) });
            host.StartDash(to, dash.Number("speed", 3f) / 1000f, (int)(dash.Number("postCondDuration", 0.2f) * 1000f),
                new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f));
        }

        public void DashEnded()
        {
            ObjectInfo item;
            float cooldown = data.Objects.TryGetValue(dashItem, out item) && item.Dash != null ? item.Dash.Number("cooldown", 0.2f) : 0.2f;
            dashNext = Time.time + cooldown;
            abilityUntil = Mathf.Max(abilityUntil, Time.time + 0.1f);
        }

        private Vector2 DashEnd(Vector2 from, Vector2 aim, float min, float max)
        {
            Vector2 dir = aim - from;
            float dist = dir.magnitude;
            dir = dist > 0.0001f ? dir / dist : new Vector2(1f, 0f);
            float d = dist < min + 0.01f ? min + 0.01f : Mathf.Min(dist, max);
            Vector2 delta = Clear(from, dir * d);
            if (delta.magnitude < 0.1f)
            {
                var axis = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y) ? new Vector2(Mathf.Sign(dir.x) * d, 0f) : new Vector2(0f, Mathf.Sign(dir.y) * d);
                delta = Clear(from, axis);
            }
            var end = from + delta;
            return world.MovePlayer(from, end);
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
