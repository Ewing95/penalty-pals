using System.Security.Cryptography;

namespace MockPlayFab.Server.Storage;

public sealed class PlayerRepository(Db db)
{
    public async Task<(string PlayFabId, bool NewlyCreated)?> FindOrCreateAsync(string customId, bool createAccount)
    {
        await using var connection = await db.OpenAsync();
        var existing = (string?)await connection
            .Command("SELECT PlayFabId FROM Players WHERE CustomId = $customId", ("$customId", customId))
            .ExecuteScalarAsync();
        if (existing is not null)
            return (existing, false);
        if (!createAccount)
            return null;

        var playFabId = Convert.ToHexString(RandomNumberGenerator.GetBytes(8));
        await connection.Command(
                "INSERT INTO Players (PlayFabId, CustomId, CreatedAt) VALUES ($id, $customId, $now)",
                ("$id", playFabId), ("$customId", customId), ("$now", DateTimeOffset.UtcNow.ToString("O")))
            .ExecuteNonQueryAsync();
        return (playFabId, true);
    }

    public async Task<(string CustomId, DateTimeOffset CreatedAt)?> FindAsync(string playFabId)
    {
        await using var connection = await db.OpenAsync();
        await using var reader = await connection
            .Command("SELECT CustomId, CreatedAt FROM Players WHERE PlayFabId = $id", ("$id", playFabId))
            .ExecuteReaderAsync();
        return await reader.ReadAsync()
            ? (reader.GetString(0), DateTimeOffset.Parse(reader.GetString(1)))
            : null;
    }

    public async Task RecordClientVersionAsync(string playFabId, string? clientVersion)
    {
        await using var connection = await db.OpenAsync();
        await connection.Command(
                "UPDATE Players SET LastClientVersion = $version WHERE PlayFabId = $id",
                ("$version", clientVersion), ("$id", playFabId))
            .ExecuteNonQueryAsync();
    }

    public async Task<string> CreateSessionAsync(string playFabId)
    {
        var ticket = $"{playFabId}-{Guid.NewGuid():N}";
        await using var connection = await db.OpenAsync();
        await connection.Command(
                "INSERT INTO Sessions (Ticket, PlayFabId, CreatedAt) VALUES ($ticket, $id, $now)",
                ("$ticket", ticket), ("$id", playFabId), ("$now", DateTimeOffset.UtcNow.ToString("O")))
            .ExecuteNonQueryAsync();
        return ticket;
    }

    public async Task<string?> FindBySessionAsync(string ticket)
    {
        await using var connection = await db.OpenAsync();
        return (string?)await connection
            .Command("SELECT PlayFabId FROM Sessions WHERE Ticket = $ticket", ("$ticket", ticket))
            .ExecuteScalarAsync();
    }
}
