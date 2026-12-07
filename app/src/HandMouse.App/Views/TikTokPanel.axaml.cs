using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Platform;
using HandMouse.App.ViewModels;

namespace HandMouse.App.Views;

/// <summary>
/// Hosts the TikTok WebView (Avalonia.Controls.WebView: WebView2 on Windows, ADR 0026). The WebView
/// is created on first open and kept while the app runs, so the feed position survives closing and
/// reopening the column; its profile folder keeps the user's TikTok login (REQ §4.1).
/// </summary>
public partial class TikTokPanel : UserControl
{
    private NativeWebView? _web;
    private TikTokViewModel? _vm;

    public TikTokPanel()
    {
        InitializeComponent();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_vm is not null)
            _vm.PropertyChanged -= OnVmChanged;
        _vm = DataContext as TikTokViewModel;
        if (_vm is null)
            return;
        _vm.PropertyChanged += OnVmChanged;
        _vm.RunScript = script => _ = _web?.InvokeScript(script);
    }

    private void OnVmChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(TikTokViewModel.IsOpen) or nameof(TikTokViewModel.Offline)
            && _vm is { IsOpen: true, Offline: false })
            EnsureWebView();
    }

    private void EnsureWebView()
    {
        if (_web is not null || _vm is null)
            return;
        var vm = _vm;
        _web = new NativeWebView();
        _web.EnvironmentRequested += (_, args) =>
        {
            if (args is WindowsWebView2EnvironmentRequestedEventArgs windows)
            {
                windows.UserDataFolder = TikTokViewModel.ProfileFolder;
                // let the page play sound without a click in it (ADR 0035)
                windows.AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required";
            }
        };
        _web.NavigationCompleted += (_, args) => vm.NavigationCompleted(args.IsSuccess);
        _web.Source = vm.Url;
        WebHost.Children.Add(_web);
    }
}
