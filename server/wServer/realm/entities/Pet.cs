using System;
using System.Collections.Generic;
using db;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Pet : Entity
    {
        private static readonly Random rand = new Random();

        private const float Trail = 0.8f, MaxSpeed = 15f, MinSpeed = 2f, CatchUp = 5f, JumpDistance = 15f;
        private const float WanderSpeed = 1.5f, WanderRange = 3f;

        public PetRecord Record { get; private set; }
        public Player Following { get; private set; }

        private float homeX, homeY, goalX, goalY;
        private int restMs;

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
            stats[StatsType.PetSkin] = Record.Skin;
            stats[StatsType.InvData9] = Record.Name;
            stats[StatsType.PetAbilityPoints1] = Record.Points[0];
            stats[StatsType.PetAbilityPoints2] = Record.Points[1];
            stats[StatsType.PetAbilityPoints3] = Record.Points[2];
            stats[StatsType.PetAbilityLevel1] = Record.Levels[0];
            stats[StatsType.PetAbilityLevel2] = Record.Levels[1];
            stats[StatsType.PetAbilityLevel3] = Record.Levels[2];
            stats[StatsType.PetAbilityType1] = Record.Abilities[0];
            stats[StatsType.PetAbilityType2] = Record.Abilities[1];
            stats[StatsType.PetAbilityType3] = Record.Abilities[2];
            stats[StatsType.PetOwner] = Following != null ? Following.Id : -1;
            stats[StatsType.PetInstanceId] = Record.Id;
            stats[StatsType.PetRarity] = Record.Rarity;
            stats[StatsType.PetInvSlots] = Record.InvSlots;
            if (Record.InvSlots > 0)
                for (int i = 0; i < Record.Items.Length; i++) stats[(StatsType)((int)StatsType.Inventory0 + i)] = Record.Items[i];
            stats[StatsType.PetMaxLevel] = Record.MaxLevel;
            stats[StatsType.ArcaneStyle] = Record.Style;
        }

        public override void Tick(RealmTime time)
        {
            float dt = time.thisTickTimes / 1000f;
            if (Following != null)
            {
                bool moved = Charge(dt, time.thisTickTimes) || Follow(dt);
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
            if (d > JumpDistance)
            {
                MoveTo(p.X, p.Y);
                return true;
            }
            if (d <= Trail) return false;
            float speed = Math.Max(MinSpeed, Math.Min(MaxSpeed, d * CatchUp));
            float step = Math.Min(d - Trail, speed * dt);
            MoveTo(X + dx / d * step, Y + dy / d * step);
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
// Last modified by raymond at 12:52 AM EST December 6th, 2026
