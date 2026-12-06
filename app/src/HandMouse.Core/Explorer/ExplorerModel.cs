using System.Globalization;

namespace HandMouse.Core.Explorer;

public enum ExplorerView
{
    Grid,
    List,
}

public enum ExplorerSort
{
    Name,
    Modified,
    Type,
    Size,
}

public enum ExplorerFilter
{
    All,
    Documents,
    Images,
    Video,
    Audio,
}

/// <summary>Why the explorer shows a message instead of / next to the list (REQ §2.3).</summary>
public enum ExplorerNotice
{
    None,

    /// <summary>The folder has no supported files ("No supported files").</summary>
    Empty,

    /// <summary>Opening a folder failed: no access. Selection stays where it was.</summary>
    AccessDenied,

    /// <summary>Dislike in the start folder: nothing happens, a short hint is shown.</summary>
    RootReached,

    /// <summary>The folder disappeared; the explorer moved to the nearest existing parent.</summary>
    FolderGone,
}

/// <summary>Result of "open" (like / Enter).</summary>
public abstract record OpenResult
{
    public sealed record EnteredFolder(string Path) : OpenResult;

    public sealed record OpenFile(ExplorerEntry File) : OpenResult;

    public sealed record Failed(ExplorerNotice Reason) : OpenResult;

    public sealed record Nothing : OpenResult;
}

/// <summary>
/// File explorer state and gesture / keyboard navigation (REQ §2.1–2.3), UI-independent.
/// The start folder is the navigation root: "up" never goes above it.
/// </summary>
public sealed class ExplorerModel(IFileSystem fs)
{
    /// <summary>Up / down in list mode moves by this many items (REQ §2.1).</summary>
    public const int ListStep = 10;

    private IReadOnlyList<ExplorerEntry> _all = [];

    public string Root { get; private set; } = "";

    public string CurrentFolder { get; private set; } = "";

    public IReadOnlyList<ExplorerEntry> Entries { get; private set; } = [];

    public int SelectedIndex { get; private set; } = -1;

    public ExplorerEntry? Selected => SelectedIndex >= 0 && SelectedIndex < Entries.Count ? Entries[SelectedIndex] : null;

    public ExplorerView View { get; set; } = ExplorerView.Grid;

    public ExplorerSort Sort { get; private set; } = ExplorerSort.Name;

    public ExplorerFilter Filter { get; private set; } = ExplorerFilter.All;

    /// <summary>Items per row in grid mode; set by the view from its width.</summary>
    public int Columns { get; set; } = 1;

    /// <summary>The last notice; <see cref="ExplorerNotice.None"/> after a successful action.</summary>
    public ExplorerNotice Notice { get; private set; }

    public bool IsAtRoot => PathEquals(CurrentFolder, Root);

    /// <summary>Path relative to the root for display, e.g. <c>Pictures › 2024 › Trip</c>.</summary>
    public IReadOnlyList<string> Breadcrumbs
    {
        get
        {
            var parts = new List<string> { Path.GetFileName(Root.TrimEnd(Path.DirectorySeparatorChar)) is { Length: > 0 } r ? r : Root };
            var relative = Path.GetRelativePath(Root, CurrentFolder);
            if (relative != ".")
                parts.AddRange(relative.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries));
            return parts;
        }
    }

    public event Action? Changed;

    /// <summary>Opens the root folder (start or settings change). Falls back to an empty list on errors.</summary>
    public void Start(string root, ExplorerSort sort, ExplorerFilter filter, ExplorerView view)
    {
        Root = Path.GetFullPath(root);
        Sort = sort;
        Filter = filter;
        View = view;
        if (!TryLoad(Root, select: null, out var error))
        {
            CurrentFolder = Root;
            _all = [];
            Apply(null);
            Notice = error;
        }

        Changed?.Invoke();
    }

    public void MoveLeft() => Select(SelectedIndex - 1);

    public void MoveRight() => Select(SelectedIndex + 1);

    public void MoveUp() => MoveVertical(-1);

    public void MoveDown() => MoveVertical(+1);

    public void MoveTo(int index) => Select(index);

    private void MoveVertical(int direction)
    {
        if (Entries.Count == 0)
            return;
        if (View == ExplorerView.List)
        {
            Select(Math.Clamp(SelectedIndex + direction * ListStep, 0, Entries.Count - 1));
            return;
        }

        var cols = Math.Max(1, Columns);
        var target = SelectedIndex + direction * cols;
        if (target < 0)
            return; // first row: stays
        if (target >= Entries.Count)
        {
            // like Windows Explorer: from a row above the last one go to the last item, else stay
            var lastRow = (Entries.Count - 1) / cols;
            if (SelectedIndex / cols < lastRow)
                Select(Entries.Count - 1);
            return;
        }

        Select(target);
    }

    private void Select(int index)
    {
        Notice = Entries.Count == 0 ? ExplorerNotice.Empty : ExplorerNotice.None;
        if (index < 0 || index >= Entries.Count || index == SelectedIndex)
        {
            Changed?.Invoke(); // no wrap-around: the selection stays (REQ §2.3)
            return;
        }

        SelectedIndex = index;
        Changed?.Invoke();
    }

    /// <summary>Like / Enter: enter the selected folder or open the selected file.</summary>
    public OpenResult Open()
    {
        var entry = Selected;
        if (entry is null)
            return new OpenResult.Nothing();
        if (!entry.IsFolder)
            return new OpenResult.OpenFile(entry);

        if (!TryLoad(entry.FullPath, select: null, out var error))
        {
            Notice = error == ExplorerNotice.FolderGone ? ExplorerNotice.FolderGone : ExplorerNotice.AccessDenied;
            if (error == ExplorerNotice.FolderGone)
                Refresh();
            Changed?.Invoke();
            return new OpenResult.Failed(Notice);
        }

        Changed?.Invoke();
        return new OpenResult.EnteredFolder(CurrentFolder);
    }

    /// <summary>
    /// Dislike / Backspace: go to the parent folder, selecting the folder we came from
    /// (or the first item if it was deleted / renamed). Does nothing in the root.
    /// </summary>
    public bool GoUp()
    {
        if (IsAtRoot)
        {
            Notice = ExplorerNotice.RootReached;
            Changed?.Invoke();
            return false;
        }

        var cameFrom = CurrentFolder;
        var parent = Path.GetDirectoryName(CurrentFolder.TrimEnd(Path.DirectorySeparatorChar)) ?? Root;
        if (!IsInsideRoot(parent))
            parent = Root;
        while (!TryLoad(parent, select: cameFrom, out _))
        {
            if (PathEquals(parent, Root))
            {
                CurrentFolder = Root;
                _all = [];
                Apply(null);
                break;
            }

            parent = Path.GetDirectoryName(parent) ?? Root;
        }

        Changed?.Invoke();
        return true;
    }

    /// <summary>Re-reads the current folder keeping the selection (by path) when possible.</summary>
    public void Refresh()
    {
        var keep = Selected?.FullPath;
        var folder = CurrentFolder;
        var gone = false;
        while (!TryLoad(folder, select: keep, out _))
        {
            gone = true;
            if (PathEquals(folder, Root))
            {
                _all = [];
                Apply(null);
                break;
            }

            folder = Path.GetDirectoryName(folder) ?? Root; // the folder vanished: nearest existing parent
        }

        if (gone)
            Notice = ExplorerNotice.FolderGone;
        Changed?.Invoke();
    }

    /// <summary>Selects the file with this path if it is in the current list (after closing a viewer).</summary>
    public void SelectPath(string path)
    {
        var index = IndexOf(path);
        if (index >= 0)
            Select(index);
    }

    public void SetSort(ExplorerSort sort)
    {
        Sort = sort;
        Apply(Selected?.FullPath);
        Changed?.Invoke();
    }

    public void SetFilter(ExplorerFilter filter)
    {
        Filter = filter;
        Apply(Selected?.FullPath);
        Changed?.Invoke();
    }

    /// <summary>Files (not folders) of the current list, in display order: the viewer's playlist.</summary>
    public IReadOnlyList<ExplorerEntry> Files => Entries.Where(e => !e.IsFolder).ToList();

    private bool TryLoad(string folder, string? select, out ExplorerNotice error)
    {
        try
        {
            _all = fs.List(folder);
        }
        catch (UnauthorizedAccessException)
        {
            error = ExplorerNotice.AccessDenied;
            return false;
        }
        catch (Exception e) when (e is DirectoryNotFoundException or IOException)
        {
            error = ExplorerNotice.FolderGone;
            return false;
        }

        CurrentFolder = Path.GetFullPath(folder);
        Apply(select);
        error = ExplorerNotice.None;
        return true;
    }

    /// <summary>Sort + filter, then select <paramref name="select"/> (by path) or the first item.</summary>
    private void Apply(string? select)
    {
        IEnumerable<ExplorerEntry> items = _all.Where(e => e.IsFolder || Matches(e.Kind));
        var compare = StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
        var folders = items.Where(e => e.IsFolder).OrderBy(e => e.Name, compare);
        var files = items.Where(e => !e.IsFolder);
        files = Sort switch
        {
            ExplorerSort.Modified => files.OrderByDescending(e => e.Modified).ThenBy(e => e.Name, compare),
            ExplorerSort.Type => files.OrderBy(e => e.Extension, StringComparer.Ordinal).ThenBy(e => e.Name, compare),
            ExplorerSort.Size => files.OrderByDescending(e => e.Size).ThenBy(e => e.Name, compare),
            _ => files.OrderBy(e => e.Name, compare),
        };
        Entries = folders.Concat(files).ToList(); // folders first (REQ §2.1)
        var index = select is null ? -1 : IndexOf(select);
        SelectedIndex = Entries.Count == 0 ? -1 : Math.Max(0, index);
        Notice = Entries.Count == 0 ? ExplorerNotice.Empty : ExplorerNotice.None;
    }

    private bool Matches(FileKind kind) => Filter switch
    {
        ExplorerFilter.Documents => kind == FileKind.Document,
        ExplorerFilter.Images => kind == FileKind.Image,
        ExplorerFilter.Video => kind == FileKind.Video,
        ExplorerFilter.Audio => kind == FileKind.Audio,
        _ => true,
    };

    private int IndexOf(string path)
    {
        for (var i = 0; i < Entries.Count; i++)
        {
            if (PathEquals(Entries[i].FullPath, path))
                return i;
        }

        return -1;
    }

    private bool IsInsideRoot(string path)
    {
        var relative = Path.GetRelativePath(Root, path);
        return relative == "." || (!relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative));
    }

    private static bool PathEquals(string a, string b) =>
        string.Equals(
            Path.GetFullPath(a).TrimEnd(Path.DirectorySeparatorChar),
            Path.GetFullPath(b).TrimEnd(Path.DirectorySeparatorChar),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
}
