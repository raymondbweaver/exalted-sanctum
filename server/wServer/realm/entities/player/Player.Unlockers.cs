using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using db;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private bool UseTitleUnlocker(Item item, ItemData data, int slot)
        {
            var types = item.ActivateEffects.Where(e => e.Effect == ActivateEffects.UnlockTitle && e.TitleType > 0).Select(e => e.TitleType).Distinct().ToList();
            if (types.Count == 0) { SendError("This item unlocks no title."); return false; }
            int accId = AccountId;
            DatabaseStep(db => db.UnlockTitles(accId, types), (added, error) =>
            {
                if (error != null || added.Count == 0) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The title could not be unlocked, try again."); return; }
                if (added.Count == 0) { SendError("You already own " + (types.Count == 1 ? "this title." : "these titles.")); return; }
                foreach (int t in added) SendInfo("You unlocked a new title: " + TitleName(t, item));
            });
            return true;
        }

        private string TitleName(int type, Item item)
        {
            var title = Manager.GameData.Wardrobe.Title(type);
            if (title != null) return title.Name;
            var quoted = Regex.Match(item.Description ?? "", "title '([^']+)'", RegexOptions.None, System.TimeSpan.FromSeconds(1));
            return quoted.Success ? quoted.Groups[1].Value : item.DisplayId ?? item.ObjectId;
        }

        private bool UseGravestoneUnlocker(Item item, ItemData data, int slot)
        {
            int accId = AccountId;
            var stone = item.ActivateEffects.Where(e => e.Effect == ActivateEffects.UnlockGravestone).Select(e => Manager.GameData.Wardrobe.Stone(e.GravestoneType)).FirstOrDefault();
            if (stone == null) { SendError("This gravestone is not in the Wardrobe."); return false; }
            if (stone.Theme == ExaltedSanctum.Protocol.WardrobeTabRules.DefaultTheme) { SendError("You already own this gravestone."); return false; }
            DatabaseStep(db => db.UnlockGrave(accId, stone.Type), (added, error) =>
            {
                if (error != null || !added) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The gravestone could not be unlocked, try again."); return; }
                if (!added) { SendError("You already own this gravestone."); return; }
                SendInfo("New gravestone unlocked successfully. Change gravestones in your Vault.");
            });
            return true;
        }

        private bool UseEntranceUnlocker(Item item, ItemData data, int slot)
        {
            int type = item.ObjectType, accId = AccountId;
            if (Manager.GameData.Entrances.Get(type) == null) { SendError("This item unlocks no entrance."); return false; }
            DatabaseStep(db => db.UnlockEntrance(accId, type), (added, error) =>
            {
                if (error != null || !added) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The entrance could not be unlocked, try again."); return; }
                if (!added) { SendError("Entrance purchase failed. Player already owns entrance."); return; }
                SendInfo("New entrance unlocked successfully. Change entrance effects in your Vault.");
            });
            return true;
        }

        private bool UseStyleItem(Item item, ItemData data, int slot)
        {
            var style = Manager.GameData.ArcaneStyles.Find(item.ObjectType);
            if (style == null)
            {
                if (item.ObjectId != "Arcane Style Remover") { SendError("This item unlocks no arcane style."); return false; }
                if (ArcaneStyle == 0) { SendError("You wear no arcane style."); return false; }
                ArcaneStyle = 0;
                UpdateCount++;
                return true;
            }
            int accId = AccountId;
            DatabaseStep(db => db.UnlockStyle(accId, style.Id), (added, error) =>
            {
                if (error != null || !added) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The arcane style could not be unlocked, try again."); return; }
                if (!added) { SendError("You already own " + style.Name + "."); return; }
                if (style.Drawable && Owner != null) { ArcaneStyle = style.Id; UpdateCount++; }
                SendInfo(style.Name + " unlocked. Change styles in Customize Character.");
            });
            return true;
        }

        private bool UsePetStyleStone(Item item, ItemData data, int slot)
        {
            if (item.ObjectId == "Arcane Style Remover Stone") { if (RemoveActivePetStyle()) return true; SendError("Your pet wears no arcane style."); return false; }
            int type = item.ObjectType, accId = AccountId;
            DatabaseStep(db => db.UnlockPetStyle(accId, type), (added, error) =>
            {
                if (error != null || !added) GiveOrGift(item, data, slot);
                if (error != null) { SendError("The pet style could not be unlocked, try again."); return; }
                if (!added) { SendError("You already own " + item.ObjectId + "."); return; }
                SendInfo(item.ObjectId + " unlocked for your pets.");
            });
            return true;
        }
    }
}
// Last modified by raymond at 7:52 PM EST December 23rd, 2026
