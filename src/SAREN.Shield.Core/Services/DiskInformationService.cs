
using System.IO;
using SAREN.Shield.Core.Models;

namespace SAREN.Shield.Core.Services;

public sealed class DiskInformationService
{
    public DiskInformation GetDiskInformation(string driveName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(driveName);

        var drive = new DriveInfo(driveName);

        if (!drive.IsReady)
        {
            throw new IOException(
                $"Drive {driveName} is not ready.");
        }

        return new DiskInformation(
            drive.Name,
            drive.DriveFormat,
            drive.TotalSize,
            drive.TotalFreeSpace,
            drive.AvailableFreeSpace
        );
    }
}
