using System;
using System.Collections.Generic;
using MySqlConnector;

namespace db
{
    public class PetRecord
    {
        public int Id;
        public int AccountId;
        public int Type;
        public int Skin;
        public string Name = "";
        public int Rarity;
        public int MaxLevel;
        public int[] Abilities = new int[3];
        public int[] Levels = new int[3];
        public int[] Points = new int[3];
        public int InvSlots;
        public int[] Items = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public string ItemDatas = "";
        public int Style;
    }

    public partial class Database
    {
        private static PetRecord ReadPet(MySqlDataReader rdr)
        {
            var p = new PetRecord
            {
                Id = rdr.GetInt32("id"), AccountId = rdr.GetInt32("accId"), Type = rdr.GetInt32("petType"), Skin = rdr.GetInt32("skin"),
                Name = rdr.GetString("name"), Rarity = rdr.GetInt32("rarity"), MaxLevel = rdr.GetInt32("maxLevel")
            };
            for (int i = 0; i < 3; i++)
            {
                p.Abilities[i] = rdr.GetInt32("ability" + (i + 1));
                p.Levels[i] = rdr.GetInt32("level" + (i + 1));
                p.Points[i] = rdr.GetInt32("points" + (i + 1));
            }
            p.InvSlots = rdr.GetInt32("invSlots");
            var items = rdr.GetString("items").Split(',');
            for (int i = 0; i < p.Items.Length && i < items.Length; i++)
            {
                int v;
                p.Items[i] = int.TryParse(items[i].Trim(), out v) ? v : -1;
            }
            p.ItemDatas = rdr.IsDBNull(rdr.GetOrdinal("itemDatas")) ? "" : rdr.GetString("itemDatas");
            p.Style = rdr.GetInt32("style");
            return p;
        }

        public List<PetRecord> LoadPets(int accId)
        {
            var ret = new List<PetRecord>();
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT * FROM pets WHERE accId=@accId ORDER BY id;";
                cmd.Parameters.AddWithValue("@accId", accId);
                using (var rdr = cmd.ExecuteReader())
                    while (rdr.Read()) ret.Add(ReadPet(rdr));
            }
            return ret;
        }

        public int CountPets(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT COUNT(*) FROM pets WHERE accId=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void CreatePet(PetRecord p)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "INSERT INTO pets (accId, petType, skin, name, rarity, maxLevel, ability1, ability2, ability3, level1, level2, level3, points1, points2, points3) " +
                    "VALUES (@accId, @type, @skin, @name, @rarity, @max, @a1, @a2, @a3, @l1, @l2, @l3, @p1, @p2, @p3);";
                cmd.Parameters.AddWithValue("@accId", p.AccountId);
                cmd.Parameters.AddWithValue("@type", p.Type);
                cmd.Parameters.AddWithValue("@skin", p.Skin);
                cmd.Parameters.AddWithValue("@name", p.Name);
                cmd.Parameters.AddWithValue("@rarity", p.Rarity);
                cmd.Parameters.AddWithValue("@max", p.MaxLevel);
                for (int i = 0; i < 3; i++)
                {
                    cmd.Parameters.AddWithValue("@a" + (i + 1), p.Abilities[i]);
                    cmd.Parameters.AddWithValue("@l" + (i + 1), p.Levels[i]);
                    cmd.Parameters.AddWithValue("@p" + (i + 1), p.Points[i]);
                }
                cmd.ExecuteNonQuery();
                p.Id = (int)cmd.LastInsertedId;
            }
        }

        public void SetPetSkin(int accId, int petId, int skin)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE pets SET skin=@skin WHERE id=@id AND accId=@accId;";
                cmd.Parameters.AddWithValue("@skin", skin);
                cmd.Parameters.AddWithValue("@id", petId);
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.ExecuteNonQuery();
            }
        }

        public void SavePet(PetRecord p)
        {
            SavePet(null, p);
        }

        public void SaveCharacterAndPet(Account acc, Char chr, PetRecord p)
        {
            using (var tx = BeginTransaction())
            {
                SaveCharacter(tx, acc, chr);
                SavePet(tx, p);
                try { tx.Commit(); }
                catch (Exception e) { throw new UncertainWriteException("the character and pet save's COMMIT failed", e); }
            }
        }

        private void SavePet(MySqlTransaction tx, PetRecord p)
        {
            using (var cmd = CreateQuery())
            {
                cmd.Transaction = tx;
                cmd.CommandText = "UPDATE pets SET petType=@type, skin=@skin, rarity=@rarity, maxLevel=@max, level1=@l1, level2=@l2, level3=@l3, " +
                    "points1=@p1, points2=@p2, points3=@p3, ability1=@a1, ability2=@a2, ability3=@a3, invSlots=@inv, items=@items, itemDatas=@datas, style=@style " +
                    "WHERE id=@id AND accId=@accId;";
                cmd.Parameters.AddWithValue("@inv", p.InvSlots);
                cmd.Parameters.AddWithValue("@style", p.Style);
                cmd.Parameters.AddWithValue("@items", string.Join(",", p.Items));
                cmd.Parameters.AddWithValue("@datas", p.ItemDatas ?? "");
                cmd.Parameters.AddWithValue("@type", p.Type);
                cmd.Parameters.AddWithValue("@skin", p.Skin);
                cmd.Parameters.AddWithValue("@rarity", p.Rarity);
                cmd.Parameters.AddWithValue("@max", p.MaxLevel);
                for (int i = 0; i < 3; i++)
                {
                    cmd.Parameters.AddWithValue("@l" + (i + 1), p.Levels[i]);
                    cmd.Parameters.AddWithValue("@p" + (i + 1), p.Points[i]);
                    cmd.Parameters.AddWithValue("@a" + (i + 1), p.Abilities[i]);
                }
                cmd.Parameters.AddWithValue("@id", p.Id);
                cmd.Parameters.AddWithValue("@accId", p.AccountId);
                cmd.ExecuteNonQuery();
            }
        }

        public void DeletePet(int accId, int petId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "DELETE FROM pets WHERE id=@id AND accId=@accId; UPDATE characters SET activePet=0 WHERE accId=@accId AND activePet=@id; " +
                    "UPDATE accounts SET favoritePet=0 WHERE id=@accId AND favoritePet=@id;";
                cmd.Parameters.AddWithValue("@id", petId);
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.ExecuteNonQuery();
            }
        }

        public int GetPetYardType(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT petYardType FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? 1 : Math.Max(1, Convert.ToInt32(v));
            }
        }

        public void SetPetYardType(int accId, int type)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET petYardType=@type WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@type", type);
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.ExecuteNonQuery();
            }
        }

        public int GetFavoritePet(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT favoritePet FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? 0 : Convert.ToInt32(v);
            }
        }

        public void SetFavoritePet(int accId, int petId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE accounts SET favoritePet=@pet WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@pet", petId);
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.ExecuteNonQuery();
            }
        }

        public int GetActivePet(int accId, int charId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT activePet FROM characters WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", charId);
                var v = cmd.ExecuteScalar();
                return v == null || v is DBNull ? 0 : Convert.ToInt32(v);
            }
        }

        public void SetActivePet(int accId, int charId, int petId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "UPDATE characters SET activePet=@pet WHERE accId=@accId AND charId=@charId;";
                cmd.Parameters.AddWithValue("@pet", petId);
                cmd.Parameters.AddWithValue("@accId", accId);
                cmd.Parameters.AddWithValue("@charId", charId);
                cmd.ExecuteNonQuery();
            }
        }

        public List<int> GetOwnedPetSkins(int accId)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedPetSkins FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var ret = new List<int>();
                int v;
                foreach (var s in ((cmd.ExecuteScalar() as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(s, out v)) ret.Add(v);
                return ret;
            }
        }

        public bool AddOwnedPetSkin(int accId, int skin)
        {
            using (var cmd = CreateQuery())
            {
                cmd.CommandText = "SELECT ownedPetSkins FROM accounts WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@accId", accId);
                var owned = new List<string>(((cmd.ExecuteScalar() as string) ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                if (owned.Contains(skin.ToString())) return false;
                owned.Add(skin.ToString());
                cmd.CommandText = "UPDATE accounts SET ownedPetSkins=@skins WHERE id=@accId;";
                cmd.Parameters.AddWithValue("@skins", string.Join(",", owned));
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        private const string PetsTable =
            "CREATE TABLE IF NOT EXISTS pets (" +
            "id int(11) NOT NULL AUTO_INCREMENT, accId int(11) NOT NULL, petType int(11) NOT NULL, skin int(11) NOT NULL, " +
            "name varchar(128) NOT NULL DEFAULT '', rarity int(11) NOT NULL DEFAULT 0, maxLevel int(11) NOT NULL DEFAULT 30, " +
            "ability1 int(11) NOT NULL DEFAULT 0, ability2 int(11) NOT NULL DEFAULT 0, ability3 int(11) NOT NULL DEFAULT 0, " +
            "level1 int(11) NOT NULL DEFAULT 1, level2 int(11) NOT NULL DEFAULT 1, level3 int(11) NOT NULL DEFAULT 1, " +
            "points1 int(11) NOT NULL DEFAULT 0, points2 int(11) NOT NULL DEFAULT 0, points3 int(11) NOT NULL DEFAULT 0, " +
            "invSlots int(11) NOT NULL DEFAULT 0, items varchar(128) NOT NULL DEFAULT '-1,-1,-1,-1,-1,-1,-1,-1', itemDatas text NULL, " +
            "created timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP, PRIMARY KEY (id), KEY accId (accId)) ENGINE=InnoDB DEFAULT CHARSET=utf8;";
    }
}
// Last modified by raymond at 11:41 AM EST December 8th, 2026
