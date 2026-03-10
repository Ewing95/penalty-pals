namespace MockPlayFab.Server.Storage;

internal static class SchemaMigrator
{
    // Append only. Each entry runs once, in order, and bumps PRAGMA user_version.
    private static readonly string[] Migrations =
    [
        // 1: launch
        """
        CREATE TABLE Players (
            PlayFabId   TEXT PRIMARY KEY,
            CustomId    TEXT NOT NULL UNIQUE,
            CreatedAt   TEXT NOT NULL
        );
        CREATE TABLE Sessions (
            Ticket      TEXT PRIMARY KEY,
            PlayFabId   TEXT NOT NULL,
            CreatedAt   TEXT NOT NULL
        );
        CREATE TABLE UserData (
            PlayFabId   TEXT NOT NULL,
            Key         TEXT NOT NULL,
            Value       TEXT NOT NULL,
            LastUpdated TEXT NOT NULL,
            PRIMARY KEY (PlayFabId, Key)
        );
        CREATE TABLE Currency (
            PlayFabId   TEXT NOT NULL,
            Code        TEXT NOT NULL,
            Amount      INTEGER NOT NULL,
            PRIMARY KEY (PlayFabId, Code)
        );
        CREATE TABLE Inventory (
            ItemInstanceId TEXT PRIMARY KEY,
            PlayFabId      TEXT NOT NULL,
            ItemId         TEXT NOT NULL,
            ItemClass      TEXT NOT NULL,
            Source         TEXT NOT NULL,
            GrantedAt      TEXT NOT NULL
        );
        CREATE INDEX IX_Inventory_PlayFabId ON Inventory (PlayFabId);
        """,

        // 2: 2.4, analytics asked for the last client version per player
        "ALTER TABLE Players ADD COLUMN LastClientVersion TEXT;",

        // 3: 2.4, claim ledger for event rewards
        """
        CREATE TABLE ClaimLedger (
            PlayFabId   TEXT NOT NULL,
            ClaimKey    TEXT NOT NULL,
            GrantsJson  TEXT NOT NULL,
            CreatedAt   TEXT NOT NULL,
            PRIMARY KEY (PlayFabId, ClaimKey)
        );
        """,
    ];

    public static void Run(Db db)
    {
        using var connection = db.Open();
        connection.Command("PRAGMA journal_mode=WAL;").ExecuteNonQuery();

        var current = Convert.ToInt32(connection.Command("PRAGMA user_version;").ExecuteScalar());
        for (var i = current; i < Migrations.Length; i++)
        {
            using var transaction = connection.BeginTransaction();
            var migrate = connection.Command(Migrations[i]);
            migrate.Transaction = transaction;
            migrate.ExecuteNonQuery();

            var bump = connection.Command($"PRAGMA user_version = {i + 1};");
            bump.Transaction = transaction;
            bump.ExecuteNonQuery();

            transaction.Commit();
        }
    }
}
