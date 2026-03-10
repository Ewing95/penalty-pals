namespace MockPlayFab.Server.Storage;

/// <summary>One row per claimed reward. Added in 2.4 for event rewards.</summary>
public sealed class ClaimLedger(Db db)
{
    public async Task<string?> TryRecordAsync(string playFabId, string claimKey, string grantsJson)
    {
        await using var connection = await db.OpenAsync();
        var inserted = await connection.Command(
                """
                INSERT OR IGNORE INTO ClaimLedger (PlayFabId, ClaimKey, GrantsJson, CreatedAt)
                VALUES ($id, $key, $grants, $now)
                """,
                ("$id", playFabId), ("$key", claimKey), ("$grants", grantsJson), ("$now", DateTimeOffset.UtcNow.ToString("O")))
            .ExecuteNonQueryAsync();
        if (inserted == 1)
            return null;

        return (string?)await connection
            .Command("SELECT GrantsJson FROM ClaimLedger WHERE PlayFabId = $id AND ClaimKey = $key", ("$id", playFabId), ("$key", claimKey))
            .ExecuteScalarAsync();
    }
}
