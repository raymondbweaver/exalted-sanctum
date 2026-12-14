using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using log4net;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal interface IShootsProjectiles
    {
        IEnumerable<int> ProjectileIds { get; }
    }

    internal static class DazedVolley
    {
        public static int Shots(Entity host, int count)
        {
            return host.HasConditionEffect(ConditionEffects.Dazed) ? (count + 1) / 2 : count;
        }

        public static int Cut(Entity host, int count, double gap, bool turning, ref double first)
        {
            int left = Shots(host, count);
            if (left < count) first += gap*(turning ? count/2 - left + 1 : (count - left)/2.0);
            return left;
        }

        public static void Send(Entity host, ProjectileDesc desc, int dmg, RealmTime time, Position pos, double first, double gap, int count,
            bool turning = false)
        {
            if (host.Owner == null) return;
            int shots = Cut(host, count, gap, turning, ref first);
            byte prjId = 0;
            for (int i = 0; i < shots; i++)
            {
                Projectile prj = host.CreateProjectile(desc, host.ObjectType, dmg, time.tickTimes, pos, (float)(first + gap*i));
                host.Owner.EnterWorld(prj);
                if (i == 0) prjId = prj.ProjectileId;
            }
            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = prjId, OwnerId = host.Id, Position = pos, Angle = (float)first, Damage = (short)dmg,
                BulletType = (byte)desc.BulletType, AngleIncrement = (float)gap, NumShots = (byte)shots,
            }, null);
        }
    }

    internal class Shoot : CycleBehavior, IShootsProjectiles
    {

        private readonly double angleOffset;
        private readonly int coolDownOffset;
        private readonly int count;
        private readonly double? fixedAngle;
        private readonly double predictive;
        private readonly int projectileIndex;
        private readonly double radius;
        private readonly int leadMs;
        private readonly double shootAngle;
        private Cooldown coolDown;
        private double? defaultAngle;

        public Shoot(double radius, int count = 1, double? shootAngle = null,
            int projectileIndex = 0, double? fixedAngle = null,
            double angleOffset = 0, double? defaultAngle = null,
            double predictive = 0, int coolDownOffset = 0,
            Cooldown coolDown = new Cooldown(), int leadMs = 0)
        {
            this.radius = radius;
            this.leadMs = leadMs;
            this.count = count;
            this.shootAngle = count == 1 ? 0 : (shootAngle ?? 360.0/count)*Math.PI/180;
            this.fixedAngle = fixedAngle*Math.PI/180;
            this.angleOffset = angleOffset*Math.PI/180;
            this.defaultAngle = defaultAngle*Math.PI/180;
            this.projectileIndex = projectileIndex;
            this.predictive = predictive;
            this.coolDownOffset = coolDownOffset;
            this.coolDown = coolDown.Normalize();
        }

        public IEnumerable<int> ProjectileIds { get { yield return projectileIndex; } }

        protected virtual void Fired(Entity host, Entity player) { }

        protected virtual Position AimAt(Entity host, Entity player) => new Position { X = player.X, Y = player.Y };

        internal bool Free { get { return !grouped && coolDownOffset == 0 && fixedAngle == null && defaultAngle == null; } }
        private bool grouped;
        internal void JoinGroup() { grouped = true; }
        internal int CoolDownMs { get { return coolDown.CoolDown; } }
        internal int CoolDownOffset { get { return coolDownOffset; } }

        private class ShootState
        {
            public int Cool;
            public bool Armed;
        }

        private static readonly object ReactionKey = new object();

        private class Reaction
        {
            public bool Engaged;
            public long ReadyTick, LookTick;
        }

        private static Reaction ReactionOf(Entity host)
        {
            object r;
            if (!host.StateStorage.TryGetValue(ReactionKey, out r))
                host.StateStorage[ReactionKey] = r = new Reaction();
            return (Reaction) r;
        }

        private sealed class Phase { public int Ms; public long Tick; }
        private static readonly object PhaseKey = new object();

        private static int PhaseMs(Entity host, RealmTime time)
        {
            string id = host.ObjectDesc?.ObjectId;
            if (id == null || !NestFire.PhasedIds.Contains(id)) return 0;
            object p;
            if (!host.StateStorage.TryGetValue(PhaseKey, out p))
                host.StateStorage[PhaseKey] = p = new Phase { Ms = Random.Next(0, 3) * LogicTicker.ExaltTickMs, Tick = time.tickCount };
            var ph = (Phase) p;
            return ph.Tick == time.tickCount ? ph.Ms : 0;
        }

        protected override void OnStateEntry(Entity host, RealmTime time, ref object state)
        {
            state = new ShootState {Cool = coolDownOffset + time.thisTickTimes + PhaseMs(host, time)};
        }

        private static double Predict(Entity host, Entity target, ProjectileDesc desc)
        {
            Position? history = target.TryGetHistory(100);
            if (history == null)
                return 0;

            double originalAngle = Math.Atan2(history.Value.Y - host.Y, history.Value.X - host.X);
            double newAngle = Math.Atan2(target.Y - host.Y, target.X - host.X);

            float bulletSpeed = desc.Speed/100f;
            double dist = target.Dist(host);
            double angularVelo = (newAngle - originalAngle)/(100/1000f);
            return angularVelo*bulletSpeed;
        }

        protected override void TickCore(Entity host, RealmTime time, ref object state)
        {
            var ss = state as ShootState;
            if (ss == null)
                return;
            int cool = ss.Cool;
            Status = CycleStatus.NotStarted;
            if (cool > 0)
            {
                cool -= time.thisTickTimes;
                ss.Cool = cool;
                Status = CycleStatus.InProgress;
            }

            if (cool <= 0)
            {
                if (host.HasConditionEffect(ConditionEffects.Stunned)) return;

                Entity player = host.GetNearestEntity(radius, null);
                if (Free)
                {
                    LogicTicker logic = host.Manager.Logic;
                    Reaction r = ReactionOf(host);
                    if (player == null)
                    {
                        ss.Armed = false;
                        r.Engaged = false;
                        if (r.LookTick <= time.tickCount)
                            r.LookTick = time.tickCount + logic.TicksFor(LogicTicker.ExaltTickMs) * (1 + Random.Next(0, 2));
                        ss.Cool = (int) (r.LookTick - time.tickCount) * logic.MsPT;
                        return;
                    }
                    if (!ss.Armed)
                    {
                        ss.Armed = true;
                        if (!r.Engaged)
                        {
                            r.Engaged = true;
                            r.ReadyTick = time.tickCount + Random.Next(0, Math.Min(coolDown.CoolDown, 700) / LogicTicker.ExaltTickMs + 1) * logic.TicksFor(LogicTicker.ExaltTickMs);
                        }
                        ss.Cool = (int) Math.Max(logic.TicksFor(LogicTicker.ExaltTickMs), r.ReadyTick - time.tickCount) * logic.MsPT;
                        return;
                    }
                }
                ProjectileDesc desc = host.ObjectDesc.ProjectileById(projectileIndex);
                if (desc != null && (player != null || defaultAngle != null || fixedAngle != null))
                {
                    if (ShotStart.Deferred(host, desc, count, shootAngle)) FireAfterMove(host, time, desc, player);
                    else Emit(host, time, desc, player, host.ShotOrigin);
                    Fired(host, player);
                }
                int next = coolDown.Next(Random);
                cool = next + Math.Max(cool, -time.thisTickTimes);
                Status = CycleStatus.Completed;
            }

            ss.Cool = cool;
        }

        private void FireAfterMove(Entity host, RealmTime time, ProjectileDesc desc, Entity player)
        {
            ShotStart.Fire(host, desc, count, shootAngle, prjPos => Emit(host, time, desc, player, prjPos));
        }

        private double AimAngle(Entity host, Entity player, Position prjPos)
        {
            Position aim = AimAt(host, player);
            double x = aim.X, y = aim.Y;
            Position? was = leadMs > 0 ? player.TryGetHistory(LogicTicker.ExaltTickMs) : null;
            if (was != null)
            {
                double k = leadMs / (double) LogicTicker.ExaltTickMs;
                x += (player.X - was.Value.X) * k;
                y += (player.Y - was.Value.Y) * k;
            }
            return Math.Atan2(y - prjPos.Y, x - prjPos.X);
        }

        private void Emit(Entity host, RealmTime time, ProjectileDesc desc, Entity player, Position prjPos)
        {
            double a = fixedAngle ?? (player == null ? defaultAngle.Value : AimAngle(host, player, prjPos));
            a += angleOffset;
            if (predictive != 0 && player != null)
                a += Predict(host, player, desc)*predictive;

            int dmg;
            if (host is Character)
                dmg = (host as Character).Random.Next(desc.MinDamage, desc.MaxDamage);
            else
                dmg = Random.Next(desc.MinDamage, desc.MaxDamage);
            dmg = Enemy.ScaleShot(host, dmg);

            double startAngle = a - shootAngle*(count - 1)/2;
            int shots = DazedVolley.Cut(host, count, shootAngle, false, ref startAngle);
            byte prjId = 0;
            for (int i = 0; i < shots; i++)
            {
                Projectile prj = host.CreateProjectile(
                    desc, host.ObjectType, dmg, time.tickTimes,
                    prjPos, (float) (startAngle + shootAngle*i));
                host.Owner.EnterWorld(prj);
                if (i == 0)
                    prjId = prj.ProjectileId;
            }

            host.Owner.BroadcastPacket(new MultiShootPacket
            {
                BulletId = prjId,
                OwnerId = host.Id,
                Position = prjPos,
                Angle = (float) startAngle,
                Damage = (short) dmg,
                BulletType = (byte) (desc.BulletType),
                AngleIncrement = (float) shootAngle,
                NumShots = (byte) shots,
            }, null);
        }
    }

    internal static class ShotCheck
    {
        private static readonly ILog log = LogManager.GetLogger(typeof (ShotCheck));

        internal static readonly List<string> Missing = new List<string>();

        public static void Run(BehaviorDb db)
        {
            int missing = 0;
            Missing.Clear();
            foreach (var def in db.Definitions)
            {
                ObjectDesc desc;
                if (!db.Manager.GameData.ObjectDescs.TryGetValue(def.Key, out desc)) continue;
                foreach (IShootsProjectiles b in Shooters(def.Value.Item1))
                    foreach (int id in b.ProjectileIds)
                    {
                        if (desc.ProjectileById(id) != null) continue;
                        log.WarnFormat("Shot check: {0} ({1}) fires projectile id {2}, which it does not have", desc.ObjectId, b.GetType().Name, id);
                        Missing.Add(desc.ObjectId + " (" + b.GetType().Name + ") " + id);
                        missing++;
                    }
            }
            log.InfoFormat("Shot check: {0} shoot behaviours name a projectile id their enemy lacks", missing);

            int grouped = 0;
            foreach (var def in db.Definitions)
                foreach (State s in States(def.Value.Item1))
                {
                    var shoots = s.Behaviors.OfType<Shoot>().ToList();
                    foreach (Shoot free in shoots.Where(x => x.Free && shoots.Any(y => y.CoolDownOffset > 0 && y.CoolDownMs == x.CoolDownMs)).ToList())
                    {
                        free.JoinGroup();
                        grouped++;
                    }
                }
            log.InfoFormat("Shot check: {0} Shoots with no offset join the offset ones of their cooldown in their state", grouped);

            int clashes = 0;
            foreach (var def in db.Definitions)
                foreach (var g in States(def.Value.Item1).Where(x => !string.IsNullOrEmpty(x.Name)).GroupBy(x => x.Name).Where(x => x.Count() > 1))
                {
                    ObjectDesc d;
                    string who = db.Manager.GameData.ObjectDescs.TryGetValue(def.Key, out d) ? d.ObjectId : def.Key.ToString();
                    log.WarnFormat("State check: {0} has {1} states named \"{2}\"; a transition to the name goes to the last", who, g.Count(), g.Key);
                    clashes++;
                }
            if (clashes > 0) log.WarnFormat("State check: {0} state names used twice in one enemy", clashes);
            else log.Info("State check: no state name used twice in one enemy");
        }

        private static IEnumerable<State> States(State root)
        {
            yield return root;
            foreach (State s in root.States)
                foreach (State d in States(s))
                    yield return d;
        }

        private static IEnumerable<IShootsProjectiles> Shooters(State root)
        {
            var seen = new HashSet<object>();
            var todo = new Stack<object>();
            todo.Push(root);
            while (todo.Count > 0)
            {
                object o = todo.Pop();
                if (o == null || !seen.Add(o)) continue;
                var shooter = o as IShootsProjectiles;
                if (shooter != null) yield return shooter;
                var state = o as State;
                if (state != null)
                {
                    foreach (var s in state.States) todo.Push(s);
                    foreach (var b in state.Behaviors) todo.Push(b);
                    continue;
                }
                if (!(o is Behavior)) continue;
                for (Type t = o.GetType(); t != null && t != typeof (object); t = t.BaseType)
                    foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        object v = f.GetValue(o);
                        if (v is Behavior || v is State) todo.Push(v);
                        else if (v is IEnumerable && !(v is string))
                            foreach (object e in (IEnumerable) v)
                                if (e is Behavior || e is State) todo.Push(e);
                    }
            }
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
