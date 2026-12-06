namespace HandMouse.App.ViewModels.Viewers;

/// <summary>A type without a viewer yet (DOCX, ADR 0025) or a file that could not be opened.</summary>
public sealed class PlaceholderContentViewModel(string iconKey, string message) : ViewerContentViewModel
{
    public string IconKey { get; } = iconKey;

    public string Message { get; } = message;
}
