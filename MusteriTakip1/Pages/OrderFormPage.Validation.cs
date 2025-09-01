// Path: Pages/OrderFormPage.Validation.cs
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private bool ValidateForm(bool showErrors = true)
        {
            var errors = new System.Collections.Generic.List<string>();

            void Mark(VisualElement input, bool invalid)
            {
                input.BackgroundColor = invalid
                    ? Color.FromArgb("#FFF0F0")
                    : Colors.Transparent;
            }

            bool okRoom = RoomPicker.SelectedIndex >= 0;
            Mark(RoomPicker, !okRoom);
            if (!okRoom) errors.Add("Oda seçimi zorunludur.");

            if (WindowLabel.IsVisible)
            {
                bool okWindow = WindowPicker.SelectedIndex >= 0;
                Mark(WindowPicker, !okWindow);
                if (!okWindow) errors.Add("Cam seçimi zorunludur.");
            }
            else Mark(WindowPicker, false);

            bool okProduct = ProductLabel.IsVisible && ProductPicker.SelectedIndex >= 0;
            Mark(ProductPicker, !okProduct);
            if (!okProduct) errors.Add("Ürün seçimi zorunludur.");

            int productIndex = ProductPicker.SelectedIndex;
            bool special = okProduct && Calc_IsSpecialProduct(productIndex);

            if (okProduct && special)
            {
                bool okUnit = Calc_ReadDoubleTr(UnitPriceEntry.Text) > 0;
                Mark(UnitPriceEntry, !okUnit);
                if (!okUnit) errors.Add("Birim fiyat geçerli bir sayı olmalıdır.");

                if (WidthLabel.IsVisible || HeightLabel.IsVisible)
                {
                    bool okW = Calc_ReadDoubleTr(WidthEntry.Text) > 0;
                    bool okH = Calc_ReadDoubleTr(HeightEntry.Text) > 0;
                    Mark(WidthEntry, !okW);
                    Mark(HeightEntry, !okH);
                    if (!okW || !okH) errors.Add("Genişlik ve yükseklik pozitif olmalıdır.");
                }

                Mark(ProductNameEntry, false);
                Mark(ProductColorEntry, false);
                Mark(PilePicker, false);
                Mark(AppearancePicker, false);
            }
            else if (okProduct && !special)
            {
                bool okName = !string.IsNullOrWhiteSpace(ProductNameEntry.Text);
                bool okColor = !string.IsNullOrWhiteSpace(ProductColorEntry.Text);
                bool okUnit = Calc_ReadDoubleTr(UnitPriceEntry.Text) > 0;

                Mark(ProductNameEntry, !okName);
                Mark(ProductColorEntry, !okColor);
                Mark(UnitPriceEntry, !okUnit);

                if (!okName) errors.Add("Ürün adı zorunludur.");
                if (!okColor) errors.Add("Renk zorunludur.");
                if (!okUnit) errors.Add("Birim fiyat geçerli bir sayı olmalıdır.");

                bool okPile = PileRow.IsVisible ? PilePicker.SelectedIndex >= 0 : true;
                Mark(PilePicker, PileRow.IsVisible && !okPile);
                if (PileRow.IsVisible && !okPile) errors.Add("Pile seçimi zorunludur.");

                bool okAppearance = AppearanceRow.IsVisible ? AppearancePicker.SelectedIndex >= 0 : true;
                Mark(AppearancePicker, AppearanceRow.IsVisible && !okAppearance);
                if (AppearanceRow.IsVisible && !okAppearance) errors.Add("Görünüş seçimi zorunludur.");

                if (WidthLabel.IsVisible)
                {
                    bool okW = Calc_ReadDoubleTr(WidthEntry.Text) > 0;
                    bool okH = Calc_ReadDoubleTr(HeightEntry.Text) > 0;
                    Mark(WidthEntry, !okW);
                    Mark(HeightEntry, !okH);
                    if (!okW || !okH) errors.Add("Genişlik ve yükseklik pozitif olmalıdır.");
                }
                else
                {
                    Mark(WidthEntry, false);
                    Mark(HeightEntry, false);
                }
            }

            bool valid = errors.Count == 0;
            AddButton.IsEnabled = valid;

            if (showErrors)
            {
                ValidationSummary.IsVisible = !valid;
                ValidationSummary.Text = valid
                    ? string.Empty
                    : "Lütfen aşağıdaki alanları doldurun/düzeltin:\n• " + string.Join("\n• ", errors);
            }
            else
            {
                if (valid)
                {
                    ValidationSummary.IsVisible = false;
                    ValidationSummary.Text = string.Empty;
                }
            }

            return valid;
        }
    }
}
