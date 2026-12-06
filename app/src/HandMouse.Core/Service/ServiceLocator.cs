namespace HandMouse.Core.Service;

/// <summary>How to start the gesture service (ADR 0021).</summary>
/// <param name="FileName">Executable.</param>
/// <param name="Arguments">Arguments before the port arguments.</param>
/// <param name="WorkingDirectory">Working directory.</param>
/// <param name="IsDevelopment">True when running from the source tree with uv.</param>
public sealed record ServiceCommand(
    string FileName,
    IReadOnlyList<string> Arguments,
    string WorkingDirectory,
    bool IsDevelopment);

public static class ServiceLocator
{
    /// <summary>Folder of the PyInstaller-built service next to the app (installed app).</summary>
    public const string BundledFolder = "gesture-service";

    /// <summary>
    /// 1) the bundled service next to the app: <c>gesture-service/gesture-service(.exe)</c>;
    /// 2) development: the nearest parent folder with <c>gesture-service/pyproject.toml</c>,
    ///    started with <c>uv run python -m gesture_service</c>;
    /// otherwise null.
    /// </summary>
    public static ServiceCommand? Find(string appDirectory)
    {
        var exeName = OperatingSystem.IsWindows() ? "gesture-service.exe" : "gesture-service";
        var bundled = Path.Combine(appDirectory, BundledFolder, exeName);
        if (File.Exists(bundled))
            return new ServiceCommand(bundled, [], Path.GetDirectoryName(bundled)!, IsDevelopment: false);

        for (var dir = new DirectoryInfo(appDirectory); dir is not null; dir = dir.Parent)
        {
            var project = Path.Combine(dir.FullName, "gesture-service", "pyproject.toml");
            if (File.Exists(project))
            {
                return new ServiceCommand(
                    "uv",
                    ["run", "--quiet", "python", "-m", "gesture_service"],
                    Path.GetDirectoryName(project)!,
                    IsDevelopment: true);
            }
        }

        return null;
    }
}
