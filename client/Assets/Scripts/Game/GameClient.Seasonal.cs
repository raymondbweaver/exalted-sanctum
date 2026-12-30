using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class GameClient
    {
        private bool createSeasonal = true;
        private Vector2? seasonalTipAt;

        private bool SeasonRuns { get { return account != null && !string.IsNullOrEmpty(account.RunningSeason); } }

        private void DrawSeasonalToggle(Rect v)
        {
            if (!SeasonRuns) return;
            if (CreateToggle(new Vector2(v.center.x - 121.8f, v.center.y - 113.8f), "Seasonal", ref createSeasonal)) seasonalTipAt = MenuUi.Mouse;
        }

        private void DrawSeasonalTip()
        {
            var at = seasonalTipAt;
            seasonalTipAt = null;
            if (at.HasValue)
                Sidebar.MenuInfoTip(at.Value, "Seasonal Character",
                    "Seasonal Characters get a permanent BXP Bonus and can unlock special rewards.\n" +
                    "They can can only trade with other Seasonal Characters and only access the Seasonal Vault.\n" +
                    "Seasonal Characters get converted to regular characters after season ends. You can convert them yourself anytime.");
        }

    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
