using HandMouse.App.Localization;
using HandMouse.Core.Protocol;

namespace HandMouse.App.ViewModels;

/// <summary>Outline icon key (ADR 0023) and localized name of a gesture event.</summary>
public static class GestureText
{
    /// <summary>Resource key of the outline icon in Assets/GestureIcons.axaml.</summary>
    public static string IconKey(ServiceMessage? message) => message switch
    {
        GestureMessage g => IconKey(g.Gesture),
        ZoomMessage => "Icon.zoom",
        _ => "",
    };

    public static string IconKey(string gesture) => "Icon." + gesture;

    public static string Name(ServiceMessage? message) => message switch
    {
        GestureMessage g => Localizer.Instance.Get("Gesture_" + g.Gesture),
        ZoomMessage z => Localizer.Instance.Format("Gesture_zoom", z.Scale),
        _ => Localizer.Instance.Get("NoGestureYet"),
    };
}
