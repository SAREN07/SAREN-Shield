
using SAREN.Shield.Core.Services;
using Xunit;

namespace SAREN.Shield.Tests;

public sealed class FileScannerTests : IDisposable
{
    private readonly string _testDirectory;

    public FileScannerTests()
    {
        _testDirectory = Path.Combine(
            Path.GetTempPath(),
            $"SarenShieldTests-{Guid.NewGuid():N}");

        Directory.CreateDirectory(_testDirectory);
    }

    [Fact]
    public void Scan_CountsFilesAndBytesCorrectly()
    {
        File.WriteAllBytes(
            Path.Combine(_testDirectory, "first.bin"),
            new byte[100]);

        string subdirectory = Path.Combine(
            _testDirectory, "Nested");

        Directory.CreateDirectory(subdirectory);

        File.WriteAllBytes(
            Path.Combine(subdirectory, "second.bin"),
            new byte[200]);

        var scanner = new FileScannerService();
        var result = scanner.Scan(_testDirectory);

        Assert.Equal(2L, result.TotalFiles);
        Assert.Equal(2L, result.TotalDirectories);
        Assert.Equal(300L, result.TotalBytes);
        Assert.Equal(0L, result.AccessErrors);

        Assert.Equal(
            200L, result.LargestFiles[0].SizeBytes);

        Assert.Equal(
            100L, result.LargestFiles[1].SizeBytes);
    }

    [Fact]
    public void Scan_HandlesEmptyDirectory()
    {
        var scanner = new FileScannerService();
        var result = scanner.Scan(_testDirectory);

        Assert.Equal(0L, result.TotalFiles);
        Assert.Equal(0L, result.TotalBytes);
        Assert.Empty(result.LargestFiles);
    }

    [Fact]
    public void Scan_RespectsCancellation()
    {
        using var cancellation =
            new CancellationTokenSource();

        cancellation.Cancel();

        var scanner = new FileScannerService();

        Assert.Throws<OperationCanceledException>(() =>
            scanner.Scan(
                _testDirectory,
                cancellation.Token));
    }

    public void Dispose()
    {
        Directory.Delete(
            _testDirectory, recursive: true);
    }
}
