using System;
using System.Globalization;
using Microsoft.Maui.Controls;

namespace MusteriTakip1.Resources.Converters
{
    public sealed class NullOrEmptyToBoolConverter : IValueConverter
    {
        // value: object?  | parameter: object? | culture: CultureInfo?
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            var s = value?.ToString();
            return !string.IsNullOrWhiteSpace(s);
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo? culture)
        {
            // Bool -> string boş/dolu geriye çevirmiyoruz; tek yönlü kullanım.
            return Binding.DoNothing;
        }
    }
}
