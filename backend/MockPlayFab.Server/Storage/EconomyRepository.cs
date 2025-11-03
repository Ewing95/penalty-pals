namespace MockPlayFab.Server.Storage;

public sealed record InventoryItem(string ItemInstanceId, string ItemId, string ItemClass);

public sealed class EconomyRepository(Db db)
{
    public static readonly string[] CurrencyCodes = ["CO", "GM"];

    public async Task<Dictionary<string, int>> GetCurrenciesAsync(string playFabId)
    {
        var result = CurrencyCodes.ToDictionary(c => c, _ => 0);
        await using var connection = await db.OpenAsync();
        await using var reader = await connection
            .Command("SELECT Code, Amount FROM Currency WHERE PlayFabId = $id", ("$id", playFabId))
            .ExecuteReaderAsync();
        while (await reader.ReadAsync())
            result[reader.GetString(0)] = reader.GetInt32(1);
        return result;
    }

    public async Task AddCurrencyAsync(string playFabId, string code, int amount)
    {
        await using var connection = await db.OpenAsync();
        await connection.Command(
                """
                INSERT INTO Currency (PlayFabId, Code, Amount) VALUES ($id, $code, $amount)
                ON CONFLICT (PlayFabId, Code) DO UPDATE SET Amount = Amount + excluded.Amount
                """,
                ("$id", playFabId), ("$code", code), ("$amount", amount))
            .ExecuteNonQueryAsync();
    }

    public async Task<bool> TrySubtractCurrencyAsync(string playFabId, string code, int amount)
    {
        if (amount == 0)
            return true;

        await using var connection = await db.OpenAsync();
        var changed = await connection.Command(
                "UPDATE Currency SET Amount = Amount - $amount WHERE PlayFabId = $id AND Code = $code AND Amount >= $amount",
                ("$id", playFabId), ("$code", code), ("$amount", amount))
            .ExecuteNonQueryAsync();
        return changed == 1;
    }

    public async Task<string> AddItemAsync(string playFabId, string itemId, string itemClass, string source)
    {
        var instanceId = Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        await using var connection = await db.OpenAsync();
        await connection.Command(
                """
                INSERT INTO Inventory (ItemInstanceId, PlayFabId, ItemId, ItemClass, Source, GrantedAt)
                VALUES ($instance, $id, $item, $class, $source, $now)
                """,
                ("$instance", instanceId), ("$id", playFabId), ("$item", itemId), ("$class", itemClass),
                ("$source", source), ("$now", DateTimeOffset.UtcNow.ToString("O")))
            .ExecuteNonQueryAsync();
        return instanceId;
    }

    public async Task<List<InventoryItem>> GetInventoryAsync(string playFabId)
    {
        var items = new List<InventoryItem>();
        await using var connection = await db.OpenAsync();
        await using var reader = await connection
            .Command("SELECT ItemInstanceId, ItemId, ItemClass FROM Inventory WHERE PlayFabId = $id ORDER BY GrantedAt", ("$id", playFabId))
            .ExecuteReaderAsync();
        while (await reader.ReadAsync())
            items.Add(new InventoryItem(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        return items;
    }
}
