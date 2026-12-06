namespace HandMouse.Core.Settings;

/// <summary>
/// Current settings shared by the whole app. Every change is saved at once and announced, so
/// settings apply immediately without a "Save" button (ADR 0022).
/// </summary>
public sealed class SettingsService(SettingsStore store, AppSettings initial)
{
    private readonly object _gate = new();

    public AppSettings Current { get; private set; } = initial;

    /// <summary>(old, new) after every change.</summary>
    public event Action<AppSettings, AppSettings>? Changed;

    public static SettingsService Load(SettingsStore store) => new(store, store.Load());

    public void Update(Func<AppSettings, AppSettings> change)
    {
        AppSettings old, updated;
        lock (_gate)
        {
            old = Current;
            updated = change(old);
            if (updated == old)
                return;
            Current = updated;
            store.Save(updated);
        }

        Changed?.Invoke(old, updated);
    }

    public void ResetToDefaults() => Update(_ => new AppSettings());
}
