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
                    || ritualOpen || recycleSlot >= 0 || MarketOpen || PartyFinderOpen || shopOpen
                    || KeyboardMouseInput.Dragging;
            }
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
