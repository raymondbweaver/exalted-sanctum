using System;
using wServer.realm.entities;

namespace wServer.realm.worlds
{
    public partial class OryxSanctuary
    {
        public const float BenefactorSpeed = 1.5f;
        public const int BenefactorWalkMs = 800, BenefactorPortalMs = 2000;
        private bool benefactorCame;

        public static bool BenefactorSpots(string wing, out float bx, out float by, out float px, out float py)
        {
            bx = by = px = py = 0;
            switch (wing)
            {
                case "north": bx = 283.18f; by = 118.41f; px = 281.71f; py = 117.6f; return true;
                case "east": bx = 363.13f; by = 343.31f; px = 361.68f; py = 344.03f; return true;
                case "south": bx = 417.51f; by = 582.69f; px = 416.97f; py = 581.13f; return true;
                default: return false;
            }
        }

        private void BenefactorLeaves()
        {
            float bx, by, px, py;
            if (!BenefactorSpots(Wing, out bx, out by, out px, out py)) return;
            var types = Manager.GameData.IdToObjectType;
            if (!types.ContainsKey("O3 Benefactor") || !types.ContainsKey("O3 Benefactor Portal")) return;
            var portal = Entity.Resolve(Manager, types["O3 Benefactor Portal"]);
            portal.Move(px, py);
            EnterWorld(portal);
            var walker = Entity.Resolve(Manager, types["O3 Benefactor"]);
            walker.Move(bx, by);
            EnterWorld(walker);
            float dist = (float)Math.Sqrt((px - bx) * (px - bx) + (py - by) * (py - by));
            float dx = (px - bx) / dist, dy = (py - by) / dist;
            int walked = 0, open = 0;
            bool styled = false;
            Action<World, RealmTime> step = null;
            step = (w, t) =>
            {
                if (w.Players == null) return;
                if (!styled) { styled = true; portal.SetPresentationStyle("SetAlt1", t); }
                walked += t.thisTickTimes;
                open += t.thisTickTimes;
                if (walker.Owner == w)
                {
                    if (walked >= BenefactorWalkMs) LeaveWorld(walker);
                    else
                    {
                        float d = Math.Min(BenefactorSpeed * walked / 1000f, dist);
                        walker.Move(bx + dx * d, by + dy * d);
                        walker.UpdateCount++;
                    }
                }
                if (portal.Owner != w) return;
                if (open >= BenefactorPortalMs) { LeaveWorld(portal); return; }
                if (open >= 1200) portal.SetPresentationStyle("SetAlt" + Math.Min(5, 2 + (open - 1200) / 200), t);
                w.Timers.Add(new WorldTimer(1, step));
            };
            Timers.Add(new WorldTimer(1, step));
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
