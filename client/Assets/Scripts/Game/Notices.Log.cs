using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public static partial class Notices
    {
        public const float RestoreSeconds = 10f;

        private static readonly List<Notice> history = new List<Notice>();

        private static void Remember(Notice n)
        {
            history.RemoveAll(h => h.Text == n.Text && h.Kind == n.Kind);
            history.Insert(0, n);
            if (history.Count > MaxSlots) history.RemoveAt(history.Count - 1);
        }

        public static int RestoreLast(float seconds = RestoreSeconds)
        {
            list.Clear();
            foreach (var h in history)
            {
                var n = h;
                n.Born = Time.time;
                n.Until = Time.time + seconds;
                list.Add(n);
            }
            return list.Count;
        }

    }
}
// Last modified by raymond at 7:11 PM EST December 10th, 2026
