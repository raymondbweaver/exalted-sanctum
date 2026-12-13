namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool MinimapWheelTaken
        {
            get
            {
                return ModalOpen || VaultOpen || GiftOpen || ForgeChestOpen || PotionOpen
                    || forgeOpen || EnchantOpen || DyesOpen || petsOpen || wardrobeOpen || PlayerWardrobeOpen || QuestScreenOpen || LoginCalendarOpen
                    || ritualOpen || recycleSlot >= 0 || refineSlot >= 0 || MarketOpen || PartyFinderOpen || shopOpen
                    || KeyboardMouseInput.Dragging;
            }
        }

    }
}
// Last modified by raymond at 5:17 PM EST December 12th, 2026
