// Path: Pages/OrderFormPage.xaml.cs
using Microsoft.Maui.ApplicationModel;              // MainThread
using Microsoft.Maui.Controls;
using MusteriTakip1.Models;                         // Customer, OrderSnapshot
using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.Json;

namespace MusteriTakip1.Pages
{
    /// <summary>
    /// OrderFormPage: parçalara ayrılmış (partial) dosyaların kök code-behind’i.
    /// Bu dosya; ortak alanları, constructor'ları ve sayfa yaşam döngüsünü içerir.
    /// </summary>
    public partial class OrderFormPage : ContentPage
    {
        // Dışarıdan yüklenebilecek snap JSON (OrdersPage'den detay açılırken kullanılıyor)
        public string? LoadedOrderJson { get; set; }

        // (İsteğe bağlı) yeni müşteri akışı
        private readonly Customer? _customer;

        // Sipariş özeti (ekran altındaki liste) — satırlar OrderFormPage.Models.cs'deki OrderLine tipidir
        private readonly ObservableCollection<OrderLine> _summary = new();

        // Satır düzenleme durumu
        private bool _isEditing;
        private int _editingIndex = -1;

        // Akış durumu
        private bool _fromNewCustomer;
        private string? _loadedStage;         // örn: "Atölye", "Ölçü Alınacak"
        private string? _loadedOrderNo;

        // Toplamlar (son hesaplanan)
        private double _lastSubtotal, _lastVat, _lastGrandTotal;

        // Seçilen ölçü tarihi (Ölçü Alınacak / Atölye akışları için)
        private DateTime? _selectedMeasureDate;

        public OrderFormPage()
        {
            InitializeComponent();
            InitCommon(null);
        }

        public OrderFormPage(Customer customer) : this()
        {
            _fromNewCustomer = true;
            _customer = customer;
            FillCustomerCard(_customer);

            // İlk görünürlük: yeni müşteri akışı
            try
            {
                BtnToMeasure.IsVisible = true;
                BtnMeasured.IsVisible = true;
                BtnPrintBon.IsVisible = false;
            }
            catch { /* güvenli */ }
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Dil değişimini dinle
            App.CultureChanged += OnCultureChanged;
            ReloadTexts();

            // Dışarıdan snapshot json verildiyse yükle
            if (!string.IsNullOrWhiteSpace(LoadedOrderJson))
            {
                try
                {
                    var snap = JsonSerializer.Deserialize<OrderSnapshot>(LoadedOrderJson!);
                    if (snap is not null)
                        LoadFromSnapshot(snap);
                }
                catch
                {
                    // Sessiz geç — form boş kalsın
                }
                finally
                {
                    LoadedOrderJson = null; // tek seferlik
                }
            }

            try { BtnToMeasure.IsVisible = _fromNewCustomer; } catch { /* güvenli */ }
        }

        protected override void OnDisappearing()
        {
            // Olay aboneliğini kaldır
            App.CultureChanged -= OnCultureChanged;
            base.OnDisappearing();
        }

        // Kültür değişince UI metinlerini güncelle
        private void OnCultureChanged(object? sender, CultureInfo e)
            => MainThread.BeginInvokeOnMainThread(ReloadTexts);
    }
}
