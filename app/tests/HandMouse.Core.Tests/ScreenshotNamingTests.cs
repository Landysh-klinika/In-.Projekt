using HandMouse.Core.Screenshots;

namespace HandMouse.Core.Tests;

public sealed class ScreenshotNamingTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("hm-shots-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Name_has_date_and_time()
    {
        var path = ScreenshotNaming.NewPath(_dir, new DateTime(2026, 12, 6, 1, 55, 3));
        Assert.Equal(Path.Combine(_dir, "Screenshot_2026-12-06_01-55-03.png"), path);
    }

    [Fact]
    public void Same_second_gets_a_suffix()
    {
        var now = new DateTime(2026, 12, 6, 1, 55, 3);
        File.WriteAllText(ScreenshotNaming.NewPath(_dir, now), "");
        Assert.EndsWith("Screenshot_2026-12-06_01-55-03_2.png", ScreenshotNaming.NewPath(_dir, now));
        File.WriteAllText(ScreenshotNaming.NewPath(_dir, now), "");
        Assert.EndsWith("_3.png", ScreenshotNaming.NewPath(_dir, now));
    }
}
