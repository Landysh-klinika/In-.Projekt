using System;
using Avalonia.Media;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using HandMouse.App.Localization;
using HandMouse.App.Services;
using HandMouse.Core.Protocol;
using HandMouse.Core.Service;

namespace HandMouse.App.ViewModels;

/// <summary>
/// Recognition indicator in a screen corner (REQ §8, ADR 0009, 0022): camera on / off, hand in the
/// frame, low light, problems, and the last gesture for <see cref="GestureShownFor"/>.
/// </summary>
public partial class OverlayViewModel : ViewModelBase
{
    public static readonly TimeSpan GestureShownFor = TimeSpan.FromSeconds(2);

    private static readonly IBrush On = new SolidColorBrush(Color.FromRgb(0x4C, 0xD9, 0x64));
    private static readonly IBrush Off = new SolidColorBrush(Color.FromRgb(0x8E, 0x8E, 0x93));
    private static readonly IBrush Problem = new SolidColorBrush(Color.FromRgb(0xFF, 0x45, 0x3A));

    private readonly AppController _app;
    private readonly DispatcherTimer _hideGesture;

    public OverlayViewModel(AppController app)
    {
        _app = app;
        _hideGesture = new DispatcherTimer { Interval = GestureShownFor };
        _hideGesture.Tick += (_, _) =>
        {
            _hideGesture.Stop();
            GestureVisible = false;
        };
        app.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(AppController.NoticeAt))
            {
                GestureIcon = "";
                GestureName = app.Notice;
                GestureVisible = true;
                _hideGesture.Stop();
                _hideGesture.Start();
            }

            if (e.PropertyName == nameof(AppController.LastGestureAt) && app.LastGesture is not null)
            {
                GestureIcon = GestureText.IconKey(app.LastGesture);
                GestureName = GestureText.Name(app.LastGesture);
                GestureVisible = true;
                _hideGesture.Stop();
                _hideGesture.Start();
            }

            Refresh();
        };
        Localizer.Instance.LanguageChanged += Refresh;
        Refresh();
    }

    [ObservableProperty]
    private IBrush _cameraBrush = Off;

    [ObservableProperty]
    private string _cameraIcon = "Icon.camera_off";

    [ObservableProperty]
    private double _handOpacity = 0.3;

    [ObservableProperty]
    private bool _lowLight;

    [ObservableProperty]
    private string _note = "";

    [ObservableProperty]
    private bool _noteVisible;

    [ObservableProperty]
    private bool _gestureVisible;

    [ObservableProperty]
    private string _gestureIcon = "";

    [ObservableProperty]
    private string _gestureName = "";

    private void Refresh()
    {
        var loc = Localizer.Instance;
        var status = _app.Status;
        var serviceProblem = _app.ServiceState == ServiceState.Failed
            || status?.Camera == CameraState.Unavailable;
        CameraBrush = serviceProblem ? Problem : status?.Camera == CameraState.On ? On : Off;
        CameraIcon = status?.Camera == CameraState.On ? "Icon.camera_on" : "Icon.camera_off";
        HandOpacity = status?.HandPresent == true ? 1.0 : 0.3;
        LowLight = status?.LowLight == true;
        Note = serviceProblem ? loc.Get("Overlay_ServiceProblem") : !_app.RecognitionEnabled ? loc.Get("Overlay_Off") : "";
        NoteVisible = Note.Length > 0;
    }
}
