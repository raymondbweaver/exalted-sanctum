using System;
using System.Collections.Generic;
using db;
using ExaltedSanctum.Protocol;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Pet : Entity
    {
        private static Random rand => wServer.logic.Behavior.Random;

        private const float SetOff = 2.5f, Rest = 0.8f, SharePerTick = 0.481f, RunDistance = 16.5f, FarJump = 35f;
        private const int LostNearMs = 2000, LostFarMs = 4600;
        private const float WanderSpeed = 1.5f, WanderRange = 3f;

        public PetRecord Record { get; private set; }
        public Player Following { get; private set; }

        private float homeX, homeY, goalX, goalY;
        private int restMs;
        private bool running;
        private int lostMs;

        public Pet(RealmManager manager, PetRecord record, Player following)
            : base(manager, (ushort)record.Type)
        {
            Record = record;
            Following = following;
            Name = record.Name;
            int size;
            var e = manager.GameData.ObjectTypeToElement[(ushort)record.Type].Element("Size");
            Size = e != null && int.TryParse(e.Value, out size) ? size : 100;
        }

        public void SetHome(float x, float y)
        {
            homeX = goalX = x;
            homeY = goalY = y;
            restMs = rand.Next(1000, 4000);
        }

        public void SetSkin(int skin)
        {
            Record.Skin = skin;
            UpdateCount++;
        }

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            base.ExportStats(stats);
            stats.Remove(StatsType.Name);
            stats[StatsType.PetSkin] = StatBox.Int(Record.Skin);
            stats[StatsType.InvData9] = Record.Name;
            stats[StatsType.PetAbilityPoints1] = StatBox.Int(Record.Points[0]);
            stats[StatsType.PetAbilityPoints2] = StatBox.Int(Record.Points[1]);
            stats[StatsType.PetAbilityPoints3] = StatBox.Int(Record.Points[2]);
            stats[StatsType.PetAbilityLevel1] = StatBox.Int(Record.Levels[0]);
            stats[StatsType.PetAbilityLevel2] = StatBox.Int(Record.Levels[1]);
            stats[StatsType.PetAbilityLevel3] = StatBox.Int(Record.Levels[2]);
            stats[StatsType.PetAbilityType1] = StatBox.Int(Record.Abilities[0]);
            stats[StatsType.PetAbilityType2] = StatBox.Int(Record.Abilities[1]);
            stats[StatsType.PetAbilityType3] = StatBox.Int(Record.Abilities[2]);
            stats[StatsType.PetOwner] = StatBox.Int(Following != null ? Following.Id : -1);
            stats[StatsType.PetInstanceId] = StatBox.Int(Record.Id);
            stats[StatsType.PetRarity] = StatBox.Int(Record.Rarity);
            stats[StatsType.PetInvSlots] = StatBox.Int(Record.InvSlots);
            if (Record.InvSlots > 0)
                for (int i = 0; i < Record.Items.Length; i++) stats[(StatsType)((int)StatsType.Inventory0 + i)] = Record.Items[i];
            stats[StatsType.PetMaxLevel] = StatBox.Int(Record.MaxLevel);
            stats[StatsType.ArcaneStyle] = StatBox.Int(Record.Style);
        }

        public override void Tick(RealmTime time)
        {
            float dt = time.thisTickTimes / 1000f;
            if (Following != null)
            {
                bool moved = Charge(time.thisTickTimes) || Follow(dt);
                TickAbilities(time, moved);
            }
            else Wander(dt, time.thisTickTimes);
            base.Tick(time);
        }

        private bool Follow(float dt)
        {
            var p = Following;
            if (p.Owner != Owner) return false;
            float dx = p.X - X, dy = p.Y - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > RunDistance)
            {
                running = false;
                if (lostMs <= 0) lostMs = d > FarJump ? LostFarMs : LostNearMs;
                if ((lostMs -= (int)Math.Round(dt * 1000)) > 0) return false;
                lostMs = 0;
                MoveTo(p.X, p.Y);
                return true;
            }
            lostMs = 0;
            running = d >= (running ? Rest : SetOff);
            if (!running) return false;
            float share = 1f - (float)Math.Pow(1f - SharePerTick, dt * 1000 / PetRules.ExaltTickMs);
            MoveTo(X + dx * share, Y + dy * share);
            return true;
        }

        public void Refresh(PetRecord record)
        {
            Record = record;
            Name = record.Name;
            UpdateCount++;
        }

        private void Wander(float dt, int ms)
        {
            float dx = goalX - X, dy = goalY - Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d > 0.05f)
            {
                float step = Math.Min(d, WanderSpeed * dt);
                float nx = X + dx / d * step, ny = Y + dy / d * step;
                var yard = Owner as PetYard;
                if (yard != null && !yard.IsLawn((int)nx, (int)ny)) { goalX = X; goalY = Y; return; }
                Move(nx, ny);
                UpdateCount++;
                return;
            }
            restMs -= ms;
            if (restMs > 0) return;
            restMs = rand.Next(2000, 6000);
            for (int tries = 0; tries < 8; tries++)
            {
                float x = homeX + (float)(rand.NextDouble() * 2 - 1) * WanderRange, y = homeY + (float)(rand.NextDouble() * 2 - 1) * WanderRange;
                if (Owner != null && Owner.IsPassable((int)x, (int)y) && (!(Owner is PetYard yard) || yard.IsLawn((int)x, (int)y)))
                {
                    goalX = x;
                    goalY = y;
                    return;
                }
            }
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
