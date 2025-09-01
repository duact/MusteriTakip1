// Path: Pages/UrunKataloguPage.xaml.cs
using Microsoft.Maui.Controls;
using MusteriTakip1.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;

namespace MusteriTakip1.Pages
{
    public partial class UrunKataloguPage : ContentPage
    {
        // Paylaşılan ürün listesi (store)
        public ObservableCollection<ProductCatalogStore.ProductItem> Items { get; private set; } = ProductCatalogStore.Items;

        // Görünümde filtrelenmiş/sıralanmış liste
        public ObservableCollection<ProductCatalogStore.ProductItem> ViewItems { get; } = new();

        // Form durum metinleri
        public string FormBaslik => _editingIndex >= 0 ? "Ürün Düzenle" : "Yeni Ürün Ekle";
        public string FormDurum => _editingIndex >= 0 && _editingIndex < Items.Count
                                    ? $"Seçili: {Items[_editingIndex].UrunNo}"
                                    : "Yeni kayıt";

        private int _editingIndex = -1;
        private readonly CultureInfo _tr = CultureInfo.GetCultureInfo("tr-TR");
        private string _searchText = string.Empty;

        private enum SortField { UrunNo, UrunAdi, Renk, AlisFiyati, BirimFiyat }
        private SortField _sortField = SortField.UrunNo;
        private bool _sortAscending = true;

        public UrunKataloguPage()
        {
            InitializeComponent();
            BindingContext = this;
            // İlk açılışta formu temiz başlat
            OnNew(null, EventArgs.Empty);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await ProductCatalogStore.EnsureLoadedAsync(); // kalıcı JSON’dan yükle
            ApplyFilterSort();
        }

        // === Form ===
        private void OnNew(object? sender, EventArgs e)
        {
            _editingIndex = -1;
            UrunNoEntry.Text = ProductCatalogStore.GetNextProductNo(); // otomatik numara
            UrunAdiEntry.Text = string.Empty;
            RenkEntry.Text = string.Empty;
            AlisFiyatEntry.Text = string.Empty;
            BirimFiyatEntry.Text = string.Empty;
            DeleteBtn.IsEnabled = false;
            if (List != null) List.SelectedItem = null;
            OnPropertyChanged(nameof(FormBaslik));
            OnPropertyChanged(nameof(FormDurum));
        }

        private async void OnSave(object? sender, EventArgs e)
        {
            var urunNo = (UrunNoEntry.Text ?? "").Trim();
            var urunAdi = (UrunAdiEntry.Text ?? "").Trim();
            var renk = (RenkEntry.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(urunNo) || string.IsNullOrWhiteSpace(urunAdi))
            {
                await DisplayAlert("Uyarı", "Ürün No ve Ürün Adı zorunludur.", "Tamam");
                return;
            }

            if (!TryParseMoney(AlisFiyatEntry.Text, out var alis) || !TryParseMoney(BirimFiyatEntry.Text, out var birim))
            {
                await DisplayAlert("Uyarı", "Alış Fiyatı ve Birim Fiyatı geçerli olmalıdır. Örn: 95,50", "Tamam");
                return;
            }

            var newRow = new ProductCatalogStore.ProductItem
            {
                UrunNo = urunNo,
                UrunAdi = urunAdi,
                Renk = renk,
                AlisFiyati = decimal.Round(alis, 2),
                BirimFiyat = decimal.Round(birim, 2)
            };

            if (_editingIndex >= 0 && _editingIndex < Items.Count)
            {
                Items[_editingIndex] = newRow;
            }
            else
            {
                var existingIndex = IndexOfByKey(urunNo, renk);
                if (existingIndex >= 0) Items[existingIndex] = newRow;
                else Items.Add(newRow);
            }

            // kalıcı yaz
            await ProductCatalogStore.SaveAsync();

            ApplyFilterSort();
            OnNew(null, EventArgs.Empty);
        }

        private async void OnDelete(object? sender, EventArgs e)
        {
            if (List?.SelectedItem is ProductCatalogStore.ProductItem selected)
            {
                var ok = await DisplayAlert("Sil", $"{selected.UrunNo} - {selected.UrunAdi} ({selected.Renk}) silinsin mi?", "Evet", "Hayır");
                if (!ok) return;

                var idx = Items.IndexOf(selected);
                if (idx >= 0) Items.RemoveAt(idx);

                await ProductCatalogStore.SaveAsync();
                ApplyFilterSort();
                OnNew(null, EventArgs.Empty);
                return;
            }

            if (_editingIndex >= 0 && _editingIndex < Items.Count)
            {
                var row = Items[_editingIndex];
                var ok = await DisplayAlert("Sil", $"{row.UrunNo} - {row.UrunAdi} ({row.Renk}) silinsin mi?", "Evet", "Hayır");
                if (!ok) return;

                Items.RemoveAt(_editingIndex);
                await ProductCatalogStore.SaveAsync();
                ApplyFilterSort();
                OnNew(null, EventArgs.Empty);
            }
        }

        private void OnSelectionChanged(object? sender, SelectionChangedEventArgs e)
        {
            ProductCatalogStore.ProductItem? row = null;
            var sel = e.CurrentSelection;
            if (sel is { Count: > 0 })
                row = sel[0] as ProductCatalogStore.ProductItem;

            if (row != null)
            {
                _editingIndex = Items.IndexOf(row);
                UrunNoEntry.Text = row.UrunNo;
                UrunAdiEntry.Text = row.UrunAdi;
                RenkEntry.Text = row.Renk;
                AlisFiyatEntry.Text = row.AlisFiyati.ToString("N2", _tr);
                BirimFiyatEntry.Text = row.BirimFiyat.ToString("N2", _tr);
                DeleteBtn.IsEnabled = true;
            }
            else
            {
                DeleteBtn.IsEnabled = false;
                _editingIndex = -1;
            }
            OnPropertyChanged(nameof(FormBaslik));
            OnPropertyChanged(nameof(FormDurum));
        }

        // === Arama/Filtre ===
        private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
        {
            _searchText = (e.NewTextValue ?? string.Empty).Trim();
            ApplyFilterSort();
        }

        // === Sıralama (başlık tıklama) ===
        private void OnSortByUrunNo(object? s, EventArgs e) => SetSort(SortField.UrunNo);
        private void OnSortByUrunAdi(object? s, EventArgs e) => SetSort(SortField.UrunAdi);
        private void OnSortByRenk(object? s, EventArgs e) => SetSort(SortField.Renk);
        private void OnSortByAlis(object? s, EventArgs e) => SetSort(SortField.AlisFiyati);
        private void OnSortByBirim(object? s, EventArgs e) => SetSort(SortField.BirimFiyat);

        private void SetSort(SortField field)
        {
            if (_sortField == field) _sortAscending = !_sortAscending;
            else { _sortField = field; _sortAscending = true; }
            ApplyFilterSort();
        }

        // === Yardımcılar ===
        private void ApplyFilterSort()
        {
            var selected = List?.SelectedItem as ProductCatalogStore.ProductItem;

            IEnumerable<ProductCatalogStore.ProductItem> q = Items;

            if (!string.IsNullOrWhiteSpace(_searchText))
            {
                q = q.Where(r =>
                    (r.UrunNo ?? string.Empty).Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
                    (r.UrunAdi ?? string.Empty).Contains(_searchText, StringComparison.OrdinalIgnoreCase) ||
                    (r.Renk ?? string.Empty).Contains(_searchText, StringComparison.OrdinalIgnoreCase));
            }

            q = (_sortField, _sortAscending) switch
            {
                (SortField.UrunNo, true) => q.OrderBy(r => r.UrunNo),
                (SortField.UrunNo, false) => q.OrderByDescending(r => r.UrunNo),
                (SortField.UrunAdi, true) => q.OrderBy(r => r.UrunAdi),
                (SortField.UrunAdi, false) => q.OrderByDescending(r => r.UrunAdi),
                (SortField.Renk, true) => q.OrderBy(r => r.Renk),
                (SortField.Renk, false) => q.OrderByDescending(r => r.Renk),
                (SortField.AlisFiyati, true) => q.OrderBy(r => r.AlisFiyati),
                (SortField.AlisFiyati, false) => q.OrderByDescending(r => r.AlisFiyati),
                (SortField.BirimFiyat, true) => q.OrderBy(r => r.BirimFiyat),
                (SortField.BirimFiyat, false) => q.OrderByDescending(r => r.BirimFiyat),
                _ => q
            };

            ViewItems.Clear();
            foreach (var item in q)
                ViewItems.Add(item);

            // Seçili öğeyi geri yüklerken null-güvenli ol
            if (List != null)
            {
                if (selected != null && ViewItems.Contains(selected))
                    List.SelectedItem = selected;
                else
                    List.SelectedItem = null;
            }

            OnPropertyChanged(nameof(FormBaslik));
            OnPropertyChanged(nameof(FormDurum));
        }

        private int IndexOfByKey(string urunNo, string renk)
        {
            for (int i = 0; i < Items.Count; i++)
            {
                if (string.Equals(Items[i].UrunNo, urunNo, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(Items[i].Renk, renk, StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        private bool TryParseMoney(string? input, out decimal value)
        {
            var s = (input ?? "").Trim();
            if (decimal.TryParse(s, NumberStyles.Any, _tr, out value)) return true;
            if (decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out value)) return true;
            return false;
        }
    }
}
