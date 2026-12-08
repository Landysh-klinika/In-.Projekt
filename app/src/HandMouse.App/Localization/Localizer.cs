using System;
using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace HandMouse.App.Localization;

/// <summary>
/// UI strings in Polish (default), Russian and English, switchable at runtime without a restart
/// (REQ §8, ADR 0021, 0039). Strings live in <c>Resources/Strings*.resx</c>.
/// </summary>
public sealed class Localizer : INotifyPropertyChanged
{
    public static readonly string[] Languages = ["pl", "ru", "en"];

    private static readonly ResourceManager Resources =
        new("HandMouse.App.Resources.Strings", typeof(Localizer).Assembly);

    private CultureInfo _culture = CultureInfo.GetCultureInfo("pl");

    public static Localizer Instance { get; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after the language changed (for strings built in view models).</summary>
    public event Action? LanguageChanged;

    public string Language => _culture.TwoLetterISOLanguageName;

    /// <summary>Changes on every language switch; XAML bindings listen to it.</summary>
    public int Version { get; private set; }

    public void SetLanguage(string language)
    {
        if (Array.IndexOf(Languages, language) < 0)
            language = "pl";
        if (language == Language && Version > 0)
            return;
        _culture = CultureInfo.GetCultureInfo(language);
        CultureInfo.CurrentUICulture = _culture;
        Version++;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Version)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        LanguageChanged?.Invoke();
    }

    public string Get(string key) => Resources.GetString(key, _culture) ?? $"[{key}]";

    public string Format(string key, params object[] args) => string.Format(_culture, Get(key), args);
}
