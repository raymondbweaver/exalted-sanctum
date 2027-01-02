using System;
using System.Collections.Generic;
using log4net;
using wServer.networking.svrPackets;
using db;

namespace wServer.realm.entities
{
    partial class Player
    {
        private static readonly ILog procLog = LogManager.GetLogger("HitProcs");
        private static readonly HashSet<string> procMissing = new HashSet<string>();
        private int procDamage = int.MaxValue;
        private Position? procAim;
        private int transformSkin = -1;
        private long transformUntil;

        private void RunHitProcs(int damage, Entity attacker)
        {
            var time = Manager.Logic.globalTime;
            var from = attacker != null && attacker != this ? attacker : null;
            float angle = from != null && from.Owner != null ? (float)Math.Atan2(from.Y - Y, from.X - X) : 0f;
            procDamage = damage;
            try { RunProcs(time, "OnPlayerHitActivate", new Position { X = X, Y = Y }, angle, from); }
            finally { procDamage = int.MaxValue; }
        }

        private void RunAbilityProcs(RealmTime time, Position target)
        {
            procAim = target;
            try { RunProcs(time, "OnPlayerAbilityActivate", new Position { X = X, Y = Y }, (float)Math.Atan2(target.Y - Y, target.X - X), null); }
            finally { procAim = null; }
        }

        private void RunHitProc(ProcEffect eff, Entity attacker)
        {
            switch (eff.Name)
            {
                case "GenericActivate":
                    ProcGeneric(eff, attacker);
                    break;
                case "Decoy":
                    if (eff.Creep) SpawnCreep(eff, false, ProcSummonBonus(eff), eff.ScaleProjs);
                    else SpawnDecoy(eff.ObjectId, eff.DurationMS, eff.DecoySpeed, null, 0, eff.Distance, eff.AngleOffset);
                    break;
                case "SpawnCreep":
                    SpawnCreep(eff, false, ProcSummonBonus(eff), eff.ScaleProjs);
                    break;
                case "SelfTransform":
                    ProcTransform(eff);
                    break;
            }
        }

        private int ProcSummonBonus(ProcEffect eff)
        {
            if (eff.ScalingStat < 0 || eff.ScalingDamage <= 0) return 0;
            float over = Math.Max(0, ProcStatValue(eff.ScalingStat) - eff.ScalingMin);
            return (int)Math.Floor(over * eff.ScalingDamage + 1e-4f);
        }

        private void ProcGeneric(ProcEffect eff, Entity attacker)
        {
            if (eff.Condition == null) return;
            var cond = new ConditionEffect { Effect = eff.Condition.Value, DurationMS = eff.DurationMS };
            Entity center = this;
            if (eff.Center == "enemy")
                center = attacker is Enemy ? attacker : this.GetNearestEntity(Math.Max(eff.Range, 1), false, e => e is Enemy);
            if (center == null || center.Owner == null) return;
            if (eff.Target == "enemy")
                center.AOE(eff.Range, false, e =>
                {
                    if (e is Enemy && !e.HasConditionEffect(ConditionEffects.Invincible)) e.ApplyConditionEffect(cond);
                });
            else if (eff.Range < 1)
                ApplyConditionEffect(cond);
            else
                center.AOE(eff.Range, true, e =>
                {
                    var plr = e as Player;
                    if (plr == null) return;
                    plr.ApplyConditionEffect(cond);
                });
            if (eff.Range >= 1)
                BroadcastSync(new ShowEffectPacket
                {
                    EffectType = EffectType.AreaBlast,
                    TargetId = center.Id,
                    Color = new ARGB(eff.Target == "enemy" ? 0xffffa500 : 0xffffffff),
                    PosA = new Position { X = eff.Range }
                }, p => this.Dist(p) < 25);
        }

        private void ProcTransform(ProcEffect eff)
        {
            TransformInto(eff.Skin, eff.DurationMS);
        }

        private int ShownSkin
        {
            get { return transformSkin >= 0 ? transformSkin : setLook != null ? setLook.Skin : Skin; }
        }

        private static void Missing(string what, string name)
        {
            lock (procMissing)
                if (procMissing.Add(what + " " + name))
                    procLog.WarnFormat("{0} \"{1}\" is not in the game data; the effect does nothing", what, name);
        }
    }
}
// Last modified by raymond at 11:20 PM EST January 1st, 2027
