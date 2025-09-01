// Path: Pages/OrderFormPage.Calculations.cs
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;

namespace MusteriTakip1.Pages
{
    /// <summary>
    /// OrderFormPage için hesaplama yardımcıları.
    /// Çakışmayı önlemek için metotlar "Calc_*" önekiyle adlandırıldı.
    /// </summary>
    public partial class OrderFormPage : ContentPage
    {
        /// <summary>
        /// Ürün indexinin özel tip (Sineklik/Jaluzi) olup olmadığını verir.
        /// </summary>
        internal static bool Calc_IsSpecialProduct(int productIndex)
            => productIndex == 2 /* Sineklik */ || productIndex == 3 /* Jaluzi */;

        /// <summary>
        /// Miktar ve tutarı hesaplar.
        /// Perde/Tül için pile katsayısı kullanılır; özel ürünlerde (Sineklik/Jaluzi) qty=1, amount=unit.
        /// </summary>
        internal static (double quantity, double amount) Calc_QuantityAndAmount(
            double widthCm, double heightCm, double unitPrice, int productIndex, int pileIndex)
        {
            if (unitPrice <= 0) return (0, 0);

            if (Calc_IsSpecialProduct(productIndex))
            {
                // Özel ürünler: adet bazlı
                return (1, unitPrice);
            }

            // Perde/Tül: metraj * pile katsayısı
            if (widthCm > 0 && heightCm > 0)
            {
                double factor = pileIndex switch
                {
                    1 => 1.9,      // Tek Pile
                    2 => 2.4,      // Çift Pile
                    0 or 3 => 3.0, // Dalga/Düz
                    _ => 3.0
                };
                var qty = (widthCm / 100.0) * factor;
                var amt = unitPrice * qty;
                return (qty, amt);
            }

            return (0, 0);
        }

        /// <summary>
        /// BTW metnine göre vergi oranı (örn: "%21"→0.21, "%0"→0.0).
        /// </summary>
        internal static double Calc_VatRateFromText(string? btwText)
        {
            if (string.IsNullOrWhiteSpace(btwText)) return 0.21;
            btwText = btwText.Trim();
            if (btwText.Contains('2')) return 0.21;
            if (btwText.Contains('0')) return 0.0;
            return 0.21;
        }

        /// <summary>
        /// Toplamlar: ara toplam, KDV, genel toplam ve kalan ödeme.
        /// </summary>
        internal static (double subtotal, double vat, double grand, double remaining) Calc_Totals(
            double subtotal, string? btwText, double prepayment)
        {
            if (subtotal < 0) subtotal = 0;
            if (prepayment < 0) prepayment = 0;

            var rate = Calc_VatRateFromText(btwText);
            var vat = Math.Round(subtotal * rate, 2);
            var grand = subtotal + vat;
            var remaining = Math.Max(0, grand - prepayment);
            return (subtotal, vat, grand, remaining);
        }

        /// <summary>
        /// Ray/Montaj servis satırı tutarını hesaplar.
        /// InstallationPicker.SelectedIndex: 0=yok, 1=ray, 2=ray+montaj
        /// </summary>
        internal static double Calc_ServiceAmount(
            IEnumerable<(double WidthCm, bool IsService)> lines, int installationIndex)
        {
            if (installationIndex < 1 || installationIndex > 2) return 0.0;

            // Toplam metre: genişlik (cm) / 100, sadece servis-dışı satırlardan
            double totalMeters = lines.Where(x => !x.IsService).Sum(x => x.WidthCm / 100.0);

            double coeff = installationIndex == 1 ? 12.5
                         : installationIndex == 2 ? 25.0
                         : 0.0;

            return Math.Round(totalMeters * coeff, 2);
        }

        /// <summary>
        /// Yerel TR girişlerini kayan nokta sayıya çevirir (boşta 0).
        /// DÜZELTME: "240.5" gibi noktalı ondalık girilmişse önce InvariantCulture ile parse edilir;
        /// aksi halde tr-TR ile, sonra yine invariant fallback yapılır.
        /// </summary>
        internal static double Calc_ReadDoubleTr(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0;

            text = text.Trim();
            var tr = CultureInfo.GetCultureInfo("tr-TR");
            var inv = CultureInfo.InvariantCulture;

            // Heuristik:
            //  - Sadece '.' içeriyorsa (',' yoksa) => büyük olasılıkla nokta-ondalık: önce invariant dene
            if (text.Contains('.') && !text.Contains(','))
            {
                if (double.TryParse(text, NumberStyles.Any, inv, out var v1)) return v1;

                // ikinci şans: '.' → ',' çevirip tr-TR ile dene
                var t2 = text.Replace('.', ',');
                if (double.TryParse(t2, NumberStyles.Any, tr, out var v2)) return v2;
            }
            else
            {
                // Normal akış: tr-TR, sonra invariant
                if (double.TryParse(text, NumberStyles.Any, tr, out var v3)) return v3;
                if (double.TryParse(text, NumberStyles.Any, inv, out var v4)) return v4;

                // son çare: tüm ',' → '.' yapıp invariant
                var t3 = text.Replace(',', '.');
                if (double.TryParse(t3, NumberStyles.Any, inv, out var v5)) return v5;
            }

            return 0;
        }

        /// <summary>
        /// Para birimi formatı (nl-NL).
        /// </summary>
        internal static string Calc_FormatCurrency(double value, string culture = "nl-NL")
        {
            var nl = CultureInfo.GetCultureInfo(culture);
            return value.ToString("C", nl);
        }

        /// <summary>
        /// Ölçü/Adet formatı (0.##).
        /// </summary>
        internal static string Calc_FormatQuantity(double value, string format = "0.##")
            => value <= 0 ? string.Empty : value.ToString(format, CultureInfo.GetCultureInfo("tr-TR"));
    }
}
