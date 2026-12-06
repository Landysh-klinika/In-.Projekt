using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using HandMouse.App.Localization;

namespace HandMouse.App.ViewModels;

public sealed record HelpItem(string IconKey, string Name, string Description);

/// <summary>Help screen with the list of gestures (REQ §8, ADR 0027); follows the UI language.</summary>
public partial class HelpViewModel : ViewModelBase
{
    // gesture key -> resource name suffix; the TikTok launch is a secret (Q14) and not listed
    private static readonly string[] Gestures =
    [
        "open_palm", "swipe_left", "swipe_right", "swipe_up", "swipe_down", "thumbs_up", "thumbs_down", "heart", "zoom",
    ];

    public HelpViewModel()
    {
        Localizer.Instance.LanguageChanged += Load;
        Load();
    }

    [ObservableProperty]
    private IReadOnlyList<HelpItem> _items = [];

    [ObservableProperty]
    private string _keyboard = "";

    private void Load()
    {
        var loc = Localizer.Instance;
        Items = Gestures.Select(g => new HelpItem(
            "Icon." + g,
            g == "zoom" ? loc.Get("Help_ZoomName") : loc.Get("Gesture_" + g),
            loc.Get("Help_" + g))).ToList();
        Keyboard = loc.Get("Help_Keyboard");
    }
}
