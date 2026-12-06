using System.Text.Json;

namespace HandMouse.Core.Settings;

/// <summary>Loads and saves <see cref="AppSettings"/> as JSON in the user's folder (REQ §9).</summary>
public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public string Path { get; } = path;

    /// <summary>%APPDATA%\HandMouse\settings.json (or the platform equivalent).</summary>
    public static string DefaultPath => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "HandMouse",
        "settings.json");

    /// <summary>
    /// Settings from the file; defaults if it does not exist. A broken file is kept as
    /// <c>settings.json.bak</c> and defaults are used, so the app always starts.
    /// </summary>
    public AppSettings Load()
    {
        if (!File.Exists(Path))
            return new AppSettings();
        try
        {
            var json = File.ReadAllText(Path);
            return JsonSerializer.Deserialize<AppSettings>(json, Options) ?? new AppSettings();
        }
        catch (Exception e) when (e is JsonException or NotSupportedException)
        {
            File.Copy(Path, Path + ".bak", overwrite: true);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
        var tmp = Path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Options));
        File.Move(tmp, Path, overwrite: true); // atomic replace: no half-written settings
    }
}
