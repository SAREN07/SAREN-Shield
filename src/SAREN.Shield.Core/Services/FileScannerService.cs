
using System.Diagnostics;
using SAREN.Shield.Core.Models;

namespace SAREN.Shield.Core.Services;

public sealed class FileScannerService
{
    public ScanResult Scan(
    string rootPath,
    CancellationToken cancellationToken = default,
    Action<long>? reportProgress = null,
    Action<ScannedFile>? onFileDiscovered = null)
    {
        var timer = Stopwatch.StartNew();
        var result = new ScanResult();

        var root = new DirectoryInfo(rootPath);

        if (!root.Exists)
        {
            throw new DirectoryNotFoundException(rootPath);
        }

        if ((root.Attributes & FileAttributes.ReparsePoint) != 0)
        {
            throw new IOException("Reparse roots are not supported.");
        }

        var directories = new Stack<DirectoryInfo>();
        directories.Push(root);

        var largest = new PriorityQueue<ScannedFile, long>();

        while (directories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var directory = directories.Pop();

            try
            {
                if ((directory.Attributes &
                    FileAttributes.ReparsePoint) != 0)
                {
                    result.SkippedEntries++;
                    continue;
                }

                result.TotalDirectories++;

                foreach (var entry in
                    directory.EnumerateFileSystemInfos())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        if ((entry.Attributes &
                            FileAttributes.ReparsePoint) != 0)
                        {
                            result.SkippedEntries++;
                            continue;
                        }

                        if (entry is DirectoryInfo subdirectory)
                        {
                            directories.Push(subdirectory);
                        }
                        else if (entry is FileInfo file)
                        {
                            long size = file.Length;

                            result.TotalFiles++;
                            result.TotalBytes += size;

                            var scannedFile = new ScannedFile(
                                file.FullName,
                                size,
                                file.LastWriteTimeUtc
                            );
                            onFileDiscovered?.Invoke(scannedFile);

                            largest.Enqueue(scannedFile, size);

                            if (largest.Count > 20)
                            {
                                largest.Dequeue();
                            }

                            if (result.TotalFiles % 10000 == 0)
                            {
                                reportProgress?.Invoke(
                                    result.TotalFiles);
                            }
                        }
                    }
                    catch (Exception ex) when (
                        ex is IOException or
                        UnauthorizedAccessException)
                    {
                        result.AccessErrors++;
                    }
                }
            }
            catch (Exception ex) when (
                ex is IOException or
                UnauthorizedAccessException)
            {
                result.AccessErrors++;
            }
        }

        result.LargestFiles.AddRange(
            largest.UnorderedItems
                .Select(item => item.Element)
                .OrderByDescending(file => file.SizeBytes)
        );

        timer.Stop();
        result.Duration = timer.Elapsed;

        return result;
    }
}
