using Microsoft.Maui.ApplicationModel;   // MainThread
using System.Globalization;
using System.Threading;

namespace MusteriTakip1.Pages;

public partial class StockPage : ContentPage
{
    public StockPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        App.CultureChanged += OnCultureChanged;
        ReloadTexts();
    }

    protected override void OnDisappearing()
    {
        App.CultureChanged -= OnCultureChanged;
        base.OnDisappearing();
    }

    private void OnCultureChanged(object? s, CultureInfo e)
        => MainThread.BeginInvokeOnMainThread(ReloadTexts);

    private static string T(string tr, string nl, string en)
        => Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "nl" => nl,
            "en" => en,
            _ => tr
        };

    private void ReloadTexts()
    {
        Title = T("Stok", "Voorraad", "Stock");
        StockTitleLabel.Text = T("Stok yönetimi", "Voorraadbeheer", "Stock management");
        OpenCatalogButton.Text = T("Ürün Kataloğu", "Productcatalogus", "Product catalog");
        SemanticProperties.SetHint(OpenCatalogButton,
            T("Ürün kataloğu tablosunu aç", "Open de productcatalogus", "Open product catalog"));
    }

    private async void OnOpenCatalog(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(UrunKataloguPage));
    }
}
