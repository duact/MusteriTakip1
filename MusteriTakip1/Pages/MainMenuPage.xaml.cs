using System;
using System.Globalization;
using System.Threading;                          // <<< Thread için
using Microsoft.Maui.ApplicationModel;           // <<< MainThread için
using Microsoft.Maui.Controls;

namespace MusteriTakip1.Pages
{
    public partial class MainMenuPage : ContentPage
    {
        public MainMenuPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Dil değişimini canlı dinle
            App.CultureChanged += OnCultureChanged;

            // Mevcut kültüre göre metinleri yenile
            ReloadTexts();
        }

        protected override void OnDisappearing()
        {
            // Bellek sızıntısını önle
            App.CultureChanged -= OnCultureChanged;
            base.OnDisappearing();
        }

        private void OnCultureChanged(object? sender, CultureInfo ci)
        {
            // UI iş parçacığında güncelle
            MainThread.BeginInvokeOnMainThread(ReloadTexts);
        }

        private void ReloadTexts()
        {
            var c = Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;

            string T(string tr, string nl, string en) =>
                c switch
                {
                    "nl" => nl,
                    "en" => en,
                    _ => tr
                };

            Title = T("Ana Menü", "Hoofdmenu", "Main Menu");
            HeaderLabel.Text = T("Ana Menü", "Hoofdmenu", "Main Menu");

            NewCustomerButton.Text = T("Yeni Müşteri", "Nieuwe Klant", "New Customer");
            OrdersButton.Text = T("Siparişler", "Bestellingen", "Orders");
            StockButton.Text = T("Stok & Katalog", "Voorraad & Catalogus", "Stock & Catalog");
            FinanceButton.Text = T("Mali Özet", "Financieel Overzicht", "Finance Summary");
        }

        // Ana menü -> Yeni Müşteri
        private async void OnNewCustomer(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new NewCustomerPage());
        }

        // Ana menü -> Siparişler
        private async void OnOrders(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new OrdersPage());
        }

        // Ana menü -> Stok & Katalog
        private async void OnStock(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new StockPage());
        }

        // Ana menü -> Mali Özet / Finans
        private async void OnFinance(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new FinanceReportPage());
        }
    }
}
