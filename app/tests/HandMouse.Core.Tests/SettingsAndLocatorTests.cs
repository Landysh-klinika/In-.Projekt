using HandMouse.Core.Service;
using HandMouse.Core.Settings;

namespace HandMouse.Core.Tests;

public sealed class SettingsAndLocatorTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("handmouse-tests-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Missing_file_gives_defaults()
    {
        var settings = new SettingsStore(Path.Combine(_dir, "settings.json")).Load();
        Assert.Equal("pl", settings.Language);
        Assert.Equal(0, settings.ServicePort);
        Assert.True(settings.RecognitionEnabled);
        Assert.Equal("Ctrl+Alt+G", settings.ToggleHotkey);
    }

    [Fact]
    public void Save_and_load_roundtrip()
    {
        var store = new SettingsStore(Path.Combine(_dir, "sub", "settings.json"));
        var settings = new AppSettings { Language = "ru", CameraIndex = 1, EnabledGestures = ["heart"], Preview = true };
        store.Save(settings);
        var loaded = store.Load();
        Assert.Equal(("ru", 1, true), (loaded.Language, loaded.CameraIndex, loaded.Preview));
        Assert.Equal(["heart"], loaded.EnabledGestures);
    }

    [Fact]
    public void Broken_file_is_backed_up_and_defaults_used()
    {
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, "{ not json");
        var settings = new SettingsStore(path).Load();
        Assert.Equal("pl", settings.Language);
        Assert.Equal("{ not json", File.ReadAllText(path + ".bak"));
    }

    [Fact]
    public void Unknown_and_missing_fields_are_tolerated()
    {
        var path = Path.Combine(_dir, "settings.json");
        File.WriteAllText(path, """{ "language": "en", "someFutureSetting": 5 }""");
        var settings = new SettingsStore(path).Load();
        Assert.Equal("en", settings.Language);
        Assert.Equal(0.7, settings.ConfidenceThreshold);
    }

    [Fact]
    public void Settings_map_to_service_config()
    {
        var config = new AppSettings { CameraIndex = 2, HoldMs = 700, Preview = true }.ToServiceConfig();
        Assert.Equal((2, 700, true, false), (config.CameraIndex, config.HoldMs, config.Preview, config.CursorStream));
    }

    [Fact]
    public void Locator_prefers_bundled_service()
    {
        var exe = OperatingSystem.IsWindows() ? "gesture-service.exe" : "gesture-service";
        Directory.CreateDirectory(Path.Combine(_dir, "gesture-service"));
        File.WriteAllText(Path.Combine(_dir, "gesture-service", exe), "");
        var cmd = ServiceLocator.Find(_dir);
        Assert.NotNull(cmd);
        Assert.False(cmd.IsDevelopment);
        Assert.EndsWith(exe, cmd.FileName);
    }

    [Fact]
    public void Locator_finds_development_project_in_a_parent_folder()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "gesture-service"));
        File.WriteAllText(Path.Combine(_dir, "gesture-service", "pyproject.toml"), "");
        var deep = Directory.CreateDirectory(Path.Combine(_dir, "app", "bin", "Debug")).FullName;
        var cmd = ServiceLocator.Find(deep);
        Assert.NotNull(cmd);
        Assert.True(cmd.IsDevelopment);
        Assert.Equal("uv", cmd.FileName);
        Assert.Equal(Path.Combine(_dir, "gesture-service"), cmd.WorkingDirectory);
    }

    [Fact]
    public void Locator_returns_null_when_nothing_found()
    {
        var empty = Directory.CreateDirectory(Path.Combine(_dir, "empty")).FullName;
        // the temp folder has no gesture-service above it
        Assert.Null(ServiceLocator.Find(empty));
    }
}
