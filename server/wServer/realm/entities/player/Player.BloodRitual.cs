using System.Linq;
using ExaltedSanctum.Protocol;
using wServer.networking.svrPackets;
using wServer.realm.worlds;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        public const float RitualRange = 2f;

        public int BloodRitualLevel { get; private set; }

        public float RitualDamage { get { return BloodRitual.Damage(BloodRitualLevel); } }

        public float RitualLoot { get { return BloodRitual.Loot(BloodRitualLevel); } }

        private void AddRitualBoost()
        {
            if (Stats != null && BloodRitualLevel != 0) Boost[0] += BloodRitual.HpChange(Stats[0] + Boost[0], BloodRitualLevel);
        }

        private bool NearRitual()
        {
            var map = Owner.Map;
            int r = (int)System.Math.Ceiling(RitualRange);
            for (int x = (int)X - r; x <= (int)X + r; x++)
                for (int y = (int)Y - r; y <= (int)Y + r; y++)
                {
                    if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                    var tile = map[x, y];
                    ObjectDesc desc;
                    if (tile.ObjType == 0 || !Manager.GameData.ObjectDescs.TryGetValue(tile.ObjType, out desc) || desc.Class != "BloodRitualSwitcher") continue;
                    float dx = x + 0.5f - X, dy = y + 0.5f - Y;
                    if (dx * dx + dy * dy <= RitualRange * RitualRange) return true;
                }
            return Owner.StaticObjects.Values.Any(o => o.ObjectDesc != null && o.ObjectDesc.Class == "BloodRitualSwitcher" && this.Dist(o) <= RitualRange);
        }

        public string ActivateBloodRitual(string id, bool activate, byte kind)
        {
            if (activate && AccountLevel < AccountLevels.Crucible) return AccountLevels.CrucibleLocked;
            if (kind != BloodRitual.Kind) return "Only the Blood Ritual is performed here";
            if (!(Owner is Nexus)) return "The Blood Ritual is performed in the Nexus";
            if (!NearRitual()) return "Stand at the Blood Ritual to perform it";
            int level = activate ? BloodRitual.LevelOf(id) : 0;
            if (activate && level == 0) return "There is no such Blood Ritual";
            if (!activate && BloodRitualLevel == 0) return "You are not in a Blood Ritual";
            if (activate && level == BloodRitualLevel) return "You already perform this Blood Ritual";

            BloodRitualLevel = level;
            CalculateBoost();
            UpdateCount++;
            client.Save();
            SendNotice(NoticeType.BloodRitualDataRefresh, level == 0 ? "You left the Blood Ritual" : "You perform the Blood Ritual", BloodRitual.Id(level), level);
            return null;
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
