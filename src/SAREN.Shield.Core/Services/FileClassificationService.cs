
using SAREN.Shield.Core.Models;

namespace SAREN.Shield.Core.Services;

public sealed class FileClassificationService
{
    private static readonly HashSet<string> PersonalExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".docx", ".doc", ".xlsx",
            ".pptx", ".txt", ".jpg", ".jpeg",
            ".png", ".mp4", ".mov", ".mp3",
            ".wav", ".psd", ".prproj", ".cs",
            ".py", ".js", ".ts", ".cpp"
        };

    private static readonly HashSet<string> ApplicationExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".dll", ".sys", ".msi",
            ".ocx", ".drv"
        };

    private static bool IsWithin(string path, string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            return false;

        root = Path.TrimEndingDirectorySeparator(
            Path.GetFullPath(root));

        return path.Equals(
                   root, StringComparison.OrdinalIgnoreCase)
            || path.StartsWith(
                   root + Path.DirectorySeparatorChar,
                   StringComparison.OrdinalIgnoreCase);
    }

    public FileClassification Classify(ScannedFile file)
    {
        string path = Path.GetFullPath(file.FullPath);
        string extension = Path.GetExtension(path);

        string windows = Environment.GetFolderPath(
            Environment.SpecialFolder.Windows);

        string programFiles = Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFiles);

        string programFilesX86 = Environment.GetFolderPath(
            Environment.SpecialFolder.ProgramFilesX86);

        string programData = Environment.GetFolderPath(
            Environment.SpecialFolder.CommonApplicationData);

        if (IsWithin(path, windows))
        {
            return new FileClassification(
                FileCategory.ProtectedSystem,
                "Located inside the Windows directory.");
        }

        if (IsWithin(path, programFiles) ||
            IsWithin(path, programFilesX86) ||
            IsWithin(path, programData))
        {
            return new FileClassification(
                FileCategory.Application,
                "Located inside an application directory.");
        }

        if (ApplicationExtensions.Contains(extension))
        {
            return new FileClassification(
                FileCategory.Application,
                "Executable or application library extension.");
        }

        if (IsWithin(path, Path.GetTempPath()))
        {
            return new FileClassification(
                FileCategory.TemporaryCandidate,
                "Located inside the current temporary directory.");
        }

        if (PersonalExtensions.Contains(extension))
        {
            return new FileClassification(
                FileCategory.Personal,
                "Extension associated with personal or project files.");
        }

        return new FileClassification(
            FileCategory.Unknown,
            "Insufficient evidence to determine file purpose.");
    }
}
