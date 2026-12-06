using System.Collections.Generic;
using wServer.logic.behaviors;
using wServer.logic.loot;

namespace wServer.logic
{
    partial class BehaviorDb
    {
        static partial void OryxmaniaThessalForms();
        static partial void OryxmaniaPuppetForms();
        static partial void OryxmaniaO3Forms();

        private _ OryxmaniaArena = () =>
        {
            OryxmaniaThessalForms();
            OryxmaniaPuppetForms();
            OryxmaniaO3Forms();
            log.InfoFormat("{0} Oryxmania arena forms", OryxmaniaForms.Count);
            return Behav();
        };

        private static void ArenaForm(string objType, State rootState, params ILootDef[] defs)
        {
            var d = new Dictionary<string, State>();
            rootState.Resolve(d);
            rootState.ResolveChildren(d);
            if (defs.Length > 0)
            {
                var loot = new Loot(defs);
                var dat = InitGameData;
                List<KeyValuePair<string, double>> eggs;
                if (dat.PetEggDrops.TryGetValue(objType, out eggs))
                    foreach (var r in eggs) loot.Add(new PetEggLoot(r.Key, r.Value, dat.PetEggThreshold));
                rootState.Death += (sender, e) => loot.Handle((wServer.realm.entities.Enemy) e.Host, e.Time);
            }
            OryxmaniaForms.Add(InitGameData.IdToObjectType[objType], rootState);
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
