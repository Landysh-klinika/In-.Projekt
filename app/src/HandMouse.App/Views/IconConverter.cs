using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace HandMouse.App.Views;

/// <summary>
/// Resource key like <c>Icon.thumbs_up</c> -> geometry from <c>Assets/GestureIcons.axaml</c>
/// (outline icons, ADR 0023). Empty or unknown key -> null (nothing drawn).
/// </summary>
public sealed class IconConverter : IValueConverter
{
    public static readonly IconConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string { Length: > 0 } key
        && Application.Current?.TryGetResource(key, Application.Current.ActualThemeVariant, out var resource) == true
            ? resource as Geometry
            : null;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
