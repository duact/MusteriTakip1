// Path: Services/Formatting.cs
using System.Globalization;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Para ve miktar biçimlendirmeleri için tek nokta.
    /// Davranışı değiştirmez; mevcut kod adım adım buna taşınabilir.
    /// </summary>
    public static class Formatting
    {
        /// <summary>
        /// Para birimini kültüre göre biçimlendirir.
        /// null veya &lt;= 0 ise boş döner.
        /// </summary>
        public static string ToCurrency(double? value, CultureInfo culture)
        {
            if (!value.HasValue || value.Value <= 0) return string.Empty;
            return value.Value.ToString("C", culture);
        }

        public static string ToCurrency(decimal? value, CultureInfo culture)
        {
            if (!value.HasValue || value.Value <= 0) return string.Empty;
            return value.Value.ToString("C", culture);
        }

        /// <summary>
        /// “0.##” gibi esnek miktar yazımı.
        /// null veya &lt;= 0 ise boş döner.
        /// </summary>
        public static string ToQuantity(double? value, CultureInfo culture, string format = "0.##")
        {
            if (!value.HasValue || value.Value <= 0) return string.Empty;
            return value.Value.ToString(format, culture);
        }

        public static string ToQuantity(decimal? value, CultureInfo culture, string format = "0.##")
        {
            if (!value.HasValue || value.Value <= 0) return string.Empty;
            return value.Value.ToString(format, culture);
        }
    }
}
