using MySqlConnector;

namespace ExaltedSanctum.Platform;

public static class SiteAccountData
{
    public sealed record Character(int Id, int Class, int Level, int Exp, int Fame, int Hp, int Mp, int[] Stats, int[] Items, int BackpackSlots,
        string QuickSlots, int Skin, int Pet, string Location, DateTime Created, DateTime LastSeen);
    public sealed record Chest(int Id, int[] Items);
    public sealed record Gift(int Type, bool Spoils, DateTime? Expires);
    public sealed record Pet(int Id, int Type, int Skin, string Name, int Rarity, int MaxLevel, int[] Abilities, int[] Levels, int[] Items);
    public sealed record Account(string Name, int Rank, DateTime Registered, int Fame, int TotalFame, int Gold, int MaxCharacters,
        Character[] Characters, Chest[] Vault, Gift[] Gifts, int[] Potions, int PotionSlots, Pet[] Pets);

    public static int[] Ids(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return [];
        var parts = text.Split(',', StringSplitOptions.TrimEntries);
        var ids = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            int value;
            bool ok = part.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                ? int.TryParse(part.AsSpan(2), System.Globalization.NumberStyles.HexNumber, null, out value)
                : int.TryParse(part, out value);
            ids[i] = !ok || value == 65535 || value < 0 ? -1 : value;
        }
        return ids;
    }

    private static MySqlCommand Command(MySqlConnection connection, string sql, int accountId)
    {
        var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@acc", accountId);
        return command;
    }

    private static bool Missing(MySqlException error) => error.ErrorCode == MySqlErrorCode.NoSuchTable || error.ErrorCode == MySqlErrorCode.BadFieldError;

    private static DateTime Date(MySqlDataReader reader, int column)
    {
        try { return reader.IsDBNull(column) ? DateTime.MinValue : reader.GetDateTime(column); }
        catch (MySqlConversionException) { return DateTime.MinValue; }
    }

    public static async Task<Account> Read(PlatformDatabase database, SessionAccount session)
    {
        var id = session.AccountId;
        await using var connection = await database.Open();
        DateTime registered = DateTime.MinValue; int maxCharacters = 0;
        await using (var command = Command(connection, "SELECT regTime,maxCharSlot FROM accounts WHERE id=@acc", id))
        await using (var reader = await command.ExecuteReaderAsync())
            if (await reader.ReadAsync()) { registered = Date(reader, 0); maxCharacters = reader.GetInt32(1); }
        int fame = 0, totalFame = 0, gold = 0;
        await using (var command = Command(connection, "SELECT fame,totalFame,credits FROM stats WHERE accId=@acc", id))
        await using (var reader = await command.ExecuteReaderAsync())
            if (await reader.ReadAsync()) { fame = reader.GetInt32(0); totalFame = reader.GetInt32(1); gold = reader.GetInt32(2); }

        var characters = new List<Character>();
        await using (var command = Command(connection,
            "SELECT charId,charType,level,exp,fame,hp,mp,stats,items,backpackSlots,quickSlots,skin,activePet,lastLocation,createTime,lastSeen " +
            "FROM characters WHERE accId=@acc AND dead=FALSE ORDER BY charId", id))
        await using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync())
                characters.Add(new Character(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4),
                    reader.GetInt32(5), reader.GetInt32(6), Ids(reader.GetString(7)), Ids(reader.GetString(8)), reader.GetInt32(9),
                    reader.GetString(10), reader.GetInt32(11), reader.GetInt32(12), reader.GetString(13), Date(reader, 14), Date(reader, 15)));

        var vault = new List<Chest>();
        await using (var command = Command(connection, "SELECT chestId,items FROM vaults WHERE accId=@acc ORDER BY chestId", id))
        await using (var reader = await command.ExecuteReaderAsync())
            while (await reader.ReadAsync()) vault.Add(new Chest(reader.GetInt32(0), Ids(reader.GetString(1))));

        var gifts = new List<Gift>();
        try
        {
            await using var command = Command(connection, "SELECT itemType,spoils,expires FROM gifts WHERE accId=@acc AND (expires IS NULL OR expires > NOW()) ORDER BY id", id);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) gifts.Add(new Gift(reader.GetInt32(0), reader.GetBoolean(1), reader.IsDBNull(2) ? null : reader.GetDateTime(2)));
        }
        catch (MySqlException error) when (Missing(error)) { }

        int[] potions = []; int potionSlots = 0;
        try
        {
            await using var command = Command(connection, "SELECT items,size FROM potion_storage WHERE accId=@acc", id);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) { potions = [.. potions, .. Ids(reader.GetString(0))]; potionSlots += reader.GetInt32(1); }
        }
        catch (MySqlException error) when (Missing(error)) { }

        var pets = new List<Pet>();
        try
        {
            await using var command = Command(connection,
                "SELECT id,petType,skin,name,rarity,maxLevel,ability1,ability2,ability3,level1,level2,level3,items FROM pets WHERE accId=@acc ORDER BY id", id);
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
                pets.Add(new Pet(reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetString(3), reader.GetInt32(4), reader.GetInt32(5),
                    [reader.GetInt32(6), reader.GetInt32(7), reader.GetInt32(8)], [reader.GetInt32(9), reader.GetInt32(10), reader.GetInt32(11)], Ids(reader.GetString(12))));
        }
        catch (MySqlException error) when (Missing(error)) { }

        return new Account(session.Name, session.Rank, registered, fame, totalFame, gold, maxCharacters, characters.ToArray(), vault.ToArray(),
            gifts.ToArray(), potions.Take(Math.Max(potionSlots, 0)).ToArray(), potionSlots, pets.ToArray());
    }
}

public static class SiteNews
{
    public const int PageSize = 8;
    public sealed record Item(int Id, string Title, string Text, long Date, string Image, string Icon, string Link);
    public sealed record NewsPage(Item[] Items, int Number, int Pages, int Total);

    public static async Task<NewsPage> Read(PlatformDatabase database, int number)
    {
        await NewsSchema.Ensure(database);
        await using var connection = await database.Open();
        int total;
        await using (var count = new MySqlCommand("SELECT COUNT(*) FROM news", connection))
            total = Convert.ToInt32(await count.ExecuteScalarAsync());
        var pages = Math.Max(1, (total + PageSize - 1) / PageSize);
        number = Math.Clamp(number, 1, pages);
        var items = new List<Item>();
        await using var command = new MySqlCommand("SELECT id,title,text,date,image,icon,link FROM news ORDER BY date DESC, id DESC LIMIT @take OFFSET @skip", connection);
        command.Parameters.AddWithValue("@take", PageSize);
        command.Parameters.AddWithValue("@skip", (number - 1) * PageSize);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(new Item(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Local)).ToUnixTimeSeconds(),
                reader.GetString(4), reader.GetString(5), reader.GetString(6)));
        return new NewsPage(items.ToArray(), number, pages, total);
    }
}
// Last modified by raymond at 3:22 AM EST December 30th, 2026
