using System;
using wServer.realm;
using wServer.realm.entities;
using wServer.realm.terrain;

namespace wServer.logic.behaviors
{
    internal class Reproduce : Behavior
    {

        private readonly ushort? children;
        private readonly int densityMax;
        private readonly double densityRadius;
        private readonly double spawnRadius;
        private Cooldown coolDown;

        public Reproduce(string children = null, double densityRadius = 10, int densityMax = 5,
            Cooldown coolDown = new Cooldown(), double spawnRadius = -1)
        {
            this.children = children == null ? null : (ushort?) BehaviorDb.InitGameData.IdToObjectType[children];
            this.densityRadius = densityRadius;
            this.densityMax = densityMax;
            this.coolDown = coolDown.Normalize(60000);
            this.spawnRadius = spawnRadius.CompareTo(-1.0) == 0 ? densityRadius : spawnRadius;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            int cool;
            if (state == null) cool = Cooldown.OnEntry(coolDown.Next(Random), time);
            else cool = (int) state;

            if (Cooldown.Elapse(ref cool, time))
            {
                int count = host.CountEntity(densityRadius, children ?? host.ObjectType);
                if (count < densityMax)
                {
                    Entity entity = Entity.Resolve(host.Manager, children ?? host.ObjectType);

                    var parent = host as Enemy;
                    WmapTerrain home = parent != null && parent.Terrain != WmapTerrain.None
                        ? parent.Terrain : host.Owner.Map[(int) host.X, (int) host.Y].Terrain;
                    double targetX = host.X;
                    double targetY = host.Y;
                    for (int i = 0; i < 10; i++)
                    {
                        double angle = Random.NextDouble()*2*Math.PI;
                        double tx = host.X + spawnRadius*0.5*Math.Cos(angle);
                        double ty = host.Y + spawnRadius*0.5*Math.Sin(angle);
                        if (tx < 0 || ty < 0 || tx >= host.Owner.Map.Width || ty >= host.Owner.Map.Height) continue;
                        if (!host.Owner.IsPassable((int) tx, (int) ty) || host.Owner.Map[(int) tx, (int) ty].Terrain != home) continue;
                        targetX = tx;
                        targetY = ty;
                        break;
                    }

                    entity.Move((float) targetX, (float) targetY);
                    (entity as Enemy).Terrain = (host as Enemy).Terrain;
                    host.Owner.EnterWorld(entity);
                }
                cool = Cooldown.Rearm(cool, coolDown.Next(Random), time);
            }

            state = cool;
        }
    }
}
// Last modified by raymond at 9:22 AM EST December 13th, 2026
