// Path: Pages/OrderFormPage.CatalogUI.cs
using CommunityToolkit.Maui.Views;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using System;
using System.Linq;

using ControlsPicker = Microsoft.Maui.Controls.Picker;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private sealed class CatalogPopup : Popup
        {
            private readonly System.Collections.Generic.IList<CatalogItem> _items;
            private readonly ControlsPicker _namePicker = new() { Title = "Ürün Adı" };
            private readonly ControlsPicker _colorPicker = new() { Title = "Renk" };
            private readonly Button _ok = new() { Text = "Seç" };
            private readonly Button _cancel = new() { Text = "İptal" };

            public CatalogPopup(System.Collections.Generic.IList<CatalogItem> items, string? defaultName, string? defaultColor)
            {
                _items = items;

                var names = _items.Select(i => i.ProductName).Distinct().OrderBy(x => x).ToList();
                _namePicker.ItemsSource = names;

                _namePicker.SelectedIndexChanged += (_, __) => PopulateColors();
                _ok.Clicked += OnOk;
                _cancel.Clicked += (_, __) => Close(null);

                var buttonsGrid = new Grid
                {
                    ColumnDefinitions = new() { new ColumnDefinition(), new ColumnDefinition() },
                    ColumnSpacing = 8
                };
                buttonsGrid.Children.Add(_cancel);
                Grid.SetColumn(_cancel, 0);
                buttonsGrid.Children.Add(_ok);
                Grid.SetColumn(_ok, 1);

                var frame = new Frame
                {
                    Padding = 16,
                    CornerRadius = 12,
                    HasShadow = true,
                    BackgroundColor = Colors.White,
                    Content = new VerticalStackLayout
                    {
                        Spacing = 12,
                        Children =
                        {
                            new Label{ Text = "Katalog Seçimi", FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center },
                            _namePicker,
                            _colorPicker,
                            buttonsGrid
                        }
                    }
                };

                this.Size = new Microsoft.Maui.Graphics.Size(360, 250);
                this.CanBeDismissedByTappingOutsideOfPopup = true;
                this.Content = frame;

                if (!string.IsNullOrWhiteSpace(defaultName) && names.Contains(defaultName))
                {
                    _namePicker.SelectedItem = defaultName;
                    PopulateColors();

                    if (!string.IsNullOrWhiteSpace(defaultColor))
                    {
                        var colors = _colorPicker.ItemsSource?.Cast<string>().ToList() ?? new();
                        if (colors.Contains(defaultColor))
                            _colorPicker.SelectedItem = defaultColor;
                    }
                }
            }

            private void PopulateColors()
            {
                _colorPicker.ItemsSource = null;
                _colorPicker.SelectedIndex = -1;

                var name = _namePicker.SelectedItem?.ToString();
                if (string.IsNullOrWhiteSpace(name)) return;

                var colors = _items
                    .Where(i => i.ProductName.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                    .Select(i => i.Color)
                    .Distinct()
                    .OrderBy(x => x)
                    .ToList();

                _colorPicker.ItemsSource = colors;
            }

            private void OnOk(object? sender, EventArgs e)
            {
                var name = _namePicker.SelectedItem?.ToString();
                var color = _colorPicker.SelectedItem?.ToString();
                if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(color))
                    return;

                var item = _items.FirstOrDefault(i =>
                    i.ProductName.Equals(name, System.StringComparison.OrdinalIgnoreCase) &&
                    i.Color.Equals(color, System.StringComparison.OrdinalIgnoreCase));

                double price = item?.UnitPrice
                               ?? _items.FirstOrDefault(i => i.ProductName.Equals(name, System.StringComparison.OrdinalIgnoreCase))?.UnitPrice
                               ?? 0;

                Close(new CatalogSelection { ProductName = name, Color = color, UnitPrice = price });
            }
        }
    }
}
