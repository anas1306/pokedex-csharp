using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Pokedex.Converters;

public class StatColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        int stat = value is int i ? i : 0;
        string hex = stat switch
        {
            < 50 => "#F34444",
            < 80 => "#FF7F0F",
            < 100 => "#FFDD57",
            < 120 => "#A0E515",
            _ => "#23CD5E",
        };
        return new SolidColorBrush(Color.Parse(hex));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
