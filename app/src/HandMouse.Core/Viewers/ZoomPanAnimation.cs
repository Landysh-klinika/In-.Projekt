namespace HandMouse.Core.Viewers;

/// <summary>
/// What a viewer shows while it follows a <see cref="ZoomPanState"/> (ADR 0028): the gesture service
/// sends a new zoom value only with each camera frame (every ~125 ms at 8 FPS), so the shown scale and
/// offset move towards the target on every screen frame instead of jumping.
/// </summary>
public sealed class ZoomPanAnimation
{
    /// <summary>Time constant of the exponential approach, ms.</summary>
    public const double TimeConstantMs = 90;

    private const double ScaleEpsilon = 0.0005;
    private const double OffsetEpsilon = 0.0002;

    public double Scale { get; private set; } = 1;

    public double OffsetX { get; private set; }

    public double OffsetY { get; private set; }

    /// <summary>Show the target at once (new content, mouse drag).</summary>
    public void SnapTo(ZoomPanState target)
    {
        Scale = target.Scale;
        OffsetX = target.OffsetX;
        OffsetY = target.OffsetY;
    }

    /// <summary>Moves towards the target; returns <c>true</c> while it has not reached it.</summary>
    public bool Step(ZoomPanState target, double elapsedMs)
    {
        var k = 1 - Math.Exp(-Math.Max(elapsedMs, 0) / TimeConstantMs);
        Scale += (target.Scale - Scale) * k;
        OffsetX += (target.OffsetX - OffsetX) * k;
        OffsetY += (target.OffsetY - OffsetY) * k;
        var done = Math.Abs(target.Scale - Scale) < ScaleEpsilon
            && Math.Abs(target.OffsetX - OffsetX) < OffsetEpsilon
            && Math.Abs(target.OffsetY - OffsetY) < OffsetEpsilon;
        if (done)
            SnapTo(target);
        return !done;
    }
}
