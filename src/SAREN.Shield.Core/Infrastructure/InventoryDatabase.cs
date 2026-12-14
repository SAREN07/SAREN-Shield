
using Microsoft.Data.Sqlite;

namespace SAREN.Shield.Core.Infrastructure;

public sealed class InventoryDatabase
{
    public string DatabasePath { get; }

    public InventoryDatabase(string? databasePath = null)
    {
        DatabasePath = Path.GetFullPath(
            databasePath ?? Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "SAREN",
                "Shield",
                "inventory.db"));
    }

    public SqliteConnection OpenConnection()
    {
        string directory = Path.GetDirectoryName(
            DatabasePath)!;

        Directory.CreateDirectory(directory);

        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true,
            Pooling = false
        };

        var connection = new SqliteConnection(
            builder.ToString());

        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }

    public void Initialize()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = """
            CREATE TABLE IF NOT EXISTS ScanSessions (
                Id INTEGER PRIMARY KEY,
                RootPath TEXT NOT NULL,
                StartedUtc TEXT NOT NULL,
                CompletedUtc TEXT,
                Status TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS FileInventory (
                Id INTEGER PRIMARY KEY,
                ScanId INTEGER NOT NULL,
                FullPath TEXT NOT NULL,
                SizeBytes INTEGER NOT NULL,
                LastModifiedUtc TEXT NOT NULL,
                Category TEXT NOT NULL,
                Reason TEXT NOT NULL,
                SHA256 TEXT,
                FOREIGN KEY (ScanId)
                    REFERENCES ScanSessions(Id)
            );

            CREATE INDEX IF NOT EXISTS IX_Files_ScanSize
            ON FileInventory(ScanId, SizeBytes);

            CREATE INDEX IF NOT EXISTS IX_Files_ScanCategory
            ON FileInventory(ScanId, Category);
            """;

        command.ExecuteNonQuery();
    }
}
