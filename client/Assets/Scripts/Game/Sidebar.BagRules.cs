namespace ExaltedSanctum.Game
{
    public sealed partial class Sidebar
    {
        private bool SlotTakes(int slot, int item, ItemDataInfo itemData)
        {
            if (!IsBag(slot) || Empty(item)) return true;
            var bag = OwnerOf(slot);
            if (bag == null || bag.Info == null || !bag.Info.TakesNormal || bag.Info.TakesSoulbound) return true;
            ObjectInfo info;
            bool soulbound = (data.Objects.TryGetValue(item, out info) && info.Soulbound) || (itemData != null && itemData.Soulbound);
            return !soulbound;
        }

    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
