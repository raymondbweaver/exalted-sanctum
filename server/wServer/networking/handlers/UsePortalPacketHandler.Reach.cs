using System;
using log4net;
using wServer.realm;
using wServer.realm.entities;

namespace wServer.networking.handlers
{
    internal partial class UsePortalPacketHandler
    {
        private static readonly ILog reachLog = LogManager.GetLogger("Reach");

        internal const float ExaltReach = 1f;
        internal const float UseReach = ExaltReach + 1f;

        internal static bool InReach(Player player, Entity target, string what)
        {
            double distance = Math.Sqrt(player.DistSqr(target));
            if (distance <= UseReach) return true;
            reachLog.InfoFormat("conn {0} {1}: {2} refused, {3:0.0} tiles away at {4:0.0},{5:0.0} (reach {6})", player.Client.ConnId, player.Name, what,
                distance, target.X, target.Y, UseReach);
            return false;
        }

        private static readonly System.Collections.Generic.HashSet<string> Interactables = new System.Collections.Generic.HashSet<string>
        {
            "Portal", "GuildHallPortal", "Container", "Merchant", "GuildMerchant", "VaultContainer", "PremiumVaultContainer", "VaultGiftContainer",
            "TemporaryGiftContainer", "VaultForgeContainer", "GuildRegister", "GuildBoard", "GuildChronicle", "NameChanger", "MarketplaceGround",
            "BloodRitualSwitcher", "SeasonalitySwitcher", "InteractiveInfoObject", "YardUpgrader", "ReskinVendor", "PetUpgrader", "QuestRewards", "DailyLoginRewards",
        };

        internal static string KeyRefusal(Player player)
        {
            string refusal = null;
            foreach (var o in player.Owner.StaticObjects.Values)
            {
                if (o.DistSqr(player) >= ExaltReach * ExaltReach) continue;
                if (o is Portal) return "Keys cannot be used near portals.";
                if (o is IContainer || (o.ObjectDesc != null && (Interactables.Contains(o.ObjectDesc.Class) || o.ObjectDesc.ObjectId == "Blacksmith" || o.ObjectDesc.ObjectId == "New Enchanter Vault")))
                    refusal = "Keys cannot be used this close to interactable objects.";
            }
            return refusal;
        }
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
