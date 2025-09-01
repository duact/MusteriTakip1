// Path: Pages/OrderFormPage.Models.cs
using Microsoft.Maui.Controls;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private sealed class OrderLine : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler? PropertyChanged;
            private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            private bool Set<T>(ref T field, T value, string name)
            {
                if (EqualityComparer<T>.Default.Equals(field, value)) return false;
                field = value;
                OnPropertyChanged(name);
                return true;
            }

            private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

            private int _no;
            public int No { get => _no; set => Set(ref _no, value, nameof(No)); }

            private string _room = "";
            public string Room { get => _room; set => Set(ref _room, value, nameof(Room)); }

            private string _window = "";
            public string Window { get => _window; set => Set(ref _window, value, nameof(Window)); }

            private string _product = "";
            public string Product
            {
                get => _product;
                set
                {
                    if (Set(ref _product, value, nameof(Product)))
                    {
                        // XAML triggerları için
                        IsService = string.Equals(_product, "Hizmet", System.StringComparison.OrdinalIgnoreCase);
                    }
                }
            }

            private string _productName = "";
            public string ProductName { get => _productName; set => Set(ref _productName, value, nameof(ProductName)); }

            private string _color = "";
            public string Color { get => _color; set => Set(ref _color, value, nameof(Color)); }

            private string _pile = "";
            public string Pile { get => _pile; set => Set(ref _pile, value, nameof(Pile)); }

            private string _appearance = "-";
            public string Appearance { get => _appearance; set => Set(ref _appearance, value, nameof(Appearance)); }

            private double _widthCm;
            public double WidthCm
            {
                get => _widthCm;
                set
                {
                    if (Set(ref _widthCm, value, nameof(WidthCm)))
                        FormattedWidth = _widthCm > 0 ? _widthCm.ToString("0.##", Tr) : "";
                }
            }

            private double _heightCm;
            public double HeightCm
            {
                get => _heightCm;
                set
                {
                    if (Set(ref _heightCm, value, nameof(HeightCm)))
                        FormattedHeight = _heightCm > 0 ? _heightCm.ToString("0.##", Tr) : "";
                }
            }

            private double _quantity;
            public double Quantity
            {
                get => _quantity;
                set
                {
                    if (Set(ref _quantity, value, nameof(Quantity)))
                        FormattedQuantity = _quantity > 0 ? _quantity.ToString("0.##", Tr) : "";
                }
            }

            private double _unitPrice;
            public double UnitPrice
            {
                get => _unitPrice;
                set
                {
                    if (Set(ref _unitPrice, value, nameof(UnitPrice)))
                        FormattedUnitPrice = _unitPrice > 0 ? _unitPrice.ToString("N2", Tr) : "";
                }
            }

            private double _amount;
            public double Amount
            {
                get => _amount;
                set
                {
                    if (Set(ref _amount, value, nameof(Amount)))
                        FormattedAmount = _amount > 0 ? _amount.ToString("N2", Tr) : "";
                }
            }

            private string _description = "";
            public string Description { get => _description; set => Set(ref _description, value, nameof(Description)); }

            // ---- Özet’te biçimlenmiş metin alanları (DIĞER DOSYALARDA SET EDİLEBİLMELİ) ----
            private string _formattedUnitPrice = "";
            public string FormattedUnitPrice { get => _formattedUnitPrice; set => Set(ref _formattedUnitPrice, value, nameof(FormattedUnitPrice)); }

            private string _formattedAmount = "";
            public string FormattedAmount { get => _formattedAmount; set => Set(ref _formattedAmount, value, nameof(FormattedAmount)); }

            private string _formattedQuantity = "";
            public string FormattedQuantity { get => _formattedQuantity; set => Set(ref _formattedQuantity, value, nameof(FormattedQuantity)); }

            private string _formattedWidth = "";
            public string FormattedWidth { get => _formattedWidth; set => Set(ref _formattedWidth, value, nameof(FormattedWidth)); }

            private string _formattedHeight = "";
            public string FormattedHeight { get => _formattedHeight; set => Set(ref _formattedHeight, value, nameof(FormattedHeight)); }

            private bool _isService;
            public bool IsService { get => _isService; set => Set(ref _isService, value, nameof(IsService)); }
        }

        private sealed record CatalogItem(string Product, string ProductName, string Color, double UnitPrice);

        private sealed class CatalogSelection
        {
            public string ProductName { get; init; } = "";
            public string Color { get; init; } = "";
            public double UnitPrice { get; init; }
        }
    }
}
