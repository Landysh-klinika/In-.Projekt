using System;
using System.IO;
using System.Net.NetworkInformation;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HandMouse.Core.Protocol;
using HandMouse.Core.TikTok;

namespace HandMouse.App.ViewModels;

/// <summary>
/// TikTok section (REQ §4, ADR 0026): a column on the right of the main window with the TikTok
/// feed in a WebView. While it is open, gestures go to it: swipes change the video, open palm
/// pauses, like likes, dislike closes the column. The login is done by the user in the page; the
/// session is kept in the WebView profile, the app never sees the password.
/// </summary>
public partial class TikTokViewModel : ViewModelBase
{
    public TikTokViewModel()
    {
        Config = TikTokConfig.Load(
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HandMouse", "tiktok.json"),
            Path.Combine(AppContext.BaseDirectory, "tiktok.json"));
    }

    /// <summary>WebView profile: cookies / login persist here (REQ §4.1).</summary>
    public static string ProfileFolder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HandMouse", "webview");

    public TikTokConfig Config { get; }

    public Uri Url => new(Config.Url);

    /// <summary>Runs a script in the page; set by the view (the WebView lives there).</summary>
    public Action<string>? RunScript { get; set; }

    [ObservableProperty]
    private bool _isOpen;

    /// <summary>No internet: a message instead of the page (REQ §4.3).</summary>
    [ObservableProperty]
    private bool _offline;

    [RelayCommand]
    public void Open()
    {
        Offline = !NetworkInterface.GetIsNetworkAvailable();
        IsOpen = true;
    }

    [RelayCommand]
    public void Close() => IsOpen = false;

    [RelayCommand]
    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    [RelayCommand]
    private void Retry() => Open();

    /// <summary>Navigation result from the view: a failed load is shown as "no connection".</summary>
    public void NavigationCompleted(bool success)
    {
        Offline = !success && !NetworkInterface.GetIsNetworkAvailable();
        if (success)
            RunScript?.Invoke(TikTokScripts.Sound(SoundEnabled));
    }

    /// <summary>Sound on in the feed (settings, ADR 0035): the page starts muted, the app unmutes it.</summary>
    [ObservableProperty]
    private bool _soundEnabled = true;

    partial void OnSoundEnabledChanged(bool value)
    {
        if (IsOpen)
            RunScript?.Invoke(TikTokScripts.Sound(value));
    }

    // the WebView stays alive while the column is closed (feed position): nothing may play then
    partial void OnIsOpenChanged(bool value)
    {
        if (!value)
        {
            RunScript?.Invoke(TikTokScripts.Silence());
            return;
        }

        RunScript?.Invoke(TikTokScripts.Sound(SoundEnabled));
        RunScript?.Invoke(TikTokScripts.Resume(Config));
    }

    /// <returns>true if TikTok used the gesture (always while it is open, so the explorer behind it does not move).</returns>
    public bool HandleGesture(ServiceMessage message)
    {
        if (!IsOpen)
            return false;
        if (message is not GestureMessage g)
            return true;
        var action = g.Gesture switch
        {
            // REQ gesture #2: left / right = previous / next video; down = next, up = previous
            // (also the pointing finger; owner's choice, ADR 0035)
            GestureNames.SwipeRight or GestureNames.SwipeDown => TikTokAction.Next,
            GestureNames.SwipeLeft or GestureNames.SwipeUp => TikTokAction.Previous,
            GestureNames.OpenPalm => TikTokAction.TogglePause,
            GestureNames.ThumbsUp => TikTokAction.Like,
            _ => (TikTokAction?)null,
        };
        if (g.Gesture == GestureNames.ThumbsDown)
            Close(); // REQ §4.2: dislike leaves TikTok to the explorer
        else if (action is { } a && !Offline)
            RunScript?.Invoke(TikTokScripts.For(a, Config));
        return true;
    }
}
