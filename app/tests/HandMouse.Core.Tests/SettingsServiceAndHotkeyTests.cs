using HandMouse.Core.Settings;

namespace HandMouse.Core.Tests;

public sealed class SettingsServiceAndHotkeyTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("handmouse-tests-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    [Fact]
    public void Update_saves_and_raises_changed()
    {
        var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
        var service = SettingsService.Load(store);
        (AppSettings Old, AppSettings New)? seen = null;
        service.Changed += (o, n) => seen = (o, n);

        service.Update(s => s with { Theme = "Dark" });

        Assert.Equal("Dark", service.Current.Theme);
        Assert.Equal("Dark", store.Load().Theme);
        Assert.Equal(("System", "Dark"), (seen?.Old.Theme, seen?.New.Theme));
    }

    [Fact]
    public void No_change_does_not_save_or_notify()
    {
        var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
        var service = SettingsService.Load(store);
        var calls = 0;
        service.Changed += (_, _) => calls++;
        service.Update(s => s);
        Assert.Equal(0, calls);
        Assert.False(File.Exists(store.Path));
    }

    [Fact]
    public void Reset_restores_defaults()
    {
        var service = SettingsService.Load(new SettingsStore(Path.Combine(_dir, "settings.json")));
        service.Update(s => s with { Language = "ru", HoldMs = 900 });
        service.ResetToDefaults();
        Assert.Equal(new AppSettings().Language, service.Current.Language);
        Assert.Equal(500, service.Current.HoldMs);
    }

    [Fact]
    public void Resolved_folders_are_not_saved()
    {
        var store = new SettingsStore(Path.Combine(_dir, "settings.json"));
        store.Save(new AppSettings());
        var json = File.ReadAllText(store.Path);
        Assert.DoesNotContain("resolved", json, StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith("Screenshots", new AppSettings().ResolvedScreenshotFolder);
    }

    [Theory]
    [InlineData("Ctrl+Alt+G", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, "G", "Ctrl+Alt+G")]
    [InlineData("alt + ctrl + g", HotkeyModifiers.Ctrl | HotkeyModifiers.Alt, "G", "Ctrl+Alt+G")]
    [InlineData("Win+Shift+F12", HotkeyModifiers.Win | HotkeyModifiers.Shift, "F12", "Shift+Win+F12")]
    [InlineData("Control+pause", HotkeyModifiers.Ctrl, "Pause", "Ctrl+Pause")]
    [InlineData("Ctrl+5", HotkeyModifiers.Ctrl, "5", "Ctrl+5")]
    public void Hotkey_parses(string text, HotkeyModifiers modifiers, string key, string normalized)
    {
        Assert.True(Hotkey.TryParse(text, out var hotkey));
        Assert.Equal((modifiers, key, normalized), (hotkey!.Modifiers, hotkey.Key, hotkey.ToString()));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("G")]
    [InlineData("Shift+G")] // needs Ctrl, Alt or Win
    [InlineData("Ctrl+Ctrl+G")]
    [InlineData("Ctrl+Alt+Tab")]
    [InlineData("Ctrl+F25")]
    [InlineData("Hyper+G")]
    public void Hotkey_rejects(string? text)
    {
        Assert.False(Hotkey.TryParse(text, out _));
    }
}
