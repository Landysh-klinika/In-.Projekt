namespace HandMouse.Core.Viewers;

/// <summary>Volume of the video / audio player in percent, 0..100 (ADR 0040).</summary>
public static class MediaVolume
{
    public const int Max = 100;

    /// <summary>Change of one arrow-key press.</summary>
    public const int Step = 5;

    public static int Clamp(int volume) => Math.Clamp(volume, 0, Max);

    /// <summary>Volume after <paramref name="steps"/> key presses (negative = quieter).</summary>
    public static int Change(int volume, int steps) => Clamp(Clamp(volume) + steps * Step);
}
