
namespace SAREN.Shield.Core.Models;

public sealed record DiskInformation(
    string Name,
    string FileSystem,
    long TotalBytes,
    long FreeBytes,
    long AvailableBytes)
{
    public long UsedBytes => TotalBytes - FreeBytes;

    public double UsagePercentage =>
        TotalBytes > 0
            ? (double)UsedBytes / TotalBytes * 100
            : 0;
}
