using Microsoft.Data.Sqlite;

namespace MockPlayFab.Server.Storage;

/// <summary>SQLite stands in for the Azure SQL database behind the real backend.</summary>
public sealed class Db(string connectionString)
{
    public string ConnectionString { get; } = connectionString;

    public static Db FromConfiguration(IConfiguration configuration, IHostEnvironment environment)
    {
        var path = configuration["Storage:Path"] ?? "data/penaltypals.db";
        if (!Path.IsPathRooted(path))
            path = Path.Combine(environment.ContentRootPath, path);

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        return new Db(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
    }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();
        return connection;
    }

    public async Task<SqliteConnection> OpenAsync()
    {
        var connection = new SqliteConnection(ConnectionString);
        await connection.OpenAsync();
        return connection;
    }

    public void Migrate() => SchemaMigrator.Run(this);
}

internal static class SqliteExtensions
{
    public static SqliteCommand Command(this SqliteConnection connection, string sql, params (string Name, object? Value)[] parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
            command.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return command;
    }
}
