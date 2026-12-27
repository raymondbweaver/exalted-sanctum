using System;
using System.Collections.Generic;
using System.Linq;
using wServer.networking.svrPackets;
using wServer.realm;
using wServer.realm.entities;
using db;

namespace wServer.logic.behaviors
{
    internal sealed class BossScript
    {
        internal sealed class Routine
        {
            public IEnumerator<int> Steps;
            public int Wait;
            public bool Done;
        }

        public readonly Enemy Host;
        public RealmTime Time;
        private readonly List<Routine> routines = new List<Routine>();

        public BossScript(Enemy host) { Host = host; }

        public World World { get { return Host.Owner; } }
        public double Hp { get { return Host.HP / (double) Host.MaxHP; } }
        public Random Random { get { return Behavior.Random; } }

        public Routine Run(IEnumerable<int> steps)
        {
            var r = new Routine { Steps = steps.GetEnumerator() };
            routines.Add(r);
            return r;
        }

        public void Stop(Routine r)
        {
            if (r != null) r.Done = true;
        }

        public void Tick(RealmTime time)
        {
            Time = time;
            foreach (var r in routines.ToArray())
            {
                if (r.Done) continue;
                r.Wait -= time.thisTickTimes;
                while (!r.Done && r.Wait <= 0 && Host.Owner != null)
                {
                    if (!r.Steps.MoveNext()) { r.Done = true; break; }
                    r.Wait += r.Steps.Current;
                    if (r.Steps.Current == 0 && r.Wait <= 0) r.Wait = 1;
                }
            }
            routines.RemoveAll(r => r.Done);
        }

        public void Shot(int id, double angle, int count = 1, double gap = 0) { ShotFrom(Host, id, Host.X, Host.Y, angle, count, gap); }

        public void ShotFrom(Entity shooter, int id, double x, double y, double angle, int count = 1, double gap = 0)
        {
            if (shooter?.Owner == null || shooter.HasConditionEffect(ConditionEffects.Stunned)) return;
            LibraryShots.Fire(shooter, id, x, y, angle, Time, count, gap);
        }

        public void Ring(int id, int count, double first = 0) { Shot(id, first + 180.0 - 180.0 / count, count, 360.0 / count); }

        public Player Nearest(double range = 60)
        {
            return World?.Players.Values.Where(p => p.IsValid() && Host.Dist(p) <= range)
                .OrderBy(p => Host.Dist(p)).FirstOrDefault();
        }

        public double AngleTo(double x, double y) { return Math.Atan2(y - Host.Y, x - Host.X) * 180 / Math.PI; }

        public IEnumerable<int> MoveTo(double x, double y, double speed)
        {
            while (!ShaitanFight.MoveTo(Host, (float) x, (float) y, speed, Time.thisTickTimes)) yield return 0;
        }

        public void Say(string text)
        {
            World?.BroadcastPacket(new TextPacket
            {
                Name = "#" + (Host.ObjectDesc.DisplayId ?? Host.ObjectDesc.ObjectId), ObjectId = Host.Id, Stars = -1, BubbleTime = 5,
                Recipient = "", Text = text, CleanText = ""
            }, null);
        }

        public void Tint(int percent, uint rgb, float seconds)
        {
            World?.BroadcastPacket(new ShowEffectPacket
            {
                EffectType = EffectType.Overlay, Color = new ARGB(percent <= 0 ? 0 : ((uint) percent << 24) | rgb), Duration = seconds
            }, null);
        }

        public void Cond(ConditionEffectIndex effect, bool on) { Host.ForceConditionEffect(effect, on); }

        public void Order(string name, string state)
        {
            if (World == null) return;
            var type = Host.Manager.GameData.IdToObjectType[name];
            var target = Host.Manager.Behaviors.Definitions[type].Item1.Find(state);
            foreach (var e in World.Enemies.Values.Where(e => e.ObjectType == type && !e.CurrentState.Is(target)).ToList())
            {
                e.ExitState(Time);
                e.SwitchTo(target);
            }
        }

        public int ClearDecoys(double range)
        {
            if (World == null) return 0;
            var near = World.StaticObjects.Values.Where(o => (o is Decoy || (o as Creep)?.Decoy == true) && Host.Dist(o) <= range).ToList();
            foreach (var d in near) World.LeaveWorld(d);
            return near.Count;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
