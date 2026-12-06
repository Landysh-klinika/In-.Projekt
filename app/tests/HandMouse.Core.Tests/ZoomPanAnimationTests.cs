using HandMouse.Core.Viewers;

namespace HandMouse.Core.Tests;

public class ZoomPanAnimationTests
{
    private static ZoomPanState Zoomed(double scale)
    {
        var z = new ZoomPanState(0.5, 4);
        z.BeginGesture(0.5, 0.5);
        z.UpdateGesture(scale, 0.6, 0.5);
        return z;
    }

    [Fact]
    public void Moves_towards_the_target_gradually()
    {
        var target = Zoomed(2);
        var a = new ZoomPanAnimation();
        Assert.True(a.Step(target, 16));
        Assert.InRange(a.Scale, 1.01, 1.5);
        Assert.InRange(a.OffsetX, 0.0001, target.OffsetX);
    }

    [Fact]
    public void Reaches_the_target_and_stops()
    {
        var target = Zoomed(2);
        var a = new ZoomPanAnimation();
        var steps = 0;
        while (a.Step(target, 16))
            Assert.True(++steps < 200);
        Assert.Equal(target.Scale, a.Scale);
        Assert.Equal(target.OffsetX, a.OffsetX);
        Assert.InRange(steps * 16, 300, 1500); // a few time constants
    }

    [Fact]
    public void Same_speed_regardless_of_the_frame_rate()
    {
        var target = Zoomed(2);
        var fast = new ZoomPanAnimation();
        var slow = new ZoomPanAnimation();
        for (var i = 0; i < 8; i++)
            fast.Step(target, 12.5);
        slow.Step(target, 100);
        Assert.Equal(slow.Scale, fast.Scale, 6);
    }

    [Fact]
    public void Snap_shows_the_target_at_once()
    {
        var target = Zoomed(3);
        var a = new ZoomPanAnimation();
        a.SnapTo(target);
        Assert.False(a.Step(target, 16));
        Assert.Equal(3, a.Scale);
    }
}
