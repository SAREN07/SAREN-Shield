
using Microsoft.Data.Sqlite;
using SAREN.Shield.Core.Infrastructure;
using SAREN.Shield.Core.Models;

namespace SAREN.Shield.Core.Services;

public sealed class FileInventoryService
{
    private readonly InventoryDatabase _database;

    public FileInventoryService(InventoryDatabase database)
    {
        _database = database;
    }

    public (long ScanId, long IndexedFiles, ScanResult Result)
        CreateInventory(
            string rootPath,
            CancellationToken cancellationToken = default,
            Action<long>? reportProgress = null)
    {
        _database.Initialize();

        using var connection = _database.OpenConnection();

        long scanId;

        using (var session = connection.CreateCommand())
        {
            session.CommandText = """
                INSERT INTO ScanSessions
                    (RootPath, StartedUtc, Status)
                VALUES ($root, $started, 'Running');

                SELECT last_insert_rowid();
                """;

            session.Parameters.AddWithValue(
                "$root", Path.GetFullPath(rootPath));

            session.Parameters.AddWithValue(
                "$started", DateTime.UtcNow.ToString("O"));

            scanId = Convert.ToInt64(
                session.ExecuteScalar());
        }

        long indexedFiles = 0;

        var scanner = new FileScannerService();
        var classifier = new FileClassificationService();

        try
        {
            using var transaction =
                connection.BeginTransaction();

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;

            insert.CommandText = """
                INSERT INTO FileInventory (
                    ScanId,
                    FullPath,
                    SizeBytes,
                    LastModifiedUtc,
                    Category,
                    Reason
                )
                VALUES (
                    $scan,
                    $path,
                    $size,
                    $modified,
                    $category,
                    $reason
                );
                """;

            insert.Parameters.AddWithValue("$scan", scanId);

            var pathParameter =
                insert.Parameters.Add("$path", SqliteType.Text);

            var sizeParameter =
                insert.Parameters.Add("$size", SqliteType.Integer);

            var modifiedParameter =
                insert.Parameters.Add("$modified", SqliteType.Text);

            var categoryParameter =
                insert.Parameters.Add("$category", SqliteType.Text);

            var reasonParameter =
                insert.Parameters.Add("$reason", SqliteType.Text);

            var result = scanner.Scan(
                rootPath,
                cancellationToken,
                reportProgress,
                file =>
                {
                    // Do not index our own live database.
                    string path = file.FullPath;

                    if (path.Equals(
                            _database.DatabasePath,
                            StringComparison.OrdinalIgnoreCase)
                        || path.Equals(
                            _database.DatabasePath + "-wal",
                            StringComparison.OrdinalIgnoreCase)
                        || path.Equals(
                            _database.DatabasePath + "-shm",
                            StringComparison.OrdinalIgnoreCase)
                        || path.Equals(
                            _database.DatabasePath + "-journal",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return;
                    }

                    var classification =
                        classifier.Classify(file);

                    pathParameter.Value = file.FullPath;
                    sizeParameter.Value = file.SizeBytes;

                    modifiedParameter.Value =
                        file.LastModifiedUtc.ToString("O");

                    categoryParameter.Value =
                        classification.Category.ToString();

                    reasonParameter.Value =
                        classification.Reason;

                    insert.ExecuteNonQuery();

                    indexedFiles++;
                });

            cancellationToken.ThrowIfCancellationRequested();

            using var finish = connection.CreateCommand();
            finish.Transaction = transaction;

            finish.CommandText = """
                UPDATE ScanSessions
                SET CompletedUtc = $completed,
                    Status = $status
                WHERE Id = $id;
                """;

            finish.Parameters.AddWithValue(
                "$completed", DateTime.UtcNow.ToString("O"));

            finish.Parameters.AddWithValue(
                "$status",
                result.AccessErrors > 0 ||
                result.SkippedEntries > 0
                    ? "CompletedWithSkips"
                    : "Completed");

            finish.Parameters.AddWithValue("$id", scanId);

            finish.ExecuteNonQuery();

            transaction.Commit();

            return (scanId, indexedFiles, result);
        }
        catch (Exception ex)
        {
            using var failure = connection.CreateCommand();

            failure.CommandText = """
                UPDATE ScanSessions
                SET Status = $status,
                    CompletedUtc = $completed
                WHERE Id = $id;
                """;

            failure.Parameters.AddWithValue(
                "$status",
                ex is OperationCanceledException
                    ? "Cancelled"
                    : "Failed");

            failure.Parameters.AddWithValue(
                "$completed", DateTime.UtcNow.ToString("O"));

            failure.Parameters.AddWithValue("$id", scanId);

            try
            {
                failure.ExecuteNonQuery();
            }
            catch (SqliteException)
            {
                // Preserve the original failure.
            }

            throw;
        }
    }
}
