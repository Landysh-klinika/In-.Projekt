namespace HandMouse.Core.Explorer;

public enum FileKind
{
    Folder,
    Document,
    Image,
    Video,
    Audio,
}

/// <summary>A folder or a supported file shown in the explorer.</summary>
public sealed record ExplorerEntry(string Name, string FullPath, FileKind Kind, long Size, DateTime Modified)
{
    public bool IsFolder => Kind == FileKind.Folder;

    public string Extension => IsFolder ? "" : Path.GetExtension(Name).ToLowerInvariant();
}

/// <summary>Supported formats (REQ §3.1).</summary>
public static class SupportedFormats
{
    private static readonly Dictionary<string, FileKind> ByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = FileKind.Document,
        [".docx"] = FileKind.Document,
        [".jpg"] = FileKind.Image,
        [".jpeg"] = FileKind.Image,
        [".png"] = FileKind.Image,
        [".mp4"] = FileKind.Video,
        [".mp3"] = FileKind.Audio, // optional (REQ §3.1)
        [".wav"] = FileKind.Audio,
    };

    public static FileKind? KindOf(string fileName) =>
        ByExtension.TryGetValue(Path.GetExtension(fileName), out var kind) ? kind : null;
}

/// <summary>Folder listing; abstract so the explorer logic is tested without a real disk.</summary>
public interface IFileSystem
{
    /// <summary>Subfolders and supported files, hidden / system items skipped.</summary>
    /// <exception cref="UnauthorizedAccessException">No access to the folder.</exception>
    /// <exception cref="DirectoryNotFoundException">The folder does not exist (any more).</exception>
    IReadOnlyList<ExplorerEntry> List(string folder);

    bool FolderExists(string folder);
}

public sealed class PhysicalFileSystem : IFileSystem
{
    private static readonly EnumerationOptions Options = new()
    {
        IgnoreInaccessible = true,
        AttributesToSkip = FileAttributes.Hidden | FileAttributes.System,
        RecurseSubdirectories = false,
    };

    public IReadOnlyList<ExplorerEntry> List(string folder)
    {
        var dir = new DirectoryInfo(folder);
        if (!dir.Exists)
            throw new DirectoryNotFoundException(folder);
        // EnumerateFileSystemInfos throws UnauthorizedAccessException for the folder itself.
        var result = new List<ExplorerEntry>();
        foreach (var info in dir.EnumerateFileSystemInfos("*", Options))
        {
            if (info is DirectoryInfo d)
            {
                result.Add(new ExplorerEntry(d.Name, d.FullName, FileKind.Folder, 0, d.LastWriteTime));
            }
            else if (info is FileInfo f && SupportedFormats.KindOf(f.Name) is { } kind)
            {
                result.Add(new ExplorerEntry(f.Name, f.FullName, kind, f.Length, f.LastWriteTime));
            }
        }

        return result;
    }

    public bool FolderExists(string folder) => Directory.Exists(folder);
}
