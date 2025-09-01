// Path: Pages/OrderFormPage.Initialization.cs
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using MusteriTakip1.Models;
using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks; // <-- Gerekli: NavigateToMainMenuAsync için

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private void InitCommon(Customer? customer)
        {
            BindingContext = this;

            SummaryList.ItemsSource = _summary;
            _summary.CollectionChanged += (_, __) => { RecalcTotals(); UpdateFinalizeButtons(); };

            RoomPicker.ItemsSource = Localized(RoomsData);
            WindowPicker.ItemsSource = Localized(WindowsData);
            ProductPicker.ItemsSource = Localized(ProductsData);
            PilePicker.ItemsSource = Localized(PilesData);

            InstallationPicker.SelectedIndex = -1;
            BtwPicker.SelectedIndex = 0;

            RoomPicker.SelectedIndex = -1;
            WindowPicker.SelectedIndex = -1;
            ProductPicker.SelectedIndex = -1;
            PilePicker.SelectedIndex = -1;
            AppearancePicker.SelectedIndex = -1;

            SetInitialVisibility();
            ValidateForm(false);

            TodayLabel.Text = DateTime.Now.ToString("d", Thread.CurrentThread.CurrentUICulture);
            CustomerNameCopyLabel.Text = CustomerNameLabel.Text;

            RecalcTotals();
            UpdateFinalizeButtons();
        }

        private void FillCustomerCard(Customer c)
        {
            CustomerNameLabel.Text = $"{Capital(c.FirstName)} {c.LastName?.ToUpperInvariant()}";
            CustomerPhoneLabel.Text = c.Phone ?? "-";
            CustomerAddressLabel.Text = BuildAddressDisplay(c);
            CustomerNameCopyLabel.Text = CustomerNameLabel.Text;
        }

        private static string BuildAddressDisplay(Customer c)
        {
            if (!string.IsNullOrWhiteSpace(c.AddressLine))
                return c.AddressLine.Trim();

            var street = c.StreetAndNo?.Trim();
            var city = c.City?.Trim();
            if (!string.IsNullOrWhiteSpace(street) && !string.IsNullOrWhiteSpace(city))
                return $"{street}, {city}";
            return street ?? city ?? "-";
        }

        private static string Capital(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            s = s.Trim();
            return char.ToUpper(s[0]) + (s.Length > 1 ? s[1..] : string.Empty);
        }

        // Dinamik görünürlük akışı
        private void SetInitialVisibility()
        {
            RoomLabel.IsVisible = true;
            RoomPicker.IsVisible = true;

            WindowLabel.IsVisible = WindowPicker.IsVisible = false;
            ProductLabel.IsVisible = ProductPicker.IsVisible = false;

            ProductNameLabel.IsVisible = ProductNameRow.IsVisible = false;
            ColorLabel.IsVisible = ProductColorEntry.IsVisible = false;
            UnitPriceLabel.IsVisible = UnitPriceEntry.IsVisible = false;

            PileRow.IsVisible = false;
            AppearanceRow.IsVisible = false;

            WidthLabel.IsVisible = WidthEntry.IsVisible = false;
            HeightLabel.IsVisible = HeightEntry.IsVisible = false;

            QuantityLabel.IsVisible = QuantityEntry.IsVisible = false;
            AmountLabel.IsVisible = AmountEntry.IsVisible = false;

            FormNoCaption.IsVisible = false;
            FormNoLabel.IsVisible = false;
        }

        private void UpdateVisibility()
        {
            bool hasRoom = RoomPicker.SelectedIndex >= 0;
            WindowLabel.IsVisible = WindowPicker.IsVisible = hasRoom;

            bool hasWindow = hasRoom && WindowPicker.SelectedIndex >= 0;
            ProductLabel.IsVisible = ProductPicker.IsVisible = hasWindow;

            bool hasProduct = hasWindow && ProductPicker.SelectedIndex >= 0;
            int productIndex = ProductPicker.SelectedIndex;
            bool special = hasProduct && Calc_IsSpecialProduct(productIndex);

            if (!hasProduct)
            {
                ProductNameLabel.IsVisible = ProductNameRow.IsVisible = false;
                ColorLabel.IsVisible = ProductColorEntry.IsVisible = false;
                UnitPriceLabel.IsVisible = UnitPriceEntry.IsVisible = false;
                PileRow.IsVisible = false;
                AppearanceRow.IsVisible = false;
                WidthLabel.IsVisible = WidthEntry.IsVisible = false;
                HeightLabel.IsVisible = HeightEntry.IsVisible = false;
                QuantityLabel.IsVisible = QuantityEntry.IsVisible = false;
                AmountLabel.IsVisible = AmountEntry.IsVisible = false;
                return;
            }

            ProductNameLabel.IsVisible = ProductNameRow.IsVisible = true;
            ColorLabel.IsVisible = ProductColorEntry.IsVisible = true;
            UnitPriceLabel.IsVisible = UnitPriceEntry.IsVisible = true;

            bool threeFilled =
                !string.IsNullOrWhiteSpace(ProductNameEntry.Text) &&
                !string.IsNullOrWhiteSpace(ProductColorEntry.Text) &&
                Calc_ReadDoubleTr(UnitPriceEntry.Text) > 0;

            if (special)
            {
                PileRow.IsVisible = false;
                AppearanceRow.IsVisible = false;

                bool showDims = threeFilled;
                WidthLabel.IsVisible = WidthEntry.IsVisible = showDims;
                HeightLabel.IsVisible = HeightEntry.IsVisible = showDims;

                bool dimsFilled = showDims &&
                                  Calc_ReadDoubleTr(WidthEntry.Text) > 0 &&
                                  Calc_ReadDoubleTr(HeightEntry.Text) > 0;
                QuantityLabel.IsVisible = QuantityEntry.IsVisible = dimsFilled;
                AmountLabel.IsVisible = AmountEntry.IsVisible = dimsFilled;
            }
            else
            {
                PileRow.IsVisible = threeFilled;

                bool hasPile = threeFilled && PilePicker.SelectedIndex >= 0;
                AppearanceRow.IsVisible = hasPile;

                bool hasAppearance = hasPile && AppearancePicker.SelectedIndex >= 0;
                WidthLabel.IsVisible = WidthEntry.IsVisible = hasAppearance;
                HeightLabel.IsVisible = HeightEntry.IsVisible = hasAppearance;

                bool dimsFilled = hasAppearance &&
                                  Calc_ReadDoubleTr(WidthEntry.Text) > 0 &&
                                  Calc_ReadDoubleTr(HeightEntry.Text) > 0;
                QuantityLabel.IsVisible = QuantityEntry.IsVisible = dimsFilled;
                AmountLabel.IsVisible = AmountEntry.IsVisible = dimsFilled;
            }
        }

        /// <summary>
        /// Numara dağıtımı: normal satırlar 1..N, servis satırı (varsa) N+1 ve en altta.
        /// </summary>
        private void Renumber()
        {
            int next = 1;
            foreach (var ln in _summary.Where(x => !x.IsService))
                ln.No = next++;

            var service = _summary.FirstOrDefault(x => x.IsService);
            if (service != null)
            {
                service.No = next;
                _summary.Remove(service);
                _summary.Add(service);
            }
        }

        private void ResetFormForNextItem()
        {
            RoomPicker.SelectedIndex = -1;
            WindowPicker.SelectedIndex = -1;
            ProductPicker.SelectedIndex = -1;
            PilePicker.SelectedIndex = -1;
            AppearancePicker.SelectedIndex = -1;

            ProductNameEntry.Text = string.Empty;
            ProductColorEntry.Text = string.Empty;
            UnitPriceEntry.Text = string.Empty;
            WidthEntry.Text = string.Empty;
            HeightEntry.Text = string.Empty;
            QuantityEntry.Text = string.Empty;
            AmountEntry.Text = string.Empty;

            SetInitialVisibility();
            ValidateForm(false);
        }

        private void UpdateFinalizeButtons()
        {
            BtnToMeasure.IsEnabled = BtnMeasured.IsEnabled = IsFinalizeReady(out _);
        }

        private bool IsFinalizeReady(out string message)
        {
            if (!_summary.Any(x => !x.IsService))
            {
                message = "Sipariş özeti boş.";
                return false;
            }
            if (BtwPicker.SelectedIndex < 0)
            {
                message = "BTW seçiniz.";
                return false;
            }
            if (_lastGrandTotal <= 0)
            {
                message = "Genel toplam hesaplanamadı.";
                return false;
            }
            message = "";
            return true;
        }

        private async Task NavigateToMainMenuAsync()
        {
            try { await Shell.Current.GoToAsync("//menu"); }
            catch
            {
                try { await Navigation.PopToRootAsync(); }
                catch { }
            }
        }
    }
}
