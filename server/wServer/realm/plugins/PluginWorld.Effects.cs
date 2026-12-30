using System.Collections.Generic;
using System.Linq;
using db;
using wServer.realm.entities;

namespace wServer.realm.plugins
{
    partial class PluginWorld
    {
        internal override int EffectRoom(float x, float y)
        {
            for (int i = 0; i < rooms.Count; i++) if (def.Areas[rooms[i].Def.Area].Contains(x, y)) return i + 1;
            return 0;
        }

        private void EndEffects(Room room) { PluginEffects.NewFight(rooms.IndexOf(room) + 1); }

        private void ShowEffect(PluginAction a, Player player)
        {
            EffectPlace at = new EffectPlace(), end = new EffectPlace();
            if (a.HasPlace && !Placed(a.On, a.At, player, ref at) || a.Effect.Kind.Ends && !Placed(a.EndOn, a.End, player, ref end)) return;
            int room = a.Gathering != null ? rooms.FindIndex(r => r.Name == a.Gathering) + 1 : a.HasPlace ? -1 : player != null ? EffectRoom(player.X, player.Y) : 0;
            IEnumerable<Player> to = a.Who == PluginWho.World ? null : Who(a, player);
            PluginEffects.Show(a.Effect, at, a.Effect.Kind.Ends ? end : (EffectPlace?)null, null, a.Subject, 0, room, to);
        }

        private bool Placed(string on, PluginSpot spot, Player player, ref EffectPlace place)
        {
            if (on == null) { place = EffectPlace.At(spot.X, spot.Y); return true; }
            Entity e = on == "player" ? (Entity)player : Enemies.Values.Where(o => !o.isDead && o.ObjectDesc != null && o.ObjectDesc.ObjectId == on).OrderBy(o => o.Id).FirstOrDefault();
            if (e == null || e.Owner != this) return false;
            place = EffectPlace.Of(e, true);
            return true;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
