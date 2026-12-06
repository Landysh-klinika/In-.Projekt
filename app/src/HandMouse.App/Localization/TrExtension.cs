using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;

namespace HandMouse.App.Localization;

/// <summary>
/// <c>Text="{loc:Tr KeyName}"</c> - a localized string that updates when the language changes.
/// Binds to <see cref="Localizer.Version"/> and looks the key up in the converter.
/// </summary>
public sealed class TrExtension(string key) : MarkupExtension
{
    public string Key { get; set; } = key;

    public override object ProvideValue(IServiceProvider serviceProvider) => new Binding(nameof(Localizer.Version))
    {
        Source = Localizer.Instance,
        Mode = BindingMode.OneWay,
        Converter = KeyConverter.Instance,
        ConverterParameter = Key,
    };

    private sealed class KeyConverter : IValueConverter
    {
        public static readonly KeyConverter Instance = new();

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            Localizer.Instance.Get((string)parameter!);

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
