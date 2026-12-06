using System.Globalization;

namespace HandMouse.Core.Screenshots;

/// <summary>Screenshot file names with date and time (REQ §5.1, ADR 0027).</summary>
public static class ScreenshotNaming
{
    /// <summary>
    /// <c>Screenshot_2026-12-06_01-55-03.png</c> in <paramref name="folder"/>; if that file exists
    /// (two screenshots in one second), <c>_2</c>, <c>_3</c>, ... is appended.
    /// </summary>
    public static string NewPath(string folder, DateTime now)
    {
        var stem = "Screenshot_" + now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
        var path = Path.Combine(folder, stem + ".png");
        for (var i = 2; File.Exists(path); i++)
            path = Path.Combine(folder, $"{stem}_{i}.png");
        return path;
    }
}
