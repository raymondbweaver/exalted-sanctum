using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.logic.transitions
{
    internal class ChatTransition : Transition
    {
        public static readonly object SpeakerKey = new object();

        private static readonly ConcurrentDictionary<(Entity Host, ChatTransition T), byte> listeners = new ConcurrentDictionary<(Entity, ChatTransition), byte>();

        private readonly double dist;
        private readonly Regex words;

        public ChatTransition(double dist, string targetState, params string[] words)
            : base(targetState)
        {
            this.dist = dist;
            this.words = new Regex(@"\b(" + string.Join("|", Array.ConvertAll(words, Regex.Escape)) + @")\b", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1));
        }

        public static void Hear(Player speaker, string text)
        {
            foreach (var kv in listeners)
            {
                var host = kv.Key.Host;
                if (host.Owner == null) { byte gone; listeners.TryRemove(kv.Key, out gone); continue; }
                var t = kv.Key.T;
                if (host.Owner != speaker.Owner || host.CurrentState == null || !Listening(host.CurrentState, t)) continue;
                if (host.Dist(speaker) > t.dist || !t.words.IsMatch(text)) continue;
                host.StateStorage[t] = speaker;
            }
        }

        private static bool Listening(State s, ChatTransition t)
        {
            for (; s != null; s = s.Parent)
                if (s.Transitions.Contains(t)) return true;
            return false;
        }

        protected override bool TickCore(Entity host, RealmTime time, ref object state)
        {
            listeners[(host, this)] = 0;
            var speaker = state as Player;
            if (speaker == null) return false;
            state = null;
            if (speaker.Owner != host.Owner) return false;
            host.StateStorage[SpeakerKey] = speaker;
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
