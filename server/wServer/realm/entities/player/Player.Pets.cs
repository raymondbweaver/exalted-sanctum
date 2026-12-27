using System;
using System.Linq;
using db;
using ExaltedSanctum.Protocol;
using wServer.networking.cliPackets;
using wServer.networking.svrPackets;
using wServer.realm.worlds;

namespace wServer.realm.entities
{
    public partial class Player
    {
        private static Random petRand => wServer.logic.Behavior.Random;
        private const int PetSpawnDelayMs = 500;

        public Pet ActivePet { get; private set; }

        private PetData Pets { get { return PetData.Get(Manager.GameData); } }

        private void SpawnActivePet()
        {
            SendPetYard();
            if (Owner == null || Owner.Petless) return;
            int accId = AccountId, charId = client.Character.CharacterId;
            Owner.Timers.Add(new WorldTimer(PetSpawnDelayMs, (world, t) =>
            {
                if (Owner != world || ActivePet != null) return;
                client.DatabaseThen(db =>
                {
                    int id = db.GetActivePet(accId, charId);
                    return id == 0 ? null : db.LoadPets(accId).FirstOrDefault(p => p.Id == id);
                }, (record, error) =>
                {
                    if (record == null || Owner != world || ActivePet != null) return;
                    (Owner as PetYard)?.TakePet(record.Id);
                    FollowWith(record);
                });
            }));
        }

        private void FollowWith(PetRecord record)
        {
            ActivePet = new Pet(Manager, record, this);
            ActivePet.Move(X, Y);
            Owner.EnterWorld(ActivePet);
        }

        private void RemoveActivePet()
        {
            if (ActivePet == null) return;
            ActivePet.StopLure();
            ActivePet.Owner?.LeaveWorld(ActivePet);
            ActivePet = null;
        }

        public void PetCommand(byte command, int petId)
        {
            var yard = Owner as PetYard;
            int accId = AccountId, charId = client.Character.CharacterId;
            if (command == ActivePetUpdateRequestPacket.Release) { ReleasePet(yard, petId); return; }
            if (command == ActivePetUpdateRequestPacket.Favorite) { FavoritePet(yard, petId); return; }
            if (command == ActivePetUpdateRequestPacket.Unfollow)
            {
                if (ActivePet == null) return;
                var record = ActivePet.Record;
                RemoveActivePet();
                client.QueueDatabaseOperation(db => db.SetActivePet(accId, charId, 0));
                yard?.AddPet(record);
                client.SendPacket(new ActivePetPacket { InstanceId = -1 });
                SendInfo("Your Pet is no longer following you.");
                return;
            }
            if (command != ActivePetUpdateRequestPacket.Follow) return;
            if (yard == null) { SendError("Pets can only be chosen in the Pet Yard."); return; }
            if (ActivePet != null && ActivePet.Record.Id == petId) return;
            var chosen = yard.Wandering(petId);
            if (chosen == null) { SendError("That pet is not in your yard."); return; }
            if (ActivePet != null) yard.AddPet(ActivePet.Record);
            RemoveActivePet();
            var rec = yard.TakePet(petId);
            client.QueueDatabaseOperation(db => db.SetActivePet(accId, charId, rec.Id));
            FollowWith(rec);
            client.SendPacket(new ActivePetPacket { InstanceId = rec.Id });
            SendInfo("Pet " + rec.Name + " is now following you.");
        }

        private bool HatchEgg(Item egg, int slot)
        {
            var e = Manager.GameData.ObjectTypeToElement[egg.ObjectType];
            string petId = e.Element("PetId")?.Value, petSkin = e.Element("PetSkin")?.Value;
            if (petSkin != null)
            {
                ushort skinType;
                Manager.GameData.IdToObjectType.TryGetValue(petSkin, out skinType);
                if (skinType == 0) { SendError("This egg cannot hatch here yet."); return false; }
                if (!(Owner is PetYard)) { SendError("You have to be in the pet yard to use this item"); return false; }
                return AddPetSkin(egg, slot, skinType);
            }
            PetData.Form named = null;
            if (petId != null)
            {
                ushort petType;
                if (!Manager.GameData.IdToObjectType.TryGetValue(petId, out petType) || !Pets.Forms.TryGetValue(petType, out named))
                { SendError("This egg cannot hatch here yet."); return false; }
            }
            var yard = Owner as PetYard;
            if (yard == null) { SendError("You have to be in the pet yard to use this item"); return false; }
            int rarity = named != null ? Math.Max(0, Array.IndexOf(PetData.Rarities, named.Rarity)) : PetData.EggRarity(e);
            if (!PetRules.CanHatch(yard.Type, rarity)) { SendError("Upgrade your pet yard first!"); return false; }
            string family = named != null ? named.Family : e.Element("PetFamily")?.Value;
            if (string.IsNullOrEmpty(family))
            {
                var families = Pets.HatchableFamilies(rarity);
                family = families.Count == 0 ? "" : families[petRand.Next(families.Count)];
            }
            var forms = named != null ? new System.Collections.Generic.List<PetData.Form> { named } : Pets.Hatchable(family, rarity);
            if (forms.Count == 0) { SendError("This egg cannot hatch here yet."); return false; }
            int accId = AccountId;

            var form = forms[petRand.Next(forms.Count)];
            ushort first = form.FirstAbility != 0 ? form.FirstAbility : Pets.FamilyFirstAbility(form.Family);
            var record = new PetRecord
            {
                AccountId = accId, Type = form.Type, Skin = form.DefaultSkin, Rarity = rarity, MaxLevel = PetData.MaxLevels[rarity],
                Name = Pets.SkinNames.ContainsKey(form.DefaultSkin) ? Pets.SkinNames[form.DefaultSkin] : form.Id
            };
            record.Abilities[0] = first;
            for (int i = 1; i < 3; i++)
            {
                bool attack = record.Abilities.Take(i).Any(a => Pets.IsAttack((ushort)a));
                var open = Pets.AbilityNames.Keys.Where(a => !record.Abilities.Take(i).Contains(a) && !(attack && Pets.IsAttack(a))).ToList();
                record.Abilities[i] = open[petRand.Next(open.Count)];
            }
            for (int i = 0; i < 3; i++) record.Levels[i] = 1;
            record.Levels[0] = PetRules.HatchedFirstLevel(rarity);
            record.Points[0] = PetRules.PointsAt(record.Levels[0]);
            if (PetRules.HatchedSecondLevels(rarity) > 0)
            {
                record.Levels[1] = petRand.Next(PetRules.HatchedSecondLevels(rarity));
                record.Points[1] = PetRules.PointsAt(record.Levels[1]);
            }
            DatabaseStep(db =>
            {
                if (db.CountPets(accId) >= PetRules.MaxPets) return false;
                db.CreatePet(record);
                db.AddOwnedPetSkin(accId, record.Skin);
                return true;
            }, (made, error) =>
            {
                if (!made || record.Id == 0)
                {
                    SendError(error == null && !made ? "You cannot hatch more pets!" : "The egg could not hatch.");
                    GiveOrGift(egg, null, slot);
                    return;
                }
                ownedPetSkins.Add(record.Skin);
                (Owner as PetYard)?.AddPet(record);
                client.SendPacket(new HatchPetPacket { PetName = record.Name, PetSkin = record.Skin, ItemType = egg.ObjectType });
                SendPetYard();
            });
            return true;
        }

        private const string SkinAdded = "New Pet Skin successfully added to the Pet Wardrobe. You can access it from the Pet Yard and change the appearance of your Pet.";

        private bool UnlockPetSkin(Item stone, int slot, int skin)
        {
            if (!(Owner is worlds.Vault))
            {
                SendNotice(NoticeType.System, "Customization items can only be used from the Vault!");
                return false;
            }
            return AddPetSkin(stone, slot, skin);
        }

        private bool AddPetSkin(Item stone, int slot, int skin)
        {
            if (!Pets.SkinNames.ContainsKey((ushort)skin)) { SendError("Invalid pet skin."); return false; }
            int accId = AccountId;
            DatabaseStep(db => db.AddOwnedPetSkin(accId, skin), (added, error) =>
            {
                if (!added) GiveOrGift(stone, null, slot);
                if (error != null) { SendError("The pet skin could not be added, try again."); return; }
                if (added)
                {
                    ownedPetSkins.Add(skin);
                    SendPetYard();
                }
                if (ActivePet != null && ActivePet.Record.Skin != skin)
                {
                    int petId = ActivePet.Record.Id;
                    ActivePet.SetSkin(skin);
                    client.QueueDatabaseOperation(db => db.SetPetSkin(accId, petId, skin));
                    SendInfo((added ? SkinAdded + " " : "") + ActivePet.Record.Name + " now wears " + Pets.SkinNames[(ushort)skin] + ".");
                    return;
                }
                if (added) SendInfo(SkinAdded);
                else SendError(ActivePet == null ? "This pet skin is already in your Wardrobe." : "Your pet already wears this skin.");
            });
            return true;
        }
    }
}
// Last modified by raymond at 7:45 AM EST December 27th, 2026
