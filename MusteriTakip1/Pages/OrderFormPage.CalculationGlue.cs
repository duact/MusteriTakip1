// Path: Pages/OrderFormPage.CalculationGlue.cs
using Microsoft.Maui.Controls;
using System;
using System.Globalization;
using System.Linq;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private void Recalculate()
        {
            var unit = Calc_ReadDoubleTr(UnitPriceEntry.Text);
            var width = Calc_ReadDoubleTr(WidthEntry.Text);
            var height = Calc_ReadDoubleTr(HeightEntry.Text);

            int productIndex = ProductPicker.SelectedIndex;
            int pileIndex = PilePicker.SelectedIndex;

            var (qty, amount) = Calc_QuantityAndAmount(width, height, unit, productIndex, pileIndex);

            var tr = CultureInfo.GetCultureInfo("tr-TR");
            QuantityEntry.Text = qty <= 0 ? "" : qty.ToString("0.##", tr);
            AmountEntry.Text = amount <= 0 ? "" : amount.ToString("0.##", tr);
        }

        private OrderLine? BuildCurrentLine()
        {
            int roomIdx = RoomPicker.SelectedIndex;
            int windowIdx = WindowPicker.SelectedIndex;
            int productIdx = ProductPicker.SelectedIndex;
            int pileIdx = PilePicker.SelectedIndex;
            int appIdx = AppearancePicker.SelectedIndex;

            if (roomIdx < 0 || windowIdx < 0 || productIdx < 0) return null;

            bool isSpecial = Calc_IsSpecialProduct(productIdx);
            var pileDisp = isSpecial ? "-" : (pileIdx >= 0 ? Choose(PilesData[pileIdx]) : "-");
            var appearanceDisp = isSpecial ? "-" : (appIdx >= 0 ? Choose(AppearanceData[appIdx]) : "-");

            var name = ProductNameEntry.Text?.Trim() ?? "";
            var color = ProductColorEntry.Text?.Trim() ?? "";
            var width = Calc_ReadDoubleTr(WidthEntry.Text);
            var height = Calc_ReadDoubleTr(HeightEntry.Text);
            var qty = Calc_ReadDoubleTr(QuantityEntry.Text);
            var unit = Calc_ReadDoubleTr(UnitPriceEntry.Text);
            var amount = Calc_ReadDoubleTr(AmountEntry.Text);

            if (unit <= 0 || qty <= 0) return null;

            var roomDisp = Choose(RoomsData[roomIdx]);
            var windowDisp = Choose(WindowsData[windowIdx]);
            var productDisp = Choose(ProductsData[productIdx]);

            var desc = $"{roomDisp} / {windowDisp} — {productDisp}"
                       + $"{(string.IsNullOrWhiteSpace(name) ? "" : $" • {name}")}"
                       + $"{(string.IsNullOrWhiteSpace(color) ? "" : $" ({color})")}"
                       + $" • {width:0.##}×{height:0.##} cm • {qty:0.##} {(isSpecial ? "adet" : "m")}";

            var nl = CultureInfo.GetCultureInfo("nl-NL");
            var tr = CultureInfo.GetCultureInfo("tr-TR");

            return new OrderLine
            {
                No = 0,
                Room = roomDisp,
                Window = windowDisp,
                Product = productDisp,
                ProductName = name,
                Color = color,
                Pile = pileDisp,
                Appearance = appearanceDisp,
                WidthCm = width,
                HeightCm = height,
                Quantity = qty,
                UnitPrice = unit,
                Amount = amount,
                Description = desc,

                // PARA
                FormattedUnitPrice = unit > 0 ? unit.ToString("C", nl) : "",
                FormattedAmount = amount > 0 ? amount.ToString("C", nl) : "",
                // Miktar TR biçiminde
                FormattedQuantity = qty > 0 ? qty.ToString("0.##", tr) : "",

                // ÖLÇÜ — özet satırında ondalıklı görünsün
                FormattedWidth = width > 0 ? width.ToString("0.##", tr) : "",
                FormattedHeight = height > 0 ? height.ToString("0.##", tr) : "",

                IsService = false
            };
        }

        private void RecalcTotals()
        {
            var nl = CultureInfo.GetCultureInfo("nl-NL");

            double subtotal = _summary.Sum(x => x.Amount);
            var (st, vat, grand, _) =
                Calc_Totals(subtotal,
                            (BtwPicker.SelectedItem ?? "%21").ToString(),
                            Calc_ReadDoubleTr(PrepaymentEntry.Text));

            _lastSubtotal = st;
            _lastVat = vat;
            _lastGrandTotal = grand;

            SubtotalLabel.Text = st.ToString("C", nl);
            VatAmountLabel.Text = vat.ToString("C", nl);
            GrandTotalLabel.Text = grand.ToString("C", nl);
            GrandTotalLeftLabel.Text = grand.ToString("C", nl);

            double prepayment = Calc_ReadDoubleTr(PrepaymentEntry.Text);
            double remaining = System.Math.Max(0, grand - prepayment);
            RemainingAmountLabel.Text = remaining.ToString("C", nl);
        }

        // -- Yardımcı: tüm eski servis satırlarını temizle (hem IsService==true hem de metinle eklenmiş eski satırlar)
        private void RemoveAllServiceLines()
        {
            for (int i = _summary.Count - 1; i >= 0; i--)
            {
                var ln = _summary[i];
                if (ln.IsService)
                {
                    _summary.RemoveAt(i);
                    continue;
                }

                var p = (ln.Product ?? string.Empty).ToLowerInvariant();
                // Eski verilerde IsService=false kalmış olabilir → ad/metinden yakala
                bool looksService =
                    p.Contains("ray + montaj") ||
                    p.Contains("ray ve montaj") ||
                    p.Contains("rail + montage") ||
                    p.Contains("sadece ray") ||
                    p.Equals("ray/montaj") ||
                    p.Equals("ray") ||
                    p.Equals("montaj");

                if (looksService)
                    _summary.RemoveAt(i);
            }
        }

        // === Servis (Ray/Montaj) satırını yeniden oluştur ===
        // 0) "Ray ve montaj yok"  -> not, tutar=0
        // 1) "Sadece ray"         -> toplam genişlik (m) * 12.5
        // 2) "Ray ve montaj"      -> toplam genişlik (m) * 25
        // Tek satır, her zaman listenin EN ALTINDA.
        private void RebuildServiceLine()
        {
            int idx = InstallationPicker.SelectedIndex;

            // Tüm önceki servis satırlarını temizle (çoğalma engeli)
            RemoveAllServiceLines();

            // Seçim yapılmadıysa yalnızca toplamları güncelle
            if (idx < 0)
            {
                Renumber();
                RecalcTotals();
                return;
            }

            // Toplam metre: sadece servis-dışı satırlar (cm -> m)
            double totalMeters = _summary.Where(x => !x.IsService)
                                         .Sum(x => x.WidthCm / 100.0);

            double coeff = idx == 1 ? 12.5 : idx == 2 ? 25.0 : 0.0;
            double amount = System.Math.Round(totalMeters * coeff, 2);

            string product = idx switch
            {
                0 => "Ray/Montaj",
                1 => "Sadece Ray",
                2 => "Ray + Montaj",
                _ => "Ray/Montaj"
            };

            string desc = idx switch
            {
                0 => T("Ray ve montaj yok", "Geen rail/montage", "No rail/installation"),
                1 => T($"Toplam ray: {totalMeters:0.##} m",
                       $"Totaal rail: {totalMeters:0.##} m",
                       $"Total rail: {totalMeters:0.##} m"),
                2 => T($"Ray + montaj: {totalMeters:0.##} m",
                       $"Rail + montage: {totalMeters:0.##} m",
                       $"Rail + installation: {totalMeters:0.##} m"),
                _ => ""
            };

            var nl = CultureInfo.GetCultureInfo("nl-NL");
            var service = new OrderLine
            {
                IsService = true,
                Room = "-",
                Window = "-",
                Product = product,
                ProductName = desc,
                Color = "-",
                Pile = "-",
                Appearance = "-",
                WidthCm = 0,
                HeightCm = 0,
                Quantity = 0,
                UnitPrice = 0,
                Amount = amount,
                Description = desc,
                FormattedUnitPrice = "",
                FormattedQuantity = "",
                FormattedAmount = amount.ToString("C", nl)
            };

            // Daima listenin SONUNA ekle
            _summary.Add(service);

            // Numara: normal satırlar 1..N, servis N+1
            Renumber();
            RecalcTotals();
        }
    }
}
