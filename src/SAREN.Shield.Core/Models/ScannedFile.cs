
namespace SAREN.Shield.Core.Models;

public sealed record ScannedFile(
    string FullPath,
    long SizeBytes,
    DateTime LastModifiedUtc
);
