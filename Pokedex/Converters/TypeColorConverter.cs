using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Pokedex.Converters;

public class TypeColorConverter : IValueConverter
{
    private static readonly Dictionary<string, string> TypeColors = new()
    {
        ["normal"] = "#A8A77A",
        ["fire"] = "#EE8130",
        ["water"] = "#6390F0",
        ["electric"] = "#F7D02C",
        ["grass"] = "#7AC74C",
        ["ice"] = "#96D9D6",
        ["fighting"] = "#C22E28",
        ["poison"] = "#A33EA1",
        ["ground"] = "#E2BF65",
        ["flying"] = "#A98FF3",
        ["psychic"] = "#F95587",
        ["bug"] = "#A6B91A",
        ["rock"] = "#B6A136",
        ["ghost"] = "#735797",
        ["dragon"] = "#6F35FC",
        ["dark"] = "#705746",
        ["steel"] = "#B7B7CE",
        ["fairy"] = "#D685AD",
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        string? name = value?.ToString()?.ToLower();
        string hex = name != null && TypeColors.TryGetValue(name, out var color) ? color : "#68A090";
        return new SolidColorBrush(Color.Parse(hex));
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
