using System;
using Avalonia.Controls;
using Avalonia.Input;
using HandMouse.App.ViewModels;

namespace HandMouse.App.Views;

public partial class ExplorerView : UserControl
{
    /// <summary>Width of a grid tile; with padding and margin a tile takes <see cref="TileSlot"/>.</summary>
    public const double TileWidth = 160;

    private const double TileSlot = TileWidth + 2 * 6 + 2 * 4;

    public ExplorerView()
    {
        InitializeComponent();
        GridList.SizeChanged += (_, e) => UpdateColumns(e.NewSize.Width);
        GridList.DoubleTapped += OnDoubleTapped;
        LineList.DoubleTapped += OnDoubleTapped;
    }

    private void UpdateColumns(double width)
    {
        if (DataContext is ExplorerViewModel vm)
            vm.Columns = Math.Max(1, (int)((width - 20) / TileSlot)); // grid up / down = one row
    }

    private void OnDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is ExplorerViewModel vm)
            vm.Open();
    }
}
