using HandMouse.Core.Explorer;

namespace HandMouse.Core.Tests;

/// <summary>Explorer navigation and the edge cases of REQ §2.3 on an in-memory file system.</summary>
public sealed class ExplorerModelTests
{
    private static readonly string Root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "hm-root"));

    private sealed class FakeFs : IFileSystem
    {
        public Dictionary<string, List<ExplorerEntry>> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);
        public HashSet<string> Denied { get; } = new(StringComparer.OrdinalIgnoreCase);

        public IReadOnlyList<ExplorerEntry> List(string folder)
        {
            folder = Path.GetFullPath(folder);
            if (Denied.Contains(folder))
                throw new UnauthorizedAccessException(folder);
            return Folders.TryGetValue(folder, out var items) ? items : throw new DirectoryNotFoundException(folder);
        }

        public bool FolderExists(string folder) => Folders.ContainsKey(Path.GetFullPath(folder));

        public string Folder(string relative, params string[] names)
        {
            var path = Path.GetFullPath(Path.Combine(Root, relative));
            var items = new List<ExplorerEntry>();
            var day = new DateTime(2026, 1, 1);
            foreach (var name in names)
            {
                var full = Path.Combine(path, name.TrimEnd('/'));
                items.Add(name.EndsWith('/')
                    ? new ExplorerEntry(name.TrimEnd('/'), full, FileKind.Folder, 0, day)
                    : new ExplorerEntry(name, full, SupportedFormats.KindOf(name)!.Value, name.Length * 100, day = day.AddDays(1)));
            }

            Folders[path] = items;
            return path;
        }
    }

    private static (ExplorerModel Model, FakeFs Fs) Make(int files = 0, ExplorerView view = ExplorerView.Grid)
    {
        var fs = new FakeFs();
        fs.Folder(".", ["Trip/", "Docs/", .. Enumerable.Range(1, files).Select(i => $"photo{i:00}.jpg")]);
        fs.Folder("Trip", "a.jpg", "b.png", "clip.mp4");
        fs.Folder("Docs", "cv.pdf", "notes.docx");
        var model = new ExplorerModel(fs) { Columns = 4 };
        model.Start(Root, ExplorerSort.Name, ExplorerFilter.All, view);
        return (model, fs);
    }

    [Fact]
    public void Starts_in_root_with_first_item_selected_and_folders_first()
    {
        var (m, _) = Make(files: 3);
        Assert.Equal(Root, m.CurrentFolder);
        Assert.True(m.IsAtRoot);
        Assert.Equal(["Docs", "Trip", "photo01.jpg", "photo02.jpg", "photo03.jpg"], m.Entries.Select(e => e.Name));
        Assert.Equal(0, m.SelectedIndex);
    }

    [Fact]
    public void Left_right_do_not_wrap()
    {
        var (m, _) = Make(files: 1);
        m.MoveLeft();
        Assert.Equal(0, m.SelectedIndex);
        m.MoveRight();
        m.MoveRight();
        m.MoveRight();
        Assert.Equal(2, m.SelectedIndex); // last item, stays
    }

    [Fact]
    public void Grid_up_down_move_by_row()
    {
        var (m, _) = Make(files: 8); // 10 items, 4 columns: rows 0-3, 4-7, 8-9
        m.MoveDown();
        Assert.Equal(4, m.SelectedIndex);
        m.MoveRight(); // 5
        m.MoveDown(); // 9
        Assert.Equal(9, m.SelectedIndex);
        m.MoveDown(); // last row: stays
        Assert.Equal(9, m.SelectedIndex);
        m.MoveUp();
        Assert.Equal(5, m.SelectedIndex);
        m.MoveUp();
        m.MoveUp(); // first row: stays
        Assert.Equal(1, m.SelectedIndex);
    }

    [Fact]
    public void Grid_down_into_a_shorter_last_row_goes_to_the_last_item()
    {
        var (m, _) = Make(files: 8); // last row has items 8, 9
        m.MoveTo(7);
        m.MoveDown();
        Assert.Equal(9, m.SelectedIndex);
    }

    [Fact]
    public void List_up_down_move_by_ten_and_clamp()
    {
        var (m, _) = Make(files: 23, view: ExplorerView.List); // 25 items
        m.MoveDown();
        Assert.Equal(10, m.SelectedIndex);
        m.MoveDown();
        m.MoveDown();
        Assert.Equal(24, m.SelectedIndex);
        m.MoveUp();
        Assert.Equal(14, m.SelectedIndex);
        m.MoveUp();
        m.MoveUp();
        Assert.Equal(0, m.SelectedIndex);
    }

    [Fact]
    public void Like_on_folder_enters_it_and_selects_first_item()
    {
        var (m, _) = Make();
        m.MoveRight(); // Trip
        var result = Assert.IsType<OpenResult.EnteredFolder>(m.Open());
        Assert.Equal(Path.Combine(Root, "Trip"), result.Path);
        Assert.Equal(["a.jpg", "b.png", "clip.mp4"], m.Entries.Select(e => e.Name));
        Assert.Equal(0, m.SelectedIndex);
        Assert.Equal(["hm-root", "Trip"], m.Breadcrumbs);
    }

    [Fact]
    public void Like_on_file_opens_it()
    {
        var (m, _) = Make(files: 1);
        m.MoveTo(2);
        var result = Assert.IsType<OpenResult.OpenFile>(m.Open());
        Assert.Equal("photo01.jpg", result.File.Name);
    }

    [Fact]
    public void Dislike_returns_to_parent_with_the_folder_we_left_selected()
    {
        var (m, _) = Make();
        m.MoveRight(); // Trip
        m.Open();
        Assert.True(m.GoUp());
        Assert.Equal(Root, m.CurrentFolder);
        Assert.Equal("Trip", m.Selected?.Name);
        m.Open(); // a repeated like goes back in
        Assert.Equal(Path.Combine(Root, "Trip"), m.CurrentFolder);
    }

    [Fact]
    public void Dislike_in_root_does_nothing_and_says_so()
    {
        var (m, _) = Make();
        Assert.False(m.GoUp());
        Assert.Equal(Root, m.CurrentFolder);
        Assert.Equal(ExplorerNotice.RootReached, m.Notice);
    }

    [Fact]
    public void Empty_folder_shows_notice()
    {
        var (m, fs) = Make();
        fs.Folder("Trip");
        m.MoveRight();
        m.Open();
        Assert.Empty(m.Entries);
        Assert.Equal(-1, m.SelectedIndex);
        Assert.Equal(ExplorerNotice.Empty, m.Notice);
        Assert.IsType<OpenResult.Nothing>(m.Open());
    }

    [Fact]
    public void No_access_keeps_selection_and_folder()
    {
        var (m, fs) = Make();
        fs.Denied.Add(Path.Combine(Root, "Docs"));
        var result = Assert.IsType<OpenResult.Failed>(m.Open()); // Docs is first
        Assert.Equal(ExplorerNotice.AccessDenied, result.Reason);
        Assert.Equal(Root, m.CurrentFolder);
        Assert.Equal("Docs", m.Selected?.Name);
    }

    [Fact]
    public void Folder_we_left_was_deleted_selects_first_item_of_parent()
    {
        var (m, fs) = Make(files: 2);
        m.MoveRight(); // Trip
        m.Open();
        fs.Folder(".", "Docs/", "photo01.jpg"); // Trip deleted / renamed meanwhile
        m.GoUp();
        Assert.Equal(Root, m.CurrentFolder);
        Assert.Equal(0, m.SelectedIndex);
        Assert.Equal("Docs", m.Selected?.Name);
    }

    [Fact]
    public void Current_folder_vanished_goes_to_existing_parent()
    {
        var (m, fs) = Make();
        m.MoveRight();
        m.Open(); // in Trip
        fs.Folders.Remove(Path.Combine(Root, "Trip"));
        m.Refresh();
        Assert.Equal(Root, m.CurrentFolder);
        Assert.Equal(ExplorerNotice.FolderGone, m.Notice);
    }

    [Fact]
    public void Filter_keeps_folders_and_selection()
    {
        var (m, _) = Make();
        m.MoveRight();
        m.Open(); // Trip: a.jpg, b.png, clip.mp4
        m.MoveTo(2); // clip.mp4
        m.SetFilter(ExplorerFilter.Images);
        Assert.Equal(["a.jpg", "b.png"], m.Entries.Select(e => e.Name));
        Assert.Equal(0, m.SelectedIndex); // clip.mp4 is filtered out -> first
        m.SetFilter(ExplorerFilter.All);
        m.MoveTo(1); // b.png
        m.SetFilter(ExplorerFilter.Images);
        Assert.Equal("b.png", m.Selected?.Name);
    }

    [Fact]
    public void Sort_by_size_and_date_keeps_folders_first()
    {
        var (m, _) = Make();
        m.MoveRight();
        m.Open(); // sizes: a.jpg 500, b.png 500, clip.mp4 800; dates increase in list order
        m.SetSort(ExplorerSort.Size);
        Assert.Equal("clip.mp4", m.Entries[0].Name);
        m.SetSort(ExplorerSort.Modified);
        Assert.Equal(["clip.mp4", "b.png", "a.jpg"], m.Entries.Select(e => e.Name));
        m.SetSort(ExplorerSort.Type);
        Assert.Equal(["a.jpg", "clip.mp4", "b.png"], m.Entries.Select(e => e.Name));
    }

    [Fact]
    public void Viewer_playlist_moves_between_files_without_wrapping()
    {
        var (m, _) = Make();
        m.MoveRight();
        m.Open();
        m.MoveTo(1);
        var playlist = new ViewerPlaylist(m.Files, m.Selected!);
        Assert.Equal("b.png", playlist.Current.Name);
        Assert.True(playlist.Next());
        Assert.False(playlist.Next());
        Assert.Equal("clip.mp4", playlist.Current.Name);
        Assert.True(playlist.Previous());
        Assert.True(playlist.Previous());
        Assert.False(playlist.Previous());
        m.SelectPath(playlist.Current.FullPath); // closing the viewer selects the last opened file
        Assert.Equal("a.jpg", m.Selected?.Name);
    }

    [Fact]
    public void Missing_start_folder_gives_empty_list_not_crash()
    {
        var fs = new FakeFs();
        var m = new ExplorerModel(fs);
        m.Start(Path.Combine(Root, "nope"), ExplorerSort.Name, ExplorerFilter.All, ExplorerView.Grid);
        Assert.Empty(m.Entries);
        Assert.Equal(ExplorerNotice.FolderGone, m.Notice);
    }

    [Fact]
    public void Physical_file_system_lists_supported_files_only()
    {
        var dir = Directory.CreateTempSubdirectory("hm-fs-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Combine(dir, "sub"));
            foreach (var name in new[] { "a.JPG", "b.txt", "c.mp4", "d.docx", "e.exe" })
                File.WriteAllText(Path.Combine(dir, name), "x");
            var names = new PhysicalFileSystem().List(dir).Select(e => e.Name).Order().ToList();
            Assert.Equal(["a.JPG", "c.mp4", "d.docx", "sub"], names);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }
}
