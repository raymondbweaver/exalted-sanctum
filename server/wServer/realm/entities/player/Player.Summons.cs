using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using wServer.networking;
using wServer.networking.svrPackets;

namespace wServer.realm.entities
{
    partial class Player
    {
        private const float BaseSummonPower = 9;
        internal float SummonPower { get { return BaseSummonPower + EnchantSummonPower; } }
        private const float UndeadCost = 3;
        private const int UndeadLifeMS = 5000;
        private const int CreepLifeMS = 10000;
        private const int MaxFree = 16;

        private readonly List<Creep> creeps = new List<Creep>();

        private void ActivateSummon(RealmTime time, ActivateEffect eff, Position target)
        {
            ProcEffect tag = eff.Proc;
            if ((eff.Effect == ActivateEffects.RaiseDead ? tag.UndeadId : tag.ObjectId) == null || !WearAllowed(tag)) return;
            Position? before = procAim;
            procAim = target;
            try
            {
                float angle = (float)Math.Atan2(target.Y - Y, target.X - X);
                switch (eff.Effect)
                {
                    case ActivateEffects.RaiseDead:
                        RaiseDead(tag, AimTile(target), eff.DamageBonus, eff.ScaleProjs);
                        break;
                    case ActivateEffects.ObjectToss:
                        Toss(tag, new Position { X = X, Y = Y }, angle, true);
                        break;
                    case ActivateEffects.SpawnCreep:
                        SpawnCreep(tag, true, eff.DamageBonus, eff.ScaleProjs);
                        break;
                }
            }
            finally { procAim = before; }
        }

        private void RaiseDead(ProcEffect eff, Position at, int bonus, int[] scaleProjs)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(eff.UndeadId, out type))
            {
                Missing("RaiseDead summon", eff.UndeadId);
                return;
            }
            for (int i = 0; i < Math.Max(1, eff.NumDead); i++)
            {
                var undead = new Creep(this, type, UndeadLifeMS, false, bonus, scaleProjs);
                Enlist(undead, at, UndeadCost);
            }
        }

        private void SpawnCreep(ProcEffect eff, bool ability, int bonus = 0, int[] scaleProjs = null)
        {
            ushort type;
            if (!Manager.GameData.IdToObjectType.TryGetValue(eff.ObjectId, out type))
            {
                Missing("SpawnCreep object", eff.ObjectId);
                return;
            }
            if (AseRecall(eff.ObjectId)) return;
            float x = X, y = Y;
            float most = eff.MaxSpawnDistance > 0 ? eff.MaxSpawnDistance : eff.Creep ? (eff.Distance > 0 ? eff.Distance : 15) : 0;
            if ((eff.TargetMouse || (ability && !eff.TargetMouseOff)) && procAim != null && most > 0)
            {
                float dx = procAim.Value.X - X, dy = procAim.Value.Y - Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);
                float reach = Math.Min(dist, most);
                if (dist > 0.01f) { x += dx / dist * reach; y += dy / dist * reach; }
            }
            int life = eff.LifetimeMS > 0 ? eff.LifetimeMS : eff.DurationMS > 0 ? eff.DurationMS : ExistTime(type);
            var creep = new Creep(this, type, life > 0 ? life : CreepLifeMS, Orbits(type), bonus, scaleProjs) { LifeGiven = life > 0 };
            Enlist(creep, new Position { X = x, Y = y }, eff.SummonCost);
            var world = Owner;
            world.Timers.Add(new WorldTimer(1, (w, t) =>
            {
                if (creep.Owner != world) return;
                BroadcastSync(new ShowEffectPacket
                {
                    EffectType = EffectType.Summon,
                    TargetId = creep.Id,
                    Color = new ARGB((uint)Id),
                    PosA = new Position { X = creep.X, Y = creep.Y }
                }, p => this.Dist(p) < 25);
            }));
        }

        private void Enlist(Creep creep, Position at, float cost)
        {
            creeps.RemoveAll(c => c.Owner == null);
            creep.Cost = cost;
            Func<Creep, bool> sameKind = c => (c.Cost > 0) == (cost > 0);
            while (creeps.Any(sameKind) && (cost > 0 ? creeps.Where(sameKind).Sum(c => c.Cost) + cost > SummonPower + 1e-3f : creeps.Count(sameKind) >= MaxFree))
            {
                var oldest = creeps.First(sameKind);
                creeps.Remove(oldest);
                if (oldest.Owner != null) oldest.Owner.LeaveWorld(oldest);
            }
            creep.Move(at.X, at.Y);
            Owner.EnterWorld(creep);
            creeps.Add(creep);
        }

        private const int AseDamage = 1000;
        private const float AseRadius = 5;
        private long aseRecalled = -1;

        private bool AseRecall(string objectId)
        {
            bool mark = objectId.StartsWith("Friendly Ase");
            if (!mark && objectId != "tD Cloak Burst Dummy") return false;
            if (!mark) return aseRecalled == Manager.Logic.globalTime.tickCount;
            var old = creeps.FirstOrDefault(c => c.Owner == Owner && c.ObjectDesc != null && c.ObjectDesc.ObjectId.StartsWith("Friendly Ase"));
            if (old == null) return false;
            aseRecalled = Manager.Logic.globalTime.tickCount;
            float x = old.X, y = old.Y;
            foreach (var c in creeps.Where(c => c.Owner == Owner && c.ObjectDesc != null
                && (c.ObjectDesc.ObjectId.StartsWith("Friendly Ase") || c.ObjectDesc.ObjectId == "tD Cloak Burst Dummy")).ToArray())
                Owner.LeaveWorld(c);
            Move(x, y);
            UpdateCount++;
            Owner.BroadcastPacket(new GotoPacket { ObjectId = Id, Position = new Position { X = X, Y = Y } }, null);
            var pkts = new List<Packet>
            {
                new ShowEffectPacket { EffectType = EffectType.AreaBlast, TargetId = Id, Color = new ARGB(0xff8fd3ff), PosA = new Position { X = AseRadius } }
            };
            var time = Manager.Logic.globalTime;
            this.AOE(AseRadius, false, e =>
            {
                if (e is Enemy && !e.HasConditionEffect(ConditionEffects.Invincible)) ((Enemy)e).Damage(this, time, AseDamage, false, false, null);
            });
            this.AOE(AseRadius, true, e =>
            {
                if (e is Player) e.ApplyConditionEffect(new ConditionEffect { Effect = ConditionEffectIndex.Armored, DurationMS = 5000 });
            });
            BroadcastSync(pkts, p => this.Dist(p) < 25);
            return true;
        }

        internal IEnumerable<Creep> Summons { get { return creeps.Where(c => c.Owner != null).ToArray(); } }

        internal void HealFromSummon(Player master, int amount)
        {
            var pkts = new List<Packet>();
            ActivateHealHp(this, master, amount, pkts);
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        internal void ManaFromSummon(Player master, int amount)
        {
            var pkts = new List<Packet>();
            ActivateHealMp(this, master, amount, pkts);
            BroadcastSync(pkts, p => this.Dist(p) < 25);
        }

        internal int SummonAttackDamage(int min, int max)
        {
            return (int)statsMgr.GetAttackDamage(min, max);
        }

        internal float TilesPerSecond { get { return statsMgr.GetSpeed(); } }

        internal void SteerCreep(int objectId, Position at)
        {
            var creep = creeps.FirstOrDefault(c => c.Id == objectId && c.Owner == Owner && c.FollowsMouse);
            if (creep != null) creep.Steer(at);
        }

        internal int SetSummonHealth(int hp)
        {
            int n = 0;
            foreach (var c in creeps.Where(c => c.Owner == Owner && c.MaxHealth > 0)) { c.Health = hp; n++; }
            return n;
        }

        private bool Orbits(ushort type)
        {
            XElement node;
            return Manager.GameData.ObjectTypeToElement.TryGetValue(type, out node) && node.Element("OrbitCreepMaster") != null;
        }

        private int ExistTime(ushort type)
        {
            XElement node;
            float exist;
            if (Manager.GameData.ObjectTypeToElement.TryGetValue(type, out node) && node.Element("ExistTime") != null
                && float.TryParse(node.Element("ExistTime").Value, NumberStyles.Float, CultureInfo.InvariantCulture, out exist) && exist > 0)
                return (int)(exist * 1000);
            return 0;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
