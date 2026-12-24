using System.Collections.Generic;
using System.Xml.Linq;
using wServer.networking.svrPackets;
using wServer.realm.terrain;
using db;

namespace wServer.realm.entities
{
    public class StaticObject : Entity
    {
        public StaticObject(RealmManager manager, ushort objType, int? life, bool stat, bool dying, bool hittestable)
            : base(manager, objType)
        {
            if (Vulnerable = life.HasValue)
                HP = life.Value;
            Dying = dying;
            Static = stat;
            Hittestable = hittestable;
            if (ObjectDesc != null && ObjectDesc.Class != "Wall" && ObjectDesc.SizeStep == 0) Size = ObjectDesc.MinSize;
        }

        public bool Vulnerable { get; private set; }
        public bool Static { get; private set; }
        public bool Hittestable { get; private set; }
        public int HP { get; set; }
        public bool Dying { get; private set; }
        public int AltTextureIndex { get; set; }
        private bool altSent;

        public static int? GetHP(XElement elem)
        {
            XElement n = elem.Element("MaxHitPoints");
            if (n != null)
                return Utils.FromString(n.Value);
            return null;
        }

        private static readonly object InvulnerableHp = int.MaxValue;

        protected override void ExportStats(IDictionary<StatsType, object> stats)
        {
            stats[StatsType.HP] = !Vulnerable ? InvulnerableHp : StatBox.Int(HP);
            if (AltTextureIndex != 0 || altSent) { altSent = true; stats[StatsType.AltTextureIndex] = StatBox.Int(AltTextureIndex); }
            base.ExportStats(stats);
        }

        public bool Shootable { get { return Vulnerable && ObjectDesc != null && ObjectDesc.Enemy; } }

        public override bool HitByProjectile(Projectile projectile, RealmTime time)
        {
            if (Shootable && projectile.ProjectileOwner is Player)
            {
                var dmg = (int) StatsManager.GetEnemyDamage(this, projectile.Damage, ObjectDesc.Defense);
                HP -= dmg;
                UpdateCount++;
                Owner.BroadcastPacket(new wServer.networking.svrPackets.DamagePacket
                {
                    TargetId = Id,
                    Effects = 0,
                    Damage = (ushort) dmg,
                    Killed = !CheckHP(),
                    ArmorPierce = StatsManager.Pierces(this, false),
                    BulletId = projectile.ProjectileId,
                    ObjectId = projectile.ProjectileOwner.Self.Id
                }, null);
            }
            return base.HitByProjectile(projectile, time);
        }

        protected bool CheckHP()
        {
            if (HP <= 0)
            {
                if (ObjectDesc != null &&
                    Owner.Map[(int) (X - 0.5), (int) (Y - 0.5)].ObjType == ObjectType)
                {
                    WmapTile tile = Owner.Map[(int) (X - 0.5), (int) (Y - 0.5)].Clone();
                    tile.ObjType = 0;
                    Owner.Map[(int) (X - 0.5), (int) (Y - 0.5)] = tile;
                }
                Owner.LeaveWorld(this);
                return false;
            }
            return true;
        }

        private int warned;

        private void WarnExpiring()
        {
            if (Owner == null) return;
            while (warned < 5 + 5 && HP <= (warned < 5 ? 5000 - 1000 * warned : 1000 - 200 * (warned - 5)))
            {
                float period = warned < 5 ? 1f : 0.2f;
                warned++;
                var flash = new ShowEffectPacket { EffectType = EffectType.Flashing, TargetId = Id, PosA = new Position { X = period, Y = 1 }, Color = new ARGB(0xff000000) };
                foreach (var p in Owner.Players.Values)
                    if (p.Client != null && p.DistSqr(this) <= World.ExtendedSightRadius * World.ExtendedSightRadius)
                        p.Client.SendPacket(flash);
            }
        }

        private long agedAt = -1;

        internal void TakeClockFrom(StaticObject from)
        {
            HP = from.HP;
            warned = from.warned;
        }

        internal void Age(RealmTime time)
        {
            HP -= (int)(agedAt < 0 ? time.thisTickTimes : time.tickTimes - agedAt);
            agedAt = time.tickTimes;
        }

        internal void AgeOutOfSight(RealmTime time)
        {
            if (!Vulnerable || !Dying || Owner == null) return;
            Age(time);
            if (this is Container) WarnExpiring();
            CheckHP();
        }

        public override void Tick(RealmTime time)
        {
            if (Vulnerable)
            {
                if (Dying)
                {
                    Age(time);
                    UpdateCount++;
                    if (this is Container) WarnExpiring();
                }
                CheckHP();
            }

            base.Tick(time);
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
