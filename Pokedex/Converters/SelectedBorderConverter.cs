using System;
using System.Globalization;
using Avalonia;
using Avalonia.Data.Converters;

namespace Pokedex.Converters;

// Thick white outline for the game that is currently selected
public class SelectedBorderConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        new Thickness(value is true ? 4 : 0);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
