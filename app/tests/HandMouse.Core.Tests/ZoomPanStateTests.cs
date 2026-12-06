using HandMouse.Core.Viewers;

namespace HandMouse.Core.Tests;

public class ZoomPanStateTests
{
    [Fact]
    public void Frame_gesture_scales_relative_to_its_start()
    {
        var z = new ZoomPanState(0.5, 4);
        z.BeginGesture(0.5, 0.5);
        z.UpdateGesture(1.5, 0.5, 0.5);
        z.EndGesture();
        Assert.Equal(1.5, z.Scale, 6);
        z.BeginGesture(0.5, 0.5);
        z.UpdateGesture(2.0, 0.5, 0.5); // relative to 1.5
        Assert.Equal(3.0, z.Scale, 6);
    }

    [Fact]
    public void Scale_is_clamped_to_the_range()
    {
        var z = new ZoomPanState(0.5, 4); // documents: 50-400 % (REQ §3.2)
        z.BeginGesture(0.5, 0.5);
        z.UpdateGesture(10, 0.5, 0.5);
        Assert.Equal(4, z.Scale);
        z.UpdateGesture(0.01, 0.5, 0.5);
        Assert.Equal(0.5, z.Scale);
    }

    [Fact]
    public void Moving_the_frame_pans_when_zoomed_in()
    {
        var z = new ZoomPanState(1, 8);
        z.BeginGesture(0.5, 0.5);
        z.UpdateGesture(3, 0.5, 0.5); // zoom to 3x, limit = 1.0
        z.UpdateGesture(3, 0.6, 0.45); // hands moved right and up
        Assert.Equal(0.1 * ZoomPanState.PanGain, z.OffsetX, 6);
        Assert.Equal(-0.05 * ZoomPanState.PanGain, z.OffsetY, 6);
    }

    [Fact]
    public void Pan_is_clamped_and_zero_at_fit()
    {
        var z = new ZoomPanState(1, 8);
        z.PanBy(0.5, 0.5);
        Assert.Equal((0.0, 0.0), (z.OffsetX, z.OffsetY)); // content fits: nothing to pan
        z.ZoomBy(2); // limit 0.5
        z.PanBy(5, -5);
        Assert.Equal((0.5, -0.5), (z.OffsetX, z.OffsetY));
        z.ZoomBy(0.5); // back to fit: offset clamped to 0
        Assert.Equal((0.0, 0.0), (z.OffsetX, z.OffsetY));
    }

    [Fact]
    public void Reset_returns_to_fit()
    {
        var z = new ZoomPanState(0.5, 4);
        z.ZoomBy(3);
        z.PanBy(1, 1);
        z.Reset();
        Assert.Equal((1.0, 0.0, 0.0), (z.Scale, z.OffsetX, z.OffsetY));
    }

    [Fact]
    public void Changed_is_raised()
    {
        var z = new ZoomPanState(1, 4);
        var count = 0;
        z.Changed += () => count++;
        z.ZoomBy(2);
        z.PanBy(0.1, 0);
        z.BeginGesture(0, 0);
        z.UpdateGesture(1.1, 0, 0);
        Assert.Equal(3, count);
    }
}
