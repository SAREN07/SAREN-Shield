
using SAREN.Shield.Core.Models;
using SAREN.Shield.Core.Services;
using Xunit;

namespace SAREN.Shield.Tests;

public sealed class FileClassificationTests
{
    private readonly FileClassificationService _service = new();

    [Theory]
    [InlineData(@"C:\TestFiles\example.dll",
        FileCategory.Application)]
    [InlineData(@"C:\TestFiles\document.pdf",
        FileCategory.Personal)]
    [InlineData(@"C:\TestFiles\video.mp4",
        FileCategory.Personal)]
    [InlineData(@"C:\TestFiles\unknown.xyz",
        FileCategory.Unknown)]
    public void Classify_ReturnsExpectedCategory(
        string path,
        FileCategory expected)
    {
        var file = new ScannedFile(
            path, 1024, DateTime.UtcNow);

        var result = _service.Classify(file);

        Assert.Equal(expected, result.Category);
        Assert.False(result.CanDelete);
    }

    [Fact]
    public void WindowsFile_IsProtected()
    {
        string windows = Environment.GetFolderPath(
            Environment.SpecialFolder.Windows);

        var file = new ScannedFile(
            Path.Combine(windows, "example.txt"),
            1024,
            DateTime.UtcNow);

        var result = _service.Classify(file);

        Assert.Equal(
            FileCategory.ProtectedSystem,
            result.Category);

        Assert.False(result.CanDelete);
    }
}
