using System;
using System.Collections.Generic;
using System.Linq;
using wServer.realm.terrain;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool OxygenRegen;
        private int groundMs;
        private long lastGroundDamage;
        private const int GroundPeriodMs = LogicTicker.ExaltTickMs;
        private const int SuffocationPerTick = 14;
        private double oxygen = 100;

        public const int SinkMax = 18;
        public int SinkLevel { get; private set; }

        private void HandleGround(RealmTime time)
        {
            groundMs += time.thisTickTimes;
            if (groundMs >= GroundPeriodMs)
            {
                groundMs = Math.Min(groundMs - GroundPeriodMs, GroundPeriodMs);
                WmapTile tile = Owner.Map[(int)X, (int)Y];
                TileDesc tileDesc = Manager.GameData.Tiles[tile.TileId];

                int sink = tileDesc.Sinking ? Math.Min(SinkMax, SinkLevel + 1) : 0;
                if (sink != SinkLevel) { SinkLevel = sink; UpdateCount++; }

                var water = Owner as worlds.IUnderwater;
                if (water != null && !exitAccepted)
                {
                    OxygenRegen = water.NearAir(X, Y);
                    double fill = water.BreathFillPerSecond * GroundPeriodMs / 1000;
                    double drain = water.BreathDrainPerSecond * GroundPeriodMs / 1000;
                    int before = OxygenBar;
                    if (OxygenRegen)
                        oxygen = Math.Min(100, oxygen + fill);
                    else if (oxygen > 0)
                        oxygen = Math.Max(0, oxygen - drain);
                    else if (!HasConditionEffect(ConditionEffects.Invincible))
                    {
                        HP -= SuffocationPerTick;
                        UpdateCount++;
                        if (HP <= 0)
                        {
                            Death("server.damage_suffocation");
                            if (Owner == null) return;
                        }
                    }
                    OxygenBar = (int) Math.Ceiling(oxygen);
                    if (OxygenBar != before) UpdateCount++;
                }
                var citadel = Owner as worlds.IceCitadel;
                if (citadel != null && !exitAccepted)
                {
                    StepBlizzard(citadel);
                    if (Owner == null) return;
                }
                Owner.TileEvent(this, tile);

                if (tileDesc.GroundEffects.Length > 0 && !Paused && !exitAccepted && !HasConditionEffect(ConditionEffects.Invisible))
                {
                    ObjectDesc over = tile.ObjType == 0 ? null : Manager.GameData.ObjectDescs[tile.ObjType];
                    if (over == null || !over.ProtectFromGroundEffects)
                        foreach (var eff in tileDesc.GroundEffects)
                            ApplyConditionEffect(new ConditionEffect { Effect = eff.Effect, DurationMS = eff.DurationMS });
                }
                if (tileDesc.GroundRemoves.Length > 0 && !Paused && !exitAccepted)
                    foreach (var c in tileDesc.GroundRemoves)
                        if (HasConditionEffect(ConditionEffect.Flag(c)))
                            ApplyConditionEffect(new ConditionEffect { Effect = c, DurationMS = 0 });

                if (tileDesc.Damaging && time.tickTimes - lastGroundDamage >= 500 &&
                    !Paused && !exitAccepted && !HasConditionEffect(ConditionEffects.Invincible))
                {
                    ObjectDesc objDesc = tile.ObjType == 0 ? null : Manager.GameData.ObjectDescs[tile.ObjType];
                    if (objDesc == null || !objDesc.ProtectFromGroundDamage)
                    {
                        lastGroundDamage = time.tickTimes;
                        int dmg = Random.Next(tileDesc.MinDamage, tileDesc.MaxDamage + 1);
                        dmg = (int)statsMgr.GetPlayerDamage(dmg, true);
                        HP -= dmg;
                        UpdateCount++;
                        if (HP <= 0) Death(tileDesc.ObjectId);
                    }
                }
            }
        }
    }
}
// Last modified by raymond at 7:34 PM EST December 15th, 2026
