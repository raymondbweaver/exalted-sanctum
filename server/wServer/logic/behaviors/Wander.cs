using System.Runtime.CompilerServices;
using Mono.Game;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;
using db;

namespace wServer.logic.behaviors
{
    internal class Wander : CycleBehavior
    {

        public const int Leash = 10;
        public const float Crowd = 0.3f;
        private sealed class Step { public long Tick = -1, PickedAt = -1000000; public int Sx, Sy; public float FromX, FromY; }
        private static readonly object StepKey = new object();
        private readonly float speed;
        private readonly bool stayDry;
        private readonly bool stayWet;

        public Wander(double speed, bool stayDry = false, bool stayWet = false)
        {
            this.speed = (float) speed;
            this.stayDry = stayDry;
            this.stayWet = stayWet;
        }

        private static bool IsWater(Entity host, float x, float y)
        {
            if (x < 0 || y < 0 || x >= host.Owner.Map.Width || y >= host.Owner.Map.Height) return false;
            TileDesc tile;
            return host.Manager.GameData.Tiles.TryGetValue(host.Owner.Map[(int) x, (int) y].TileId, out tile) && tile.Sink;
        }

        private static int Toward(float axis, float length)
        {
            return axis > 0.383f*length ? 1 : axis < -0.383f*length ? -1 : 0;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            Status = CycleStatus.NotStarted;

            if (host.HasConditionEffect(ConditionEffects.Paralyzed)) return;

            Status = CycleStatus.Completed;
            object held;
            var last = host.StateStorage.TryGetValue(StepKey, out held) ? (Step) held : null;
            if (last == null) host.StateStorage[StepKey] = last = new Step();
            if (last.Tick == time.tickCount) return;
            last.Tick = time.tickCount;
            if (time.tickTimes - last.PickedAt < LogicTicker.ExaltTickMs)
            {
                Take(host, time, last);
                return;
            }
            last.PickedAt = time.tickTimes;
            last.FromX = host.X; last.FromY = host.Y;

            int sx = Random.Next(-1, 2), sy = Random.Next(-1, 2);
            var enemy = host as Enemy;
            if (enemy != null && enemy.Terrain != WmapTerrain.None)
            {
                var centre = enemy.LeashCentre;
                float hx = centre.X - host.X, hy = centre.Y - host.Y;
                float home = (float) System.Math.Sqrt(hx*hx + hy*hy);
                if (home > Leash)
                {
                    sx = Toward(hx, home);
                    sy = Toward(hy, home);
                }
            }
            last.Sx = sx; last.Sy = sy;
            Take(host, time, last);
        }

        private void Take(Entity host, RealmTime time, Step pick)
        {
            int sx = pick.Sx, sy = pick.Sy;
            if (sx == 0 && sy == 0) return;

            float dist = host.GetSpeed(speed)*(time.thisTickTimes/1000f);
            float x = host.X + sx*dist, y = host.Y + sy*dist;
            if ((stayDry && IsWater(host, x, y)) || (stayWet && !IsWater(host, x, y)))
                return;
            float full = host.GetSpeed(speed)*(LogicTicker.ExaltTickMs/1000f);
            var enemies = host.Owner.EnemiesCollision;
            if (enemies != null && enemies.AnyWithin(pick.FromX + sx*full, pick.FromY + sy*full, Crowd, host))
                return;
            host.ValidateAndMove(x, y);
            host.UpdateCount++;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
