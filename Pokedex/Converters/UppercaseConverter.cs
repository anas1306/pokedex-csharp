using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace Pokedex.Converters;

public class UppercaseConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // The retro font has no accented capitals, so "POKÉMON" would fall back to another font
        return value?.ToString()?.ToUpper().Replace('É', 'E');
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
