using SAREN.Shield.Core.Infrastructure;
using Microsoft.Data.Sqlite;
using SAREN.Shield.Core.Services;

const double BytesPerGiB = 1024d * 1024 * 1024;

Console.WriteLine("================================");
Console.WriteLine("      SAREN SHIELD v0.0.1");
Console.WriteLine("       Storage Analyzer");
Console.WriteLine("================================");

var service = new DiskInformationService();

try
{
    var disk = service.GetDiskInformation(@"C:\");

    Console.WriteLine($"\nDrive       : {disk.Name}");
    Console.WriteLine($"File System : {disk.FileSystem}");

    Console.WriteLine(
        $"Total Space : {disk.TotalBytes / BytesPerGiB:F2} GiB");

    Console.WriteLine(
        $"Used Space  : {disk.UsedBytes / BytesPerGiB:F2} GiB");

    Console.WriteLine(
        $"Free Space  : {disk.FreeBytes / BytesPerGiB:F2} GiB");

    Console.WriteLine(
        $"Available   : {disk.AvailableBytes / BytesPerGiB:F2} GiB");

    Console.WriteLine(
        $"Disk Usage  : {disk.UsagePercentage:F2}%");

    Console.WriteLine("\nStatus: Analysis completed.");
    Console.WriteLine("Mode: Read-only");
}
catch (Exception ex) when (
    ex is IOException or UnauthorizedAccessException
    or ArgumentException)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Environment.ExitCode = 1;
}


if (Environment.ExitCode != 0)
{
    return;
}

Console.WriteLine("\n===== FILE SYSTEM SCANNER =====");

Console.Write("Enter folder path to scan: ");
var target = Console.ReadLine()?.Trim();

if (string.IsNullOrWhiteSpace(target))
{
    Console.WriteLine("No scan requested.");
    return;
}

using var cancellation = new CancellationTokenSource();

Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var database = new InventoryDatabase();
var inventory = new FileInventoryService(database);

Console.WriteLine("\nScanning...");
Console.WriteLine("Press Ctrl+C to cancel.");

try
{
    var (scanId, indexedFiles, result) =
    inventory.CreateInventory(
        target,
        cancellation.Token,
        count => Console.WriteLine(
            $"Scanned {count:N0} files..."));

    Console.WriteLine($"\nScan ID: {scanId}");
    Console.WriteLine($"Indexed files: {indexedFiles:N0}");
    Console.WriteLine($"Database: {database.DatabasePath}");

    Console.WriteLine("\n===== SCAN RESULTS =====");

    Console.WriteLine($"Files       : {result.TotalFiles:N0}");
    Console.WriteLine($"Directories : {result.TotalDirectories:N0}");
    Console.WriteLine($"Size        : {result.TotalBytes / BytesPerGiB:F2} GiB");
    Console.WriteLine($"Skipped     : {result.SkippedEntries:N0}");
    Console.WriteLine($"Errors      : {result.AccessErrors:N0}");
    Console.WriteLine($"Duration    : {result.Duration.TotalSeconds:F2}s");

    Console.WriteLine("\n===== TOP 20 LARGEST FILES =====");


    var classifier = new FileClassificationService();

    foreach (var file in result.LargestFiles)
    {
        var classification = classifier.Classify(file);

        Console.WriteLine("--------------------------------");

        Console.WriteLine($"File: {file.FullPath}");

        Console.WriteLine(
            $"Size: {file.SizeBytes / (1024d * 1024):F2} MiB");

        Console.WriteLine(
            $"Category: {classification.Category}");

        Console.WriteLine(
            $"Reason: {classification.Reason}");

        Console.WriteLine(
            $"Deletion allowed: {classification.CanDelete}");
    }


    Console.WriteLine("\nScan completed in read-only mode.");
}
catch (OperationCanceledException)
{
    Console.WriteLine("\nScan cancelled by user.");
}
catch (Exception ex) when (
    ex is IOException or UnauthorizedAccessException
    or ArgumentException or SqliteException)
{
    Console.Error.WriteLine(
    $"Scan failed [{ex.GetType().Name}]: {ex.Message}");

Console.Error.WriteLine(
    $"Target path: '{target}'");
    Environment.ExitCode = 1;
}
