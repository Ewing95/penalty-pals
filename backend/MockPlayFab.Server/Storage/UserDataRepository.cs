namespace MockPlayFab.Server.Storage;

public sealed record UserDataEntry(string Value, DateTimeOffset LastUpdated);

/// <summary>PlayFab's per-player read-only data: one JSON string per key.</summary>
public sealed class UserDataRepository(Db db)
{
    public async Task<UserDataEntry?> GetAsync(string playFabId, string key)
    {
        await using var connection = await db.OpenAsync();
        await using var reader = await connection
            .Command("SELECT Value, LastUpdated FROM UserData WHERE PlayFabId = $id AND Key = $key", ("$id", playFabId), ("$key", key))
            .ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? new UserDataEntry(reader.GetString(0), DateTimeOffset.Parse(reader.GetString(1)))
            : null;
    }

    public async Task<Dictionary<string, UserDataEntry>> GetManyAsync(string playFabId, IReadOnlyCollection<string>? keys)
    {
        var result = new Dictionary<string, UserDataEntry>();
        await using var connection = await db.OpenAsync();
        await using var reader = await connection
            .Command("SELECT Key, Value, LastUpdated FROM UserData WHERE PlayFabId = $id", ("$id", playFabId))
            .ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var key = reader.GetString(0);
            if (keys is { Count: > 0 } && !keys.Contains(key))
                continue;
            result[key] = new UserDataEntry(reader.GetString(1), DateTimeOffset.Parse(reader.GetString(2)));
        }
        return result;
    }

    public async Task SetAsync(string playFabId, string key, string value)
    {
        await using var connection = await db.OpenAsync();
        await connection.Command(
                """
                INSERT INTO UserData (PlayFabId, Key, Value, LastUpdated) VALUES ($id, $key, $value, $now)
                ON CONFLICT (PlayFabId, Key) DO UPDATE SET Value = excluded.Value, LastUpdated = excluded.LastUpdated
                """,
                ("$id", playFabId), ("$key", key), ("$value", value), ("$now", DateTimeOffset.UtcNow.ToString("O")))
            .ExecuteNonQueryAsync();
    }
}
