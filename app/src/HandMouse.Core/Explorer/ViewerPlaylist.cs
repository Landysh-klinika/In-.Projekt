namespace HandMouse.Core.Explorer;

/// <summary>
/// Files of the folder a file was opened from, in the explorer's order: swipes in the viewer go to
/// the previous / next file (REQ §2.3, §3.3, §3.4). No wrap-around, like the explorer.
/// </summary>
public sealed class ViewerPlaylist
{
    private readonly IReadOnlyList<ExplorerEntry> _files;

    public ViewerPlaylist(IReadOnlyList<ExplorerEntry> files, ExplorerEntry start)
    {
        _files = files;
        Index = Math.Max(0, files.ToList().FindIndex(f => f.FullPath == start.FullPath));
    }

    public int Index { get; private set; }

    public int Count => _files.Count;

    public ExplorerEntry Current => _files[Index];

    public bool Next()
    {
        if (Index >= _files.Count - 1)
            return false;
        Index++;
        return true;
    }

    public bool Previous()
    {
        if (Index <= 0)
            return false;
        Index--;
        return true;
    }
}
