
namespace SAREN.Shield.Core.Models;

public sealed class ScanResult
{
    public long TotalFiles { get; set; }

    public long TotalDirectories { get; set; }

    public long TotalBytes { get; set; }

    public long SkippedEntries { get; set; }

    public long AccessErrors { get; set; }

    public TimeSpan Duration { get; set; }

    public List<ScannedFile> LargestFiles { get; } = new();
}
