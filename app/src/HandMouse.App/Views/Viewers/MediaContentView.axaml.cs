using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using HandMouse.App.ViewModels.Viewers;

namespace HandMouse.App.Views.Viewers;

public partial class MediaContentView : UserControl
{
    private MediaContentViewModel? _vm;

    public MediaContentView()
    {
        InitializeComponent();
        ProgressBar.PointerPressed += OnSeek;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
            _vm.FrameUpdated -= Repaint;
        _vm = DataContext as MediaContentViewModel;
        if (_vm is not null)
            _vm.FrameUpdated += Repaint;
    }

    // a WriteableBitmap's pixels changed in place: the Image must be told to draw again
    private void Repaint() => VideoImage.InvalidateVisual();

    private void OnSeek(object? sender, PointerPressedEventArgs e)
    {
        if (_vm is null || ProgressBar.Bounds.Width <= 0)
            return;
        _vm.Seek(e.GetPosition(ProgressBar).X / ProgressBar.Bounds.Width);
        e.Handled = true;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        if (_vm is not null)
            _vm.FrameUpdated -= Repaint;
    }
}
