using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.App.Localization;
using HandMouse.App.Services;
using HandMouse.Core.Explorer;
using HandMouse.Core.Protocol;
using HandMouse.Core.Settings;

namespace HandMouse.App.ViewModels;

/// <summary>One item of the explorer list / grid.</summary>
public partial class EntryViewModel(ExplorerEntry entry) : ObservableObject
{
    public ExplorerEntry Entry { get; } = entry;

    public string Name => Entry.Name;

    public bool IsFolder => Entry.IsFolder;

    public string IconKey => "Icon." + Entry.Kind switch
    {
        FileKind.Folder => "folder",
        FileKind.Document => "document",
        FileKind.Image => "image",
        FileKind.Video => "video",
        _ => "audio",
    };

    public string KindText => Localizer.Instance.Get("Kind_" + Entry.Kind);

    public string ModifiedText => Entry.Modified.ToString("g", CultureInfo.CurrentUICulture);

    public string SizeText => IsFolder ? "" : FormatSize(Entry.Size);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasThumbnail))]
    private Bitmap? _thumbnail;

    public bool HasThumbnail => Thumbnail is not null;

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:0.#} KB",
        < 1024L * 1024 * 1024 => $"{bytes / 1024.0 / 1024:0.#} MB",
        _ => $"{bytes / 1024.0 / 1024 / 1024:0.##} GB",
    };
}

/// <summary>File explorer page (REQ §2): gestures, keyboard and mouse drive <see cref="ExplorerModel"/>.</summary>
public partial class ExplorerViewModel : PageViewModel
{
    private static readonly string[] ViewValues = ["Grid", "List"];
    private static readonly string[] SortValues = ["Name", "Modified", "Type", "Size"];
    private static readonly string[] FilterValues = ["All", "Documents", "Images", "Video", "Audio"];

    private readonly ExplorerModel _model = new(new PhysicalFileSystem());
    private readonly AppController _app;
    private readonly ThumbnailService _thumbnails;
    private readonly Localizer _loc = Localizer.Instance;
    private readonly DispatcherTimer _hideToast = new() { Interval = TimeSpan.FromSeconds(2.5) };
    private CancellationTokenSource _thumbnailLoads = new();
    private string _shownFolder = "";
    private bool _syncing;

    public ExplorerViewModel(AppController app, ThumbnailService thumbnails)
    {
        _app = app;
        _thumbnails = thumbnails;
        _hideToast.Tick += (_, _) =>
        {
            _hideToast.Stop();
            Toast = "";
        };
        _model.Changed += Sync;
        _loc.LanguageChanged += () =>
        {
            LoadOptionNames();
            RebuildItems(); // kind names, dates
            Sync();
        };
        app.Settings.Changed += (old, updated) =>
        {
            if (old.ResolvedStartFolder != updated.ResolvedStartFolder)
                Dispatcher.UIThread.Post(StartFromSettings);
        };
        LoadOptionNames();
        StartFromSettings();
    }

    /// <summary>Opens a file in the viewer; set by the shell.</summary>
    public Action<ViewerPlaylist>? OpenFile { get; set; }

    public ObservableCollection<EntryViewModel> Items { get; } = [];

    [ObservableProperty]
    private int _selectedIndex = -1;

    [ObservableProperty]
    private bool _isGrid = true;

    [ObservableProperty]
    private int _viewIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _viewNames = [];

    [ObservableProperty]
    private int _sortIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _sortNames = [];

    [ObservableProperty]
    private int _filterIndex;

    [ObservableProperty]
    private IReadOnlyList<string> _filterNames = [];

    [ObservableProperty]
    private string _path = "";

    /// <summary>"No supported files" etc. shown in the middle of an empty list.</summary>
    [ObservableProperty]
    private string _emptyText = "";

    /// <summary>A short message at the top ("This is the root folder", "No access").</summary>
    [ObservableProperty]
    private string _toast = "";

    /// <summary>Items per row in the grid; set by the view from its width.</summary>
    public int Columns
    {
        get => _model.Columns;
        set => _model.Columns = Math.Max(1, value);
    }

    public string CurrentFile => _model.Selected?.FullPath ?? "";

    private void StartFromSettings()
    {
        var s = _app.Settings.Current;
        _model.Start(
            s.ResolvedStartFolder,
            Enum.TryParse<ExplorerSort>(s.ExplorerSort, out var sort) ? sort : ExplorerSort.Name,
            Enum.TryParse<ExplorerFilter>(s.ExplorerFilter, out var filter) ? filter : ExplorerFilter.All,
            Enum.TryParse<ExplorerView>(s.ExplorerView, out var view) ? view : ExplorerView.Grid);
    }

    private void LoadOptionNames()
    {
        _syncing = true;
        ViewNames = ViewValues.Select(v => _loc.Get("View_" + v)).ToList();
        SortNames = SortValues.Select(v => _loc.Get("Sort_" + v)).ToList();
        FilterNames = FilterValues.Select(v => _loc.Get("Filter_" + v)).ToList();
        ViewIndex = (int)_model.View;
        SortIndex = (int)_model.Sort;
        FilterIndex = (int)_model.Filter;
        _syncing = false;
    }

    /// <summary>Model -> view model, after every model change.</summary>
    private void Sync()
    {
        _syncing = true;
        try
        {
            if (_model.CurrentFolder != _shownFolder || Items.Count != _model.Entries.Count
                || !Items.Select(i => i.Entry).SequenceEqual(_model.Entries))
            {
                _shownFolder = _model.CurrentFolder;
                RebuildItems();
            }

            SelectedIndex = _model.SelectedIndex;
            IsGrid = _model.View == ExplorerView.Grid;
            ViewIndex = (int)_model.View;
            SortIndex = (int)_model.Sort;
            FilterIndex = (int)_model.Filter;
            Path = string.Join("  ›  ", _model.Breadcrumbs);
            EmptyText = _model.Entries.Count == 0
                ? _loc.Get(_model.Notice == ExplorerNotice.FolderGone ? "Notice_FolderGone" : "Notice_Empty")
                : "";
            switch (_model.Notice)
            {
                case ExplorerNotice.RootReached:
                    ShowToast(_loc.Get("Notice_RootReached"));
                    break;
                case ExplorerNotice.AccessDenied:
                    ShowToast(_loc.Get("Notice_AccessDenied"));
                    break;
                case ExplorerNotice.FolderGone when _model.Entries.Count > 0:
                    ShowToast(_loc.Get("Notice_FolderGone"));
                    break;
            }
        }
        finally
        {
            _syncing = false;
        }
    }

    private void RebuildItems()
    {
        _thumbnailLoads.Cancel();
        _thumbnailLoads = new CancellationTokenSource();
        var token = _thumbnailLoads.Token;
        Items.Clear();
        foreach (var entry in _model.Entries)
        {
            var item = new EntryViewModel(entry);
            Items.Add(item);
            if (ThumbnailService.CanMake(entry))
                _ = LoadThumbnail(item, token);
        }
    }

    private async System.Threading.Tasks.Task LoadThumbnail(EntryViewModel item, CancellationToken token)
    {
        try
        {
            var bitmap = await _thumbnails.GetAsync(item.Entry, token);
            if (!token.IsCancellationRequested)
                Dispatcher.UIThread.Post(() => item.Thumbnail = bitmap);
        }
        catch (OperationCanceledException)
        {
            // folder changed
        }
    }

    public void ShowToast(string text)
    {
        Toast = text;
        _app.ShowNotice(text); // also on the indicator: the user may be looking at the camera
        _hideToast.Stop();
        _hideToast.Start();
    }

    /// <summary>Back from the viewer: select the last opened file (REQ §2.3).</summary>
    public void ReturnFromViewer(string lastFile)
    {
        _model.Refresh();
        _model.SelectPath(lastFile);
    }

    partial void OnSelectedIndexChanged(int value)
    {
        if (!_syncing && value >= 0)
            _model.MoveTo(value);
    }

    partial void OnViewIndexChanged(int value)
    {
        if (_syncing || value < 0)
            return;
        _model.View = (ExplorerView)value;
        _app.Settings.Update(s => s with { ExplorerView = ViewValues[value] });
        Sync();
    }

    partial void OnSortIndexChanged(int value)
    {
        if (_syncing || value < 0)
            return;
        _model.SetSort((ExplorerSort)value);
        _app.Settings.Update(s => s with { ExplorerSort = SortValues[value] });
    }

    partial void OnFilterIndexChanged(int value)
    {
        if (_syncing || value < 0)
            return;
        _model.SetFilter((ExplorerFilter)value);
        _app.Settings.Update(s => s with { ExplorerFilter = FilterValues[value] });
    }

    [RelayCommand]
    public void Open()
    {
        switch (_model.Open())
        {
            case OpenResult.OpenFile f:
                OpenFile?.Invoke(new ViewerPlaylist(_model.Files, f.File));
                break;
        }
    }

    [RelayCommand]
    public void GoUp() => _model.GoUp();

    [RelayCommand]
    public void Refresh() => _model.Refresh();

    public override bool HandleGesture(ServiceMessage message)
    {
        if (message is not GestureMessage g)
            return false;
        switch (g.Gesture)
        {
            case GestureNames.SwipeLeft:
                _model.MoveLeft();
                return true;
            case GestureNames.SwipeRight:
                _model.MoveRight();
                return true;
            case GestureNames.SwipeUp:
                _model.MoveUp();
                return true;
            case GestureNames.SwipeDown:
                _model.MoveDown();
                return true;
            case GestureNames.ThumbsUp:
                Open();
                return true;
            case GestureNames.ThumbsDown:
                GoUp();
                return true;
            default:
                return false;
        }
    }

    public override bool HandleKey(Key key)
    {
        switch (key)
        {
            case Key.Left:
                _model.MoveLeft();
                return true;
            case Key.Right:
                _model.MoveRight();
                return true;
            case Key.Up:
                _model.MoveUp();
                return true;
            case Key.Down:
                _model.MoveDown();
                return true;
            case Key.Enter:
                Open();
                return true;
            case Key.Back:
                GoUp();
                return true;
            case Key.F5:
                Refresh();
                return true;
            default:
                return false;
        }
    }
}
