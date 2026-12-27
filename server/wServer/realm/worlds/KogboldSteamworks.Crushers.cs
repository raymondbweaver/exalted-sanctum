using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class KogboldSteamworks
    {
        private const string BossCrusher = "KSW Boss Crusher", RepeatingCrusher = "KSW Boss Crusher Repeating";
        internal const int CrusherWarnMs = 1400, CrusherDownBeforeSlamMs = 400, CrusherGoneAfterSlamMs = 200;
        private const float RepeatingFirstWarn = 1.0f, RepeatingWarn = 1.4f;

        private sealed class CrusherBeat
        {
            public int Handle;
            public Entity E;
            public double Down, Gone;
            public bool IsDown;
        }

        private readonly List<CrusherBeat> crusherBeats = new List<CrusherBeat>();

        private static ShowEffectPacket Warning(float seconds, float size = 1.0f)
        {
            return new ShowEffectPacket { EffectType = EffectType.CircleTelegraph, PosA = new Position { X = seconds, Y = size } };
        }

        private static void RebuildCrushers(Segment seg)
        {
            var crushers = new HashSet<string>();
            var kept = new List<Ev>(seg.Events.Count);
            int made = 0;
            foreach (var ev in seg.Events)
            {
                if (ev.Kind == 'S')
                {
                    if (ev.F[4].Trim() == BossCrusher) { crushers.Add(ev.F[0]); continue; }
                    crushers.Remove(ev.F[0]);
                }
                else if ((ev.Kind == 'Z' || ev.Kind == 'H' || ev.Kind == 'R') && crushers.Contains(ev.F[0]))
                {
                    if (ev.Kind == 'R') crushers.Remove(ev.F[0]);
                    continue;
                }
                else if (ev.Kind == 'A' && ev.F[5].Trim() == BossCrusher)
                {
                    int born = Math.Max(0, ev.Ms - CrusherWarnMs);
                    kept.Add(new Ev
                    {
                        Kind = 'S', Ms = born, Warn = ev.Ms - born,
                        F = new[] { (-++made).ToString(CultureInfo.InvariantCulture), "-", ev.F[0], ev.F[1], BossCrusher }
                    });
                }
                kept.Add(ev);
            }
            seg.Events.Clear();
            seg.Events.AddRange(kept.OrderBy(e => e.Ms));
        }

        private void CrusherMade(int handle, Entity e, Ev ev)
        {
            if (ev.Warn > 0)
            {
                BirthEffects.Attach(e, Warning(ev.Warn / 1000f));
                crusherBeats.Add(new CrusherBeat
                {
                    Handle = handle, E = e,
                    Down = Clock + Math.Max(0, ev.Warn - CrusherDownBeforeSlamMs) / Speed,
                    Gone = Clock + (ev.Warn + CrusherGoneAfterSlamMs) / Speed
                });
            }
            else if (ev.F[1] == "-" && ev.F[4].Trim() == RepeatingCrusher)
                BirthEffects.Attach(e, Warning(RepeatingFirstWarn));
            else if (ev.F[4].Trim() == "KSW Boss Laser Indicator")
                BirthEffects.Attach(e, Warning(1.2f, 0.6f));
        }

        private void CrusherStyled(Entity e, string style)
        {
            if (style == "SetAlt1" && e.ObjectDesc != null && e.ObjectDesc.ObjectId == RepeatingCrusher)
                BirthEffects.Send(e, Warning(RepeatingWarn));
        }

        private void StepCrushers(RealmTime time)
        {
            for (int i = crusherBeats.Count - 1; i >= 0; i--)
            {
                var b = crusherBeats[i];
                if (b.E.Owner != this) { crusherBeats.RemoveAt(i); continue; }
                if (!b.IsDown && Clock >= b.Down)
                {
                    b.IsDown = true;
                    b.E.SetPresentationStyle("SetAlt0", time);
                }
                if (Clock < b.Gone) continue;
                Remove(b.E);
                Entity now;
                if (helpers.TryGetValue(b.Handle, out now) && now == b.E) helpers.Remove(b.Handle);
                crusherBeats.RemoveAt(i);
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
