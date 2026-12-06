using System;
using Avalonia.Input;
using HandMouse.Core.Protocol;
using HandMouse.Core.Viewers;

namespace HandMouse.App.ViewModels.Viewers;

/// <summary>
/// What the viewer shows for one file (image, PDF, media, placeholder). Gets gestures and keys first;
/// what it does not use, the viewer handles (previous / next file, close).
/// </summary>
/// <remarks>Derives from <see cref="ViewModelBase"/>: the <c>ViewLocator</c> only builds views for those.</remarks>
public abstract class ViewerContentViewModel : ViewModelBase, IDisposable
{
    /// <summary>Zoom / pan state, or null if this content does not zoom.</summary>
    public ZoomPanState? Zoom { get; protected init; }

    /// <summary>Text for the viewer's toolbar (page, zoom, time), empty if none.</summary>
    public virtual string Status => "";

    public virtual bool HandleGesture(ServiceMessage message)
    {
        if (message is ZoomMessage z && Zoom is { } zoom)
        {
            switch (z.Phase)
            {
                case ZoomPhase.Start:
                    zoom.BeginGesture(z.X, z.Y);
                    break;
                case ZoomPhase.Update:
                    zoom.UpdateGesture(z.Scale, z.X, z.Y);
                    break;
                case ZoomPhase.End:
                    zoom.EndGesture();
                    OnZoomEnded();
                    break;
            }

            OnPropertyChanged(nameof(Status));
            return true;
        }

        return false;
    }

    public virtual bool HandleKey(Key key)
    {
        if (Zoom is not { } zoom)
            return false;
        switch (key)
        {
            case Key.OemPlus or Key.Add:
                zoom.ZoomBy(1.25);
                break;
            case Key.OemMinus or Key.Subtract:
                zoom.ZoomBy(0.8);
                break;
            case Key.D0 or Key.NumPad0:
                zoom.Reset();
                break;
            default:
                return false;
        }

        OnZoomEnded();
        OnPropertyChanged(nameof(Status));
        return true;
    }

    /// <summary>Called after a zoom change settles (e.g. re-render a PDF page sharper).</summary>
    protected virtual void OnZoomEnded()
    {
    }

    public virtual void Dispose()
    {
    }
}
