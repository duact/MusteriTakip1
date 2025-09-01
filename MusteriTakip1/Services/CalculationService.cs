// Path: Services/CalculationService.cs
using System;
using System.Globalization;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Sipariş formlarındaki fiyat ve miktar hesaplamaları için ortak servis.
    /// Böylece aynı hesaplama farklı dosyalara kopyalanmaz.
    /// </summary>
    public static class CalculationService
    {
        /// <summary>
        /// Genişlik (cm) ve yükseklik (cm) değerinden m² miktar hesaplar.
        /// </summary>
        public static decimal CalculateArea(decimal widthCm, decimal heightCm)
        {
            if (widthCm <= 0 || heightCm <= 0)
                return 0m;

            // cm² → m²
            return (widthCm / 100m) * (heightCm / 100m);
        }

        /// <summary>
        /// Birim fiyat * miktar → toplam tutar.
        /// </summary>
        public static decimal CalculateAmount(decimal unitPrice, decimal quantity)
        {
            if (unitPrice <= 0 || quantity <= 0)
                return 0m;

            return unitPrice * quantity;
        }

        /// <summary>
        /// Genel toplam, ön ödeme ve kalan ödeme hesaplama.
        /// </summary>
        public static (decimal Subtotal, decimal VatAmount, decimal GrandTotal, decimal Remaining)
            CalculateTotals(decimal subtotal, decimal vatRatePercent, decimal prepayment)
        {
            if (subtotal < 0) subtotal = 0m;
            if (vatRatePercent < 0) vatRatePercent = 0m;
            if (prepayment < 0) prepayment = 0m;

            var vatAmount = subtotal * (vatRatePercent / 100m);
            var grandTotal = subtotal + vatAmount;
            var remaining = Math.Max(0m, grandTotal - prepayment);

            return (subtotal, vatAmount, grandTotal, remaining);
        }

        /// <summary>
        /// Bir değeri para birimi formatında döndürür (varsayılan: nl-NL).
        /// </summary>
        public static string FormatCurrency(decimal value, string cultureName = "nl-NL")
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            return value.ToString("C", culture);
        }

        /// <summary>
        /// Bir sayıyı metrik ölçü formatında (örn: 0.##) döndürür.
        /// </summary>
        public static string FormatQuantity(decimal value, string format = "0.##")
        {
            return value <= 0 ? string.Empty : value.ToString(format, CultureInfo.InvariantCulture);
        }
    }
}
