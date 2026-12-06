using System.Collections.Generic;

namespace wServer.logic.behaviors
{
    internal static class OryxmaniaForms
    {
        private static readonly Dictionary<ushort, State> Forms = new Dictionary<ushort, State>();

        internal static void Add(ushort type, State root)
        {
            Forms[type] = root;
        }

        internal static State For(ushort type)
        {
            State root;
            return Forms.TryGetValue(type, out root) ? root : null;
        }

        internal static int Count
        {
            get { return Forms.Count; }
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
