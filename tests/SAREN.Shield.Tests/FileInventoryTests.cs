
using SAREN.Shield.Core.Infrastructure;
using SAREN.Shield.Core.Services;
using Xunit;

namespace SAREN.Shield.Tests;

public sealed class FileInventoryTests
{
    [Fact]
    public void CreateInventory_StoresDiscoveredFiles()
    {
        string root = Path.Combine(
            Path.GetTempPath(),
            $"SarenInventoryTest-{Guid.NewGuid():N}");

        string files = Path.Combine(root, "Files");

        Directory.CreateDirectory(files);

        try
        {
            File.WriteAllBytes(
                Path.Combine(files, "first.bin"),
                new byte[100]);

            File.WriteAllBytes(
                Path.Combine(files, "second.bin"),
                new byte[200]);

            var database = new InventoryDatabase(
                Path.Combine(root, "inventory.db"));

            var service = new FileInventoryService(database);

            var (scanId, indexedFiles, result) =
                service.CreateInventory(files);

            Assert.Equal(2L, indexedFiles);
            Assert.Equal(2L, result.TotalFiles);
            Assert.Equal(300L, result.TotalBytes);

            using var connection = database.OpenConnection();
            using var command = connection.CreateCommand();

            command.CommandText = """
                SELECT COUNT(*)
                FROM FileInventory
                WHERE ScanId = $id;
                """;

            command.Parameters.AddWithValue("$id", scanId);

            long count = Convert.ToInt64(
                command.ExecuteScalar());

            Assert.Equal(2L, count);

            command.CommandText = """
                SELECT Status
                FROM ScanSessions
                WHERE Id = $id;
                """;

            Assert.Equal(
                "Completed",
                Convert.ToString(command.ExecuteScalar()));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
