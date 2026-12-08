using HandMouse.Core.Settings;
using HandMouse.Core.Viewers;

namespace HandMouse.Core.Tests;

public sealed class MediaVolumeTests
{
    [Theory]
    [InlineData(50, 1, 55)]
    [InlineData(50, -1, 45)]
    [InlineData(98, 1, 100)]
    [InlineData(3, -1, 0)]
    [InlineData(100, 1, 100)]
    [InlineData(0, -1, 0)]
    [InlineData(150, -1, 95)] // a hand-edited settings file out of range
    public void Change_steps_and_clamps(int volume, int steps, int expected) =>
        Assert.Equal(expected, MediaVolume.Change(volume, steps));

    [Theory]
    [InlineData(-10, 0)]
    [InlineData(40, 40)]
    [InlineData(250, 100)]
    public void Clamp_keeps_0_to_100(int volume, int expected) => Assert.Equal(expected, MediaVolume.Clamp(volume));

    [Fact]
    public void Defaults_full_volume_not_muted()
    {
        var settings = new AppSettings();
        Assert.Equal((100, false), (settings.MediaVolume, settings.MediaMuted));
    }
}
