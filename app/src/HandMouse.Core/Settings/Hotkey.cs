namespace HandMouse.Core.Settings;

[Flags]
public enum HotkeyModifiers
{
    None = 0,
    Alt = 1,
    Ctrl = 2,
    Shift = 4,
    Win = 8,
}

/// <summary>
/// A keyboard shortcut like <c>Ctrl+Alt+G</c> (REQ §1.4, ADR 0021). Key names: A-Z, 0-9, F1-F24,
/// Space, Pause, Insert, Home, End, PageUp, PageDown. At least one of Ctrl / Alt / Win is required,
/// so the global hotkey does not steal ordinary typing.
/// </summary>
public sealed record Hotkey(HotkeyModifiers Modifiers, string Key)
{
    private static readonly string[] NamedKeys = ["Space", "Pause", "Insert", "Home", "End", "PageUp", "PageDown"];

    public static bool TryParse(string? text, out Hotkey? hotkey)
    {
        hotkey = null;
        if (string.IsNullOrWhiteSpace(text))
            return false;
        var parts = text.Split('+', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2)
            return false;
        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var m = part.ToLowerInvariant() switch
            {
                "ctrl" or "control" => HotkeyModifiers.Ctrl,
                "alt" => HotkeyModifiers.Alt,
                "shift" => HotkeyModifiers.Shift,
                "win" or "meta" => HotkeyModifiers.Win,
                _ => HotkeyModifiers.None,
            };
            if (m == HotkeyModifiers.None || modifiers.HasFlag(m))
                return false;
            modifiers |= m;
        }

        if ((modifiers & (HotkeyModifiers.Ctrl | HotkeyModifiers.Alt | HotkeyModifiers.Win)) == 0)
            return false;
        var key = NormalizeKey(parts[^1]);
        if (key is null)
            return false;
        hotkey = new Hotkey(modifiers, key);
        return true;
    }

    public override string ToString()
    {
        var parts = new List<string>();
        if (Modifiers.HasFlag(HotkeyModifiers.Ctrl))
            parts.Add("Ctrl");
        if (Modifiers.HasFlag(HotkeyModifiers.Alt))
            parts.Add("Alt");
        if (Modifiers.HasFlag(HotkeyModifiers.Shift))
            parts.Add("Shift");
        if (Modifiers.HasFlag(HotkeyModifiers.Win))
            parts.Add("Win");
        parts.Add(Key);
        return string.Join('+', parts);
    }

    private static string? NormalizeKey(string key)
    {
        if (key.Length == 1 && char.IsAsciiLetterOrDigit(key[0]))
            return key.ToUpperInvariant();
        if (key.Length is 2 or 3 && (key[0] is 'F' or 'f') && int.TryParse(key[1..], out var n) && n is >= 1 and <= 24)
            return "F" + n;
        return Array.Find(NamedKeys, k => k.Equals(key, StringComparison.OrdinalIgnoreCase));
    }
}
