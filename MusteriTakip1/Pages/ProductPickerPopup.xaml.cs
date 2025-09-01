// Path: MusteriTakip1/Pages/ProductPickerPopup.xaml.cs
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Maui.Views; // Popup
using Microsoft.Maui.Controls;
using MusteriTakip1.Services;

namespace MusteriTakip1.Pages
{
    /// <summary>
    /// Ürün adı solda, seçilen ürünün renk/varyantları sağda listelenir.
    /// Arama metni hem ürün adına hem de renklere uygulanır.
    /// </summary>
    public partial class ProductPickerPopup : Popup
    {
        // Tam katalog
        private ObservableCollection<ProductCatalogStore.ProductItem> _all
            = ProductCatalogStore.Items;

        // Soldaki benzersiz ürün adları (filtrelenmiş)
        public ObservableCollection<string> ProductNames { get; } = new();

        // Sağdaki varyant listesi (seçili ürüne göre)
        public ObservableCollection<ProductCatalogStore.ProductItem> ColorVariants { get; } = new();

        public string LeftCountText => $"{ProductNames.Count}";
        public string RightHeader => _selectedProduct is null ? "Varyantlar" : $"{_selectedProduct} — Varyantlar";
        public string RightCountText => $"{ColorVariants.Count}";

        public ProductCatalogStore.ProductItem? SelectedItem { get; private set; }

        private string? _selectedProduct;

        public ProductPickerPopup()
        {
            InitializeComponent();
            BindingContext = this;
            this.Opened += OnOpened;
        }

        private async void OnOpened(object? sender, EventArgs e)
        {
            await ProductCatalogStore.EnsureLoadedAsync();
            _all = ProductCatalogStore.Items;

            // ilk yükleme
            ApplySearch(string.Empty);
        }

        // ---- Arama ----
        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            ApplySearch(e.NewTextValue ?? string.Empty);
        }

        /// <summary>
        /// Aramayı uygular.
        /// - Ürün listesi: ürün adı q içeriyor ya da herhangi bir varyant rengi q içeriyor
        /// - Eğer q bir ürünü net olarak işaret ediyorsa o ürün otomatik seçilir
        /// - Eğer q renge tam eşleşiyorsa ilgili ürün seçilir ve renk listesi o eşleşmeyle gelir
        /// </summary>
        private void ApplySearch(string q)
        {
            q = q.Trim();
            IEnumerable<ProductCatalogStore.ProductItem> baseList = _all;

            // Soldaki benzersiz ürün adlarını üret
            IEnumerable<string> names = baseList
                .GroupBy(i => i.UrunAdi ?? string.Empty)
                .Select(g => g.Key)
                .Where(n =>
                    string.IsNullOrWhiteSpace(q) ||
                    n.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    baseList.Any(x => string.Equals(x.UrunAdi, n, StringComparison.OrdinalIgnoreCase) &&
                                      (x.Renk ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase)));

            ProductNames.Clear();
            foreach (var n in names.OrderBy(n => n))
                ProductNames.Add(n);

            OnPropertyChanged(nameof(LeftCountText));

            // Otomatik seçim mantığı
            string? autoSelectName = null;

            if (!string.IsNullOrWhiteSpace(q))
            {
                // 1) Ürün adına tek eşleşme
                var direct = ProductNames
                    .Where(n => n.Contains(q, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (direct.Count == 1)
                    autoSelectName = direct[0];

                // 2) Renk tam eşleşmesi -> ilgili ürün
                if (autoSelectName is null)
                {
                    var byColor = _all.FirstOrDefault(i =>
                        (i.Renk ?? string.Empty).Equals(q, StringComparison.OrdinalIgnoreCase));
                    if (byColor != null)
                        autoSelectName = byColor.UrunAdi;
                }
            }

            // Seçili ürün değiştiyse sağ paneli güncelle
            if (autoSelectName != null)
                SetSelectedProduct(autoSelectName);
            else
                RefreshVariants();
        }

        // ---- Sol panel seçim ----
        private void OnProductSelected(object? sender, SelectionChangedEventArgs e)
        {
            // CA1826: FirstOrDefault yerine dizinleme
            string? name = null;
            var sel = e.CurrentSelection;
            if (sel is { Count: > 0 })
                name = sel[0] as string;

            if (string.IsNullOrWhiteSpace(name)) return;

            SetSelectedProduct(name);
        }

        private void SetSelectedProduct(string name)
        {
            _selectedProduct = name;
            // UI’da seçimi göster
            ProductList.SelectedItem = name;

            RefreshVariants();
            OnPropertyChanged(nameof(RightHeader));
        }

        // Sağ paneli seçili ürüne göre doldurur
        private void RefreshVariants()
        {
            ColorVariants.Clear();

            if (string.IsNullOrWhiteSpace(_selectedProduct))
            {
                OnPropertyChanged(nameof(RightCountText));
                return;
            }

            // Arama kutusundaki metin renklere de filtre olarak uygulanır
            var q = (Search.Text ?? string.Empty).Trim();

            var items = _all
                .Where(i => string.Equals(i.UrunAdi, _selectedProduct, StringComparison.OrdinalIgnoreCase))
                .Where(i =>
                    string.IsNullOrWhiteSpace(q) ||
                    (i.Renk ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase) ||
                    (i.UrunNo ?? string.Empty).Contains(q, StringComparison.OrdinalIgnoreCase))
                .OrderBy(i => i.Renk);

            foreach (var it in items)
                ColorVariants.Add(it);

            OnPropertyChanged(nameof(RightCountText));

            // Tek varyant varsa direkt seçip döndür
            if (ColorVariants.Count == 1)
            {
                SelectedItem = ColorVariants[0];
                Close(SelectedItem);
            }
        }

        // ---- Varyant seçimi ----
        private void OnVariantSelected(object? sender, SelectionChangedEventArgs e)
        {
            // CA1826: FirstOrDefault yerine dizinleme
            ProductCatalogStore.ProductItem? item = null;
            var sel = e.CurrentSelection;
            if (sel is { Count: > 0 })
                item = sel[0] as ProductCatalogStore.ProductItem;

            if (item is null) return;

            SelectedItem = item;
            Close(item); // Seçimi geri döndür
        }
    }
}
