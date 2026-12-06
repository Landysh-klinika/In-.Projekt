using Avalonia.Input;
using HandMouse.Core.Protocol;

namespace HandMouse.App.ViewModels;

/// <summary>
/// A page of the main window (explorer, viewer, later TikTok). The shell routes gestures and
/// keys to the active page; each page decides what a gesture means there (REQ gesture mapping).
/// </summary>
public abstract class PageViewModel : ViewModelBase
{
    /// <returns>true if the page used the gesture.</returns>
    public abstract bool HandleGesture(ServiceMessage message);

    /// <returns>true if the page used the key (the window then marks it handled).</returns>
    public abstract bool HandleKey(Key key);
}
