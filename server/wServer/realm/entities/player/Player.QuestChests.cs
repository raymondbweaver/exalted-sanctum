using db;
namespace wServer.realm.entities
{
    public partial class Player
    {
        public const int QuestChestPetStasisMs = 20000;

        private void OpenQuestChest(ushort objType)
        {
            ObjectDesc desc;
            if (!Manager.GameData.ObjectDescs.TryGetValue(objType, out desc) || !desc.Enemy) return;
            var chest = Resolve(Manager, objType);
            chest.Move(X, Y);
            Owner.EnterWorld(chest);
            if (desc.ExaltationBannerStat < 0) ActivePet?.PetStasis(QuestChestPetStasisMs);
        }
    }
}
// Last modified by raymond at 1:10 AM EST December 14th, 2026
