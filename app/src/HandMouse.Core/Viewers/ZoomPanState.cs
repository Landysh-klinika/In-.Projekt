namespace HandMouse.Core.Viewers;

/// <summary>
/// Zoom and pan of viewer content (REQ §3.2–3.4, ADR 0008, 0012, 0025).
/// <para>
/// <see cref="Scale"/> 1 = the content fits the viewport. <see cref="OffsetX"/> / <see cref="OffsetY"/>
/// shift the content centre in viewport sizes (0.25 = a quarter of the viewport width / height) and are
/// clamped so the content never leaves the viewport more than necessary.
/// </para>
/// <para>
/// The two-hand frame gesture (protocol <c>zoom</c>) maps to <see cref="BeginGesture"/>,
/// <see cref="UpdateGesture"/> (scale relative to the gesture start, frame centre) and
/// <see cref="EndGesture"/>; moving the frame pans.
/// </para>
/// </summary>
public sealed class ZoomPanState(double minScale, double maxScale)
{
    /// <summary>Hand movement across the camera image moves the content this much (viewport sizes).</summary>
    public const double PanGain = 1.5;

    private double _gestureBase = 1;
    private (double X, double Y)? _lastCenter;

    public double MinScale { get; } = minScale;

    public double MaxScale { get; } = maxScale;

    public double Scale { get; private set; } = 1;

    public double OffsetX { get; private set; }

    public double OffsetY { get; private set; }

    public event Action? Changed;

    public void Reset()
    {
        Scale = Math.Clamp(1, MinScale, MaxScale);
        OffsetX = OffsetY = 0;
        _lastCenter = null;
        Changed?.Invoke();
    }

    public void BeginGesture(double centerX, double centerY)
    {
        _gestureBase = Scale;
        _lastCenter = (centerX, centerY);
    }

    /// <param name="relativeScale">Frame size relative to the gesture start (protocol <c>scale</c>).</param>
    /// <param name="centerX">Frame centre, normalized 0..1 in the mirrored camera image.</param>
    /// <param name="centerY">Frame centre, normalized 0..1.</param>
    public void UpdateGesture(double relativeScale, double centerX, double centerY)
    {
        Scale = Math.Clamp(_gestureBase * relativeScale, MinScale, MaxScale);
        if (_lastCenter is { } last)
        {
            // the content follows the hands: moving the frame to the right moves the content right
            OffsetX += (centerX - last.X) * PanGain;
            OffsetY += (centerY - last.Y) * PanGain;
        }

        _lastCenter = (centerX, centerY);
        ClampOffset();
        Changed?.Invoke();
    }

    public void EndGesture() => _lastCenter = null;

    /// <summary>Keyboard / mouse wheel zoom.</summary>
    public void ZoomBy(double factor)
    {
        Scale = Math.Clamp(Scale * factor, MinScale, MaxScale);
        ClampOffset();
        Changed?.Invoke();
    }

    /// <summary>Mouse drag pan, in viewport sizes.</summary>
    public void PanBy(double dx, double dy)
    {
        OffsetX += dx;
        OffsetY += dy;
        ClampOffset();
        Changed?.Invoke();
    }

    private void ClampOffset()
    {
        // content size = Scale viewports; its centre may move by (Scale - 1) / 2 until an edge reaches
        // the viewport edge. Content smaller than the viewport stays centred.
        var limit = Math.Max(0, (Scale - 1) / 2);
        OffsetX = Math.Clamp(OffsetX, -limit, limit);
        OffsetY = Math.Clamp(OffsetY, -limit, limit);
    }
}
