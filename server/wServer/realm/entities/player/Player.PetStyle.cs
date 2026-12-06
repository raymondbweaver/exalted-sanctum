using System.Linq;
using ExaltedSanctum.Protocol;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private const string RemoverStone = "Arcane Style Remover Stone";

        private void SetPetStyle(PetYard yard, int petId, int styleId)
        {
            var pet = YardPet(yard, petId);
            if (pet == null) { PetRefused(PetRules.SetStyle, petId, "Invalid pet instanceId!"); return; }
            var r = pet.Record;
            if (styleId == 0)
            {
                if (r.Style == 0) { PetRefused(PetRules.SetStyle, petId, "Your pet wears no arcane style."); return; }
                int slot = Enumerable.Range(4, 8).FirstOrDefault(s => Inventory[s] != null && Inventory[s].ObjectId == RemoverStone);
                if (slot == 0) { PetRefused(PetRules.SetStyle, petId, "You need an " + RemoverStone + " to remove a style."); return; }
                Inventory[slot] = null;
                Inventory.Data[slot] = null;
                UpdateCount++;
                WearPetStyle(pet, 0);
                return;
            }
            var style = Manager.GameData.ArcaneStyles.Find(styleId);
            ushort stone;
            if (style == null || !Manager.GameData.IdToObjectType.TryGetValue(style.Name + " Stone", out stone))
            {
                PetRefused(PetRules.SetStyle, petId, "Unknown arcane style.");
                return;
            }
            if (r.Style == styleId) { PetRefused(PetRules.SetStyle, petId, "Your pet already wears this style."); return; }
            int accId = AccountId;
            DatabaseStep(db => db.ReadOwnedPetStyles(accId), (owned, error) =>
            {
                if (error != null) { PetRefused(PetRules.SetStyle, petId, "Your pet styles could not be read, try again."); return; }
                if (!owned.Contains(stone)) { PetRefused(PetRules.SetStyle, petId, "Use the " + style.Name + " Stone first to unlock this style."); return; }
                if (pet.Owner == null) return;
                WearPetStyle(pet, styleId);
            });
        }

        private void WearPetStyle(Pet pet, int styleId)
        {
            var r = pet.Record;
            r.Style = styleId;
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            pet.Refresh(r);
            var style = styleId > 0 ? Manager.GameData.ArcaneStyles.Find(styleId) : null;
            PetDone(PetRules.SetStyle, r.Id, style != null ? r.Name + " now wears " + style.Name + "." : r.Name + "'s arcane style was removed.");
        }

        internal bool RemoveActivePetStyle()
        {
            if (ActivePet == null || ActivePet.Record.Style == 0) return false;
            var r = ActivePet.Record;
            r.Style = 0;
            var saved = r;
            Client.QueueDatabaseOperation(db => db.SavePet(saved));
            ActivePet.Refresh(r);
            SendInfo(r.Name + "'s arcane style was removed.");
            return true;
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
