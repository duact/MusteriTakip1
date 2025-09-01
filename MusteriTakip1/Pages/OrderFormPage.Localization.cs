// Path: Pages/OrderFormPage.Localization.cs
using Microsoft.Maui.Controls;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        // Kalıcı için sabit değerler (ray & montaj)
        private const string INSTALL_NONE = "Ray ve montaj yok";
        private const string INSTALL_RAIL = "Sadece ray";
        private const string INSTALL_BOTH = "Ray ve montaj";

        // Çok dilli veri sözlükleri (TR, NL, EN)
        private static readonly (string tr, string nl, string en)[] RoomsData =
        {
            ("Salon","Woonkamer","Living room"),
            ("Yatak Odası 1","Slaapkamer 1","Bedroom 1"),
            ("Yatak Odası 2","Slaapkamer 2","Bedroom 2"),
            ("Yatak Odası 3","Slaapkamer 3","Bedroom 3"),
            ("Yatak Odası 4","Slaapkamer 4","Bedroom 4"),
            ("Mutfak","Keuken","Kitchen"),
            ("Hol","Hal","Hall"),
            ("Çatı Katı","Zolder","Attic"),
        };

        private static readonly (string tr, string nl, string en)[] WindowsData =
        {
            ("Cam1","Raam1","Window1"),
            ("Cam2","Raam2","Window2"),
            ("Cam3","Raam3","Window3"),
            ("Cam4","Raam4","Window4"),
            ("Cam5","Raam5","Window5"),
        };

        private static readonly (string tr, string nl, string en)[] ProductsData =
        {
            ("Tül Perde","Vitrage","Sheer curtain"),
            ("Perde","Gordijn","Curtain"),
            ("Sineklik","Hor","Insect screen"),
            ("Jaluzi","Jaloezie","Venetian blind"),
        };

        private static readonly (string tr, string nl, string en)[] PilesData =
        {
            ("Dalga Pile","Waveplooi","Wave pleat"),
            ("Tek Pile","Enkele plooi","Single pleat"),
            ("Çift Pile","Dubbele plooi","Double pleat"),
            ("Düz Pile","Platte plooi","Flat pleat"),
        };

        private static readonly (string tr, string nl, string en)[] AppearanceData =
        {
            ("Tek Parça","Enkel deel","Single panel"),
            ("Çift Parça","Dubbel deel","Double panel"),
        };

        // Çeviri yardımcıları
        private static string T(string tr, string nl, string en) =>
            Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName switch
            {
                "nl" => nl,
                "en" => en,
                _ => tr
            };

        private static string Choose((string tr, string nl, string en) x) => T(x.tr, x.nl, x.en);

        private static string[] Localized((string tr, string nl, string en)[] data)
            => data.Select(Choose).ToArray();

        private static int IndexFromAny((string tr, string nl, string en)[] data, string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return -1;
            for (int i = 0; i < data.Length; i++)
            {
                var d = data[i];
                if (value.Equals(d.tr, StringComparison.OrdinalIgnoreCase) ||
                    value.Equals(d.nl, StringComparison.OrdinalIgnoreCase) ||
                    value.Equals(d.en, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private static string LocalizeFromAny((string tr, string nl, string en)[] data, string value)
        {
            var i = IndexFromAny(data, value);
            return i >= 0 ? Choose(data[i]) : value;
        }

        private void ReloadTexts()
        {
            Title = T("Sipariş Formu", "Bestelformulier", "Order Form");

            CustomerCardTitleLabel.Text = T("Müşteri Bilgileri", "Klantgegevens", "Customer Info");
            DateCaptionLabel.Text = T("Tarih", "Datum", "Date");
            BtnPrintForm.Text = T("Yazdır", "Afdrukken", "Print");

            AddItemTitleLabel.Text = T("urun ekle", "product toevoegen", "add item");

            RoomLabel.Text = T("Oda", "Kamer", "Room");
            WindowLabel.Text = T("Cam", "Raam", "Window");
            ProductLabel.Text = T("Ürün", "Product", "Product");
            ProductNameLabel.Text = T("Ürün Adı", "Productnaam", "Product name");
            CatalogButton.Text = T("Katalog", "Catalogus", "Catalog");
            ColorLabel.Text = T("Renk", "Kleur", "Color");
            UnitPriceLabel.Text = T("Birim Fiyat", "Eenheidsprijs", "Unit price");
            PileCaptionLabel.Text = T("Pile", "Plooi", "Pleat");
            AppearanceCaptionLabel.Text = T("Görünüş", "Uiterlijk", "Appearance");
            WidthLabel.Text = T("Genişlik (cm)", "Breedte (cm)", "Width (cm)");
            HeightLabel.Text = T("Yükseklik (cm)", "Hoogte (cm)", "Height (cm)");
            QuantityLabel.Text = T("Miktar", "Hoeveelheid", "Quantity");
            AmountLabel.Text = T("Tutar", "Bedrag", "Amount");

            AddButton.Text = T("Ekle", "Toevoegen", "Add");

            SummaryTitleLabel.Text = T("siparis ozeti", "besteloverzicht", "order summary");
            HdrRoom.Text = T("Oda", "Kamer", "Room");
            HdrWindow.Text = T("Cam", "Raam", "Window");
            HdrProduct.Text = T("Ürün", "Product", "Product");
            HdrProductName.Text = T("Ürün Adı", "Productnaam", "Product name");
            HdrColor.Text = T("Renk", "Kleur", "Color");
            HdrUnitPrice.Text = T("Birim Fiyat", "Eenheidsprijs", "Unit price");
            HdrPile.Text = T("Pile", "Plooi", "Pleat");
            HdrAppearance.Text = T("Görünüş", "Uiterlijk", "Appearance");
            HdrWidth.Text = T("Genişlik", "Breedte", "Width");
            HdrHeight.Text = T("Yükseklik", "Hoogte", "Height");
            HdrQty.Text = T("Miktar", "Aantal", "Qty");
            HdrAmount.Text = T("Tutar", "Bedrag", "Amount");
            HdrTools.Text = T("Araçlar", "Acties", "Actions");

            InstallationSectionLabel.Text = T("ray ve montaj", "rail & montage", "rail & installation");
            InstallationChoiceCaption.Text = T("Seçim", "Keuze", "Choice");

            // Picker seçeneklerini aktif dile göre yeniden doldur (seçimi koru)
            var r = RoomPicker.SelectedIndex;
            var w = WindowPicker.SelectedIndex;
            var p = ProductPicker.SelectedIndex;
            var pl = PilePicker.SelectedIndex;
            var ap = AppearancePicker.SelectedIndex;
            var ins = InstallationPicker.SelectedIndex;

            RoomPicker.ItemsSource = Localized(RoomsData);
            WindowPicker.ItemsSource = Localized(WindowsData);
            ProductPicker.ItemsSource = Localized(ProductsData);
            PilePicker.ItemsSource = Localized(PilesData);

            if (r >= 0) RoomPicker.SelectedIndex = r;
            if (w >= 0) WindowPicker.SelectedIndex = w;
            if (p >= 0) ProductPicker.SelectedIndex = p;
            if (pl >= 0) PilePicker.SelectedIndex = pl;

            AppearancePicker.Items.Clear();
            foreach (var a in Localized(AppearanceData)) AppearancePicker.Items.Add(a);
            AppearancePicker.SelectedIndex = ap >= 0 && ap < AppearancePicker.Items.Count ? ap : -1;

            InstallationPicker.Items.Clear();
            InstallationPicker.Items.Add(T("Ray ve montaj yok", "Geen rail/montage", "No rail/installation"));
            InstallationPicker.Items.Add(T("Sadece ray", "Alleen rail", "Rail only"));
            InstallationPicker.Items.Add(T("Ray ve montaj", "Rail + montage", "Rail + installation"));
            InstallationPicker.SelectedIndex = ins >= 0 && ins < InstallationPicker.Items.Count ? ins : -1;

            TotalsSectionLabel.Text = T("genel toplam", "totaaloverzicht", "totals");
            GrandTotalLeftCaptionLabel.Text = T("Genel Toplam", "Totaal", "Total");
            PrepaymentCaptionLabel.Text = T("Ön Ödeme", "Vooruitbetaling", "Prepayment");
            RemainingCaptionLabel.Text = T("Kalan Ödeme", "Restbetaling", "Remaining");

            SubtotalCaptionLabel.Text = T("Toplam", "Subtotaal", "Subtotal");
            BtwCaptionLabel.Text = "BTW";
            GrandTotalRightCaptionLabel.Text = T("Genel Toplam", "Totaal", "Grand Total");

            CustomerFooterCaptionLabel.Text = T("Müşteri", "Klant", "Customer");
            SignatureCaptionLabel.Text = T("İmza", "Handtekening", "Signature");

            BtnToMeasure.Text = T("Ölçü Alınacak", "Te meten", "To measure");
            BtnMeasured.Text = T("Ölçü Alındı", "Gemeten", "Measured");
            BtnPrintBon.Text = T("Bonları Yazdır", "Bonnen afdrukken", "Print slips");

            TodayLabel.Text = DateTime.Now.ToString("d", Thread.CurrentThread.CurrentUICulture);

            // Özet satırlarını da mevcut dile çevir
            foreach (var ln in _summary.Where(x => !x.IsService))
            {
                ln.Room = LocalizeFromAny(RoomsData, ln.Room);
                ln.Window = LocalizeFromAny(WindowsData, ln.Window);
                ln.Product = LocalizeFromAny(ProductsData, ln.Product);
                ln.Pile = LocalizeFromAny(PilesData, ln.Pile);
                ln.Appearance = LocalizeFromAny(AppearanceData, ln.Appearance);
            }
        }
    }
}
