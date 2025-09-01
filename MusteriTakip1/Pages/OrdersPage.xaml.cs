using System.Collections.ObjectModel;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.Maui.Graphics;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MusteriTakip1.Services;
using MusteriTakip1.Models;
using System.IO;
using System.Threading.Tasks;
using System;
using System.Globalization;
using System.Threading;
using CommunityToolkit.Maui.Views;

namespace MusteriTakip1.Pages;

public partial class OrdersPage : ContentPage
{
    private readonly IOrderRepository? _repo;
    private readonly ObservableCollection<OrderRowVM> _rows = new();

    private List<OrderRowVM> _all = new();

    private enum OrderStage { Measure, Workshop, InstallWait, Deliver, Done }

    // Palet: her menü için farklı renk
    private readonly Color _measureColor = Color.FromArgb("#FF9800"); // Turuncu
    private readonly Color _workshopColor = Color.FromArgb("#03A9F4"); // Mavi
    private readonly Color _installColor = Color.FromArgb("#8E24AA"); // Mor
    private readonly Color _deliverColor = Color.FromArgb("#26A69A"); // Yeşil
    private readonly Color _doneColor = Color.FromArgb("#2E7D32"); // Koyu yeşil

    private OrderStage? _stageFilter;
    private string? _cityFilter;

    // Lokalize edilecek metinler
    private string _txtTitle = "Siparişler";
    private string _txtSearchPlaceholder = "Müşteri adı / not ara...";
    private string _txtCity = "Şehir";
    private string _txtBulkSameCity = "Aynı şehirde toplu";
    private string _txtNewOrder = "Yeni Sipariş";
    private string _txtStatusSummary = "Durum Özeti";
    private string _txtAll = "Tümü";

    private string _txtMeasure = "Ölçü alınacak";
    private string _txtWorkshop = "Atölye";
    private string _txtInstallWait = "Montaj bekleyen";
    private string _txtDeliver = "Teslim edilecekler";
    private string _txtDone = "Tamamlanan";

    private string _txtColCustomer = "Müşteri / Ölçüler";
    private string _txtColFormNo = "Form No";
    private string _txtColCity = "Şehir";
    private string _txtColMeasureDate = "Ölçü Tarihi";
    private string _txtColInstallDate = "Montaj Tarihi";
    private string _txtColDeliveryDate = "Teslim Tarihi";
    private string _txtColRemaining = "Kalan Ödeme";
    private string _txtColAction = "İşlem";

    private string _txtEmpty1 = "Liste boş.";
    private string _txtEmpty2 = "Yeni Sipariş ile ekleyebilirsiniz.";

    private string _txtSave = "Kaydet";
    private string _txtError = "Hata";
    private string _txtLoadErr = "Siparişler yüklenirken hata oluştu:";
    private string _txtInfo = "Bilgi";
    private string _txtBulkMsg = "Aynı şehirde toplu işlem özelliği için tasarım aşamasındayız.";
    private string _txtDeleteAsk = "Silinsin mi?";
    private string _txtDeleteBody = " kaydı silinecek. Emin misiniz?";
    private string _txtYes = "Evet";
    private string _txtCancel = "İptal";
    private string _txtNotFound = "Kayıt bulunamadı";
    private string _txtNotFoundBody = "Seçilen sipariş yüklenemedi.";

    public OrdersPage()
    {
        InitializeComponent();

        _repo = SafeGetService<IOrderRepository>();
        OrdersList.ItemsSource = _rows;

        PieChart.Drawable = new PieChartDrawable();

        // Varsayılan: tek menü gösterimi – Ölçü alınacak
        _stageFilter = OrderStage.Measure;

        UpdateFilterButtonsVisual();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ReloadTexts();
        await LoadAsync();
    }

    private static string Lang() => Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;

    private void ReloadTexts()
    {
        // Dil haritası
        var c = Lang();
        string T(string tr, string nl, string en) => c switch { "nl" => nl, "en" => en, _ => tr };

        _txtTitle = T("Siparişler", "Bestellingen", "Orders");
        _txtSearchPlaceholder = T("Müşteri adı / not ara...", "Zoek klant / notitie...", "Search customer / note...");
        _txtCity = T("Şehir", "Stad", "City");
        _txtBulkSameCity = T("Aynı şehirde toplu", "Bulk in dezelfde stad", "Bulk in same city");
        _txtNewOrder = T("Yeni Sipariş", "Nieuwe Bestelling", "New Order");
        _txtStatusSummary = T("Durum Özeti", "Statusoverzicht", "Status Summary");
        _txtAll = T("Tümü", "Alles", "All");

        _txtMeasure = T("Ölçü alınacak", "Te meten", "To measure");
        _txtWorkshop = T("Atölye", "Werkplaats", "Workshop");
        _txtInstallWait = T("Montaj bekleyen", "Wachten op montage", "Awaiting installation");
        _txtDeliver = T("Teslim edilecekler", "Te leveren", "To deliver");
        _txtDone = T("Tamamlanan", "Voltooid", "Completed");

        _txtColCustomer = T("Müşteri / Ölçüler", "Klant / Afmetingen", "Customer / Sizes");
        _txtColFormNo = T("Form No", "Formnr", "Form No");
        _txtColCity = T("Şehir", "Stad", "City");
        _txtColMeasureDate = T("Ölçü Tarihi", "Meetdatum", "Measurement Date");
        _txtColInstallDate = T("Montaj Tarihi", "Installatiedatum", "Installation Date");
        _txtColDeliveryDate = T("Teslim Tarihi", "Leverdatum", "Delivery Date");
        _txtColRemaining = T("Kalan Ödeme", "Resterende betaling", "Remaining Payment");
        _txtColAction = T("İşlem", "Actie", "Action");

        _txtEmpty1 = T("Liste boş.", "Lijst is leeg.", "List is empty.");
        _txtEmpty2 = T("Yeni Sipariş ile ekleyebilirsiniz.", "U kunt toevoegen via Nieuwe Bestelling.", "You can add with New Order.");

        _txtSave = T("Kaydet", "Opslaan", "Save");
        _txtError = T("Hata", "Fout", "Error");
        _txtLoadErr = T("Siparişler yüklenirken hata oluştu:", "Fout bij laden van bestellingen:", "An error occurred while loading orders:");
        _txtInfo = T("Bilgi", "Informatie", "Info");
        _txtBulkMsg = T("Aynı şehirde toplu işlem özelliği için tasarım aşamasındayız.", "Bulkbewerking voor dezelfde stad is in ontwerp.", "Bulk same-city action is under design.");
        _txtDeleteAsk = T("Silinsin mi?", "Verwijderen?", "Delete?");
        _txtDeleteBody = T(" kaydı silinecek. Emin misiniz?", " zal worden verwijderd. Weet u het zeker?", " will be deleted. Are you sure?");
        _txtYes = T("Evet", "Ja", "Yes");
        _txtCancel = T("İptal", "Annuleren", "Cancel");
        _txtNotFound = T("Kayıt bulunamadı", "Record niet gevonden", "Record not found");
        _txtNotFoundBody = T("Seçilen sipariş yüklenemedi.", "Geselecteerde bestelling kon niet worden geladen.", "Selected order could not be loaded.");

        // UI'ya uygula
        Title = _txtTitle;
        SearchBox.Placeholder = _txtSearchPlaceholder;
        CityPicker.Title = _txtCity;
        BulkSameCityButton.Text = _txtBulkSameCity;
        AddButton.Text = _txtNewOrder;

        StatusSummaryLabel.Text = _txtStatusSummary;
        SelectedMenuLabel.Text = GetStageName(_stageFilter ?? OrderStage.Measure);

        ColCustomerHeader.Text = _txtColCustomer;
        ColFormNoHeader.Text = _txtColFormNo;
        ColCityHeader.Text = _txtColCity;
        ColRemainingHeader.Text = _txtColRemaining;
        ColActionHeader.Text = _txtColAction;
        Col2Header.Text = _txtColMeasureDate;

        // Liste öğe şablonu
        OrdersList.ItemTemplate = BuildItemTemplate(_txtSave, T("Sil", "Verwijderen", "Delete"));
    }

    private DataTemplate BuildItemTemplate(string saveText, string deleteText)
    {
        return new DataTemplate(() =>
        {
            var grid = new Grid
            {
                Padding = new Thickness(8, 10),
                ColumnSpacing = 8,
                RowSpacing = 0,
                ColumnDefinitions =
                {
                    new ColumnDefinition{ Width = 40 },
                    new ColumnDefinition{ Width = GridLength.Star },
                    new ColumnDefinition{ Width = 100 },
                    new ColumnDefinition{ Width = 160 },
                    new ColumnDefinition{ Width = 140 },
                    new ColumnDefinition{ Width = 120 },
                    new ColumnDefinition{ Width = 80 },
                }
            };

            var no = new Label { VerticalTextAlignment = TextAlignment.Center };
            no.SetBinding(Label.TextProperty, "No");
            grid.Add(no);

            var vstack = new VerticalStackLayout { Spacing = 2 };
            var cust = new Label { FontAttributes = FontAttributes.Bold };
            cust.SetBinding(Label.TextProperty, "Customer");
            var sum = new Label { FontSize = 12 };
            sum.SetBinding(Label.TextProperty, "Summary");
            vstack.Add(cust);
            vstack.Add(sum);
            grid.Add(vstack, 1, 0);

            var formNo = new Label { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
            formNo.SetBinding(Label.TextProperty, "FormNoText");
            grid.Add(formNo, 2, 0);

            var city = new Label { VerticalTextAlignment = TextAlignment.Center };
            city.SetBinding(Label.TextProperty, "City");
            grid.Add(city, 3, 0);

            var cell = new Grid();
            var dateLbl = new Label { HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center };
            dateLbl.SetBinding(Label.TextProperty, "Column2Text");
            var dateVisibleBinding = new Binding("IsWorkshopMode", converter: BoolInverseConverter.Instance);
            dateLbl.SetBinding(Label.IsVisibleProperty, dateVisibleBinding);

            var saveBtn = new Button { Text = saveText, Padding = new Thickness(8, 6), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            saveBtn.SetBinding(Button.IsVisibleProperty, "IsWorkshopMode");
            saveBtn.Clicked += OnSaveFromWorkshop;

            cell.Add(dateLbl);
            cell.Add(saveBtn);
            grid.Add(cell, 4, 0);

            var remain = new Label { HorizontalTextAlignment = TextAlignment.End, VerticalTextAlignment = TextAlignment.Center };
            remain.SetBinding(Label.TextProperty, "RemainingText");
            grid.Add(remain, 5, 0);

            var delBtn = new Button { Text = deleteText, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
            delBtn.Clicked += OnDelete;
            grid.Add(delBtn, 6, 0);

            var root = new Grid();
            root.Add(grid);
            return root;
        });
    }

    private static string OrdersFilePath
        => Path.Combine(FileSystem.AppDataDirectory, "orders.json");

    private static string SiparislerDir
        => Path.Combine(FileSystem.AppDataDirectory, "siparisler");
    private static string AtolyeListPath
        => Path.Combine(SiparislerDir, "atolye.json");

    private async Task LoadAsync(string? textFilter = null)
    {
        _rows.Clear();
        _all.Clear();

        IEnumerable<OrderRowVM> source;

        try
        {
            if (File.Exists(OrdersFilePath))
            {
                var json = await File.ReadAllTextAsync(OrdersFilePath);
                var orders = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();
                source = orders.Select(OrderRowVM.FromSnapshot);
            }
            else if (_repo is not null)
            {
                var orders = await _repo.GetOrdersAsync();
                source = orders.Select(OrderRowVM.FromOrder);
            }
            else
            {
                source = DemoData();
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert(_txtError, _txtLoadErr + "\n" + ex.Message, "OK");
            source = Enumerable.Empty<OrderRowVM>();
        }

        _all = source.ToList();

        // Şehir filtresi
        var cities = _all.Select(r => r.City)
                         .Where(s => !string.IsNullOrWhiteSpace(s))
                         .Distinct()
                         .OrderBy(s => s)
                         .ToList();
        CityPicker.ItemsSource = cities;
        if (!string.IsNullOrWhiteSpace(_cityFilter))
            CityPicker.SelectedItem = _cityFilter;

        var baseSet = _all.Where(r =>
            (string.IsNullOrWhiteSpace(textFilter) ||
                r.Customer.Contains(textFilter!, StringComparison.CurrentCultureIgnoreCase) ||
                r.Summary.Contains(textFilter!, StringComparison.CurrentCultureIgnoreCase)) &&
            (string.IsNullOrWhiteSpace(_cityFilter) ||
                string.Equals(r.City, _cityFilter, StringComparison.CurrentCultureIgnoreCase))
        ).ToList();

        // Sadece seçilen menü gösterilsin
        if (!_stageFilter.HasValue)
            _stageFilter = OrderStage.Measure;

        var final = baseSet.Where(r => GetStage(r) == _stageFilter.Value).ToList();

        bool workshopMode = _stageFilter == OrderStage.Workshop;

        for (int i = 0; i < final.Count; i++)
        {
            final[i].No = i + 1;
            final[i].IsWorkshopMode = workshopMode;

            // Montaj Bekleyen → Montaj Tarihi; Teslim → Teslim Tarihi; diğer → Ölçü Tarihi
            final[i].Column2Text = _stageFilter switch
            {
                OrderStage.InstallWait => final[i].InstallDateText,
                OrderStage.Deliver => final[i].DeliveryDateText,
                _ => final[i].MeasurementDateText
            };

            _rows.Add(final[i]);
        }

        UpdateChartAndLegend(baseSet);
    }

    private void OnCityChanged(object? sender, EventArgs e)
    {
        _cityFilter = CityPicker.SelectedItem?.ToString();
        _ = LoadAsync(SearchBox.Text?.Trim());
    }

    // Grafiği ve düğmeleri güncelle
    private void UpdateChartAndLegend(List<OrderRowVM> set)
    {
        int cMeasure = 0, cWorkshop = 0, cInstall = 0, cDeliver = 0, cDone = 0;
        for (int i = 0; i < set.Count; i++)
        {
            switch (GetStage(set[i]))
            {
                case OrderStage.Measure: cMeasure++; break;
                case OrderStage.Workshop: cWorkshop++; break;
                case OrderStage.InstallWait: cInstall++; break;
                case OrderStage.Deliver: cDeliver++; break;
                case OrderStage.Done: cDone++; break;
            }
        }

        BtnMeasure.Text = $"{_txtMeasure} ({cMeasure})";
        BtnWorkshop.Text = $"{_txtWorkshop} ({cWorkshop})";
        BtnInstall.Text = $"{_txtInstallWait} ({cInstall})";
        BtnDeliver.Text = $"{_txtDeliver} ({cDeliver})";
        BtnDone.Text = $"{_txtDone} ({cDone})";

        UpdateFilterButtonsVisual();

        static Color DimIf(Color baseColor, bool dim)
            => dim ? new Color(baseColor.Red, baseColor.Green, baseColor.Blue, 0.35f) : baseColor;

        var slices = new (float value, Color color)[]
        {
            (cMeasure,  DimIf(_measureColor,  _stageFilter.HasValue && _stageFilter.Value != OrderStage.Measure)),
            (cWorkshop, DimIf(_workshopColor, _stageFilter.HasValue && _stageFilter.Value != OrderStage.Workshop)),
            (cInstall,  DimIf(_installColor,  _stageFilter.HasValue && _stageFilter.Value != OrderStage.InstallWait)),
            (cDeliver,  DimIf(_deliverColor,  _stageFilter.HasValue && _stageFilter.Value != OrderStage.Deliver)),
            (cDone,     DimIf(_doneColor,     _stageFilter.HasValue && _stageFilter.Value != OrderStage.Done))
        };

        var drawable = (PieChartDrawable)PieChart.Drawable!;
        drawable.SetSlices(slices);
        PieChart.Invalidate();

        // Başlık değişimi (ölçü/montaj/teslim)
        Col2Header.Text = _stageFilter switch
        {
            OrderStage.Workshop => _txtSave,
            OrderStage.InstallWait => _txtColInstallDate,
            OrderStage.Deliver => _txtColDeliveryDate,
            _ => _txtColMeasureDate
        };
    }

    private void UpdateFilterButtonsVisual()
    {
        // Yardımcı stilci
        void StyleButton(Button btn, Color baseColor, bool selected)
        {
            btn.BackgroundColor = selected ? baseColor : new Color(baseColor.Red, baseColor.Green, baseColor.Blue, 0.18f);
            btn.TextColor = selected ? Colors.White : Colors.Black;
            btn.BorderColor = selected ? new Color(0, 0, 0, 0) : new Color(baseColor.Red, baseColor.Green, baseColor.Blue, 0.5f);
            btn.BorderWidth = selected ? 0 : 1;
            btn.Opacity = selected ? 1.0 : 0.95;
        }

        StyleButton(BtnMeasure, _measureColor, _stageFilter == OrderStage.Measure);
        StyleButton(BtnWorkshop, _workshopColor, _stageFilter == OrderStage.Workshop);
        StyleButton(BtnInstall, _installColor, _stageFilter == OrderStage.InstallWait);
        StyleButton(BtnDeliver, _deliverColor, _stageFilter == OrderStage.Deliver);
        StyleButton(BtnDone, _doneColor, _stageFilter == OrderStage.Done);

        SelectedMenuLabel.Text = GetStageName(_stageFilter ?? OrderStage.Measure);
    }

    private string GetStageName(OrderStage s) => s switch
    {
        OrderStage.Measure => _txtMeasure,
        OrderStage.Workshop => _txtWorkshop,
        OrderStage.InstallWait => _txtInstallWait,
        OrderStage.Deliver => _txtDeliver,
        OrderStage.Done => _txtDone,
        _ => _txtAll
    };

    private static OrderStage GetStage(OrderRowVM vm)
    {
        var s = (vm.Status ?? "").ToLowerInvariant();
        if (s.Contains("tamam")) return OrderStage.Done;
        if (s.Contains("teslim") || s.Contains("lever")) return OrderStage.Deliver;
        if (s.Contains("montaj") || s.Contains("install")) return OrderStage.InstallWait;
        if (s.Contains("atölye") || s.Contains("atolye") || s.Contains("werkplaats") || s.Contains("workshop")) return OrderStage.Workshop;
        if (s.Contains("ölç") || s.Contains("olcu") || s.Contains("meet") || s.Contains("measure")) return OrderStage.Measure;

        if (vm.Status == "Yaklaşan") return OrderStage.InstallWait;
        if (vm.Status == "Devam") return OrderStage.Workshop;
        return OrderStage.Workshop;
    }

    // Tek-seçim
    private void ToggleFilter(OrderStage stage)
    {
        _stageFilter = stage;
        UpdateFilterButtonsVisual();
        _ = LoadAsync(SearchBox.Text?.Trim());
    }

    private void OnFilterMeasure(object? s, EventArgs e) => ToggleFilter(OrderStage.Measure);
    private void OnFilterWorkshop(object? s, EventArgs e) => ToggleFilter(OrderStage.Workshop);
    private void OnFilterInstall(object? s, EventArgs e) => ToggleFilter(OrderStage.InstallWait);
    private void OnFilterDeliver(object? s, EventArgs e) => ToggleFilter(OrderStage.Deliver);
    private void OnFilterDone(object? s, EventArgs e) => ToggleFilter(OrderStage.Done);

    private void OnSearch(object? sender, EventArgs e)
        => _ = LoadAsync(SearchBox.Text?.Trim());

    private async void OnAdd(object? sender, EventArgs e)
        => await Shell.Current.GoToAsync(nameof(OrderFormPage));

    // === ATÖLYE → KAYDET ===
    private async void OnSaveFromWorkshop(object? sender, EventArgs e)
    {
        if (sender is not Button btn || btn.BindingContext is not OrderRowVM vm)
            return;

        try
        {
            var order = await LoadOrderByNoAsync(vm.OrderNo);
            if (order is null)
            {
                await DisplayAlert(_txtNotFound, _txtNotFoundBody, "OK");
                return;
            }

            string choice = (order.InstallationChoice ?? "").Trim().ToLowerInvariant();

            if (choice.Contains("ray ve montaj") && !choice.Contains("yok"))
            {
                var popup = new MeasureDatePopup(order.InstallationDate ?? DateTime.Today, _txtColDeliveryDate);
                var result = await this.ShowPopupAsync(popup);
                if (result is not DateTime montajTarihi) return;

                order.InstallationDate = montajTarihi.Date;
                order.Stage = _txtInstallWait;

                await SaveOrderAsync(order);
                await RemoveFromAtolyeListAsync(order.OrderNo!);

                await DisplayAlert(T("Kaydedildi", "Opgeslagen", "Saved"),
                    T("Tarih kaydedildi ve sipariş 'Montaj bekleyen' listesine taşındı.",
                      "Datum opgeslagen en bestelling verplaatst naar 'Wachten op montage'.",
                      "Date saved and order moved to 'Awaiting installation'."), "OK");
            }
            else if (choice.Contains("sadece ray") || choice.Contains("montaj yok") || choice.Contains("ray ve montaj yok"))
            {
                var popup = new MeasureDatePopup(order.DeliveryDate ?? DateTime.Today, _txtColDeliveryDate);
                var result = await this.ShowPopupAsync(popup);
                if (result is not DateTime teslimTarihi) return;

                order.DeliveryDate = teslimTarihi.Date;
                order.Stage = _txtDeliver;

                await SaveOrderAsync(order);
                await RemoveFromAtolyeListAsync(order.OrderNo!);

                await DisplayAlert(T("Kaydedildi", "Opgeslagen", "Saved"),
                    T("Tarih kaydedildi ve sipariş 'Teslim edilecekler' listesine taşındı.",
                      "Datum opgeslagen en bestelling verplaatst naar 'Te leveren'.",
                      "Date saved and order moved to 'To deliver'."), "OK");
            }
            else
            {
                await DisplayAlert(T("Seçim Gerekli", "Selectie vereist", "Selection required"),
                    T("Siparişte 'Ray ve montaj' bilgisi bulunamadı. Lütfen sipariş formundan seçim yapın.",
                      "Geen 'Rail en montage'-informatie in de bestelling. Maak een keuze in het formulier.",
                      "No 'Rail and installation' info in the order. Please choose in the form."),
                    "OK");
                return;
            }

            await LoadAsync(SearchBox.Text?.Trim());
        }
        catch (Exception ex)
        {
            await DisplayAlert(_txtError, T("Kaydetme sırasında bir hata oluştu:", "Er is een fout opgetreden bij het opslaan:", "An error occurred while saving:") + "\n" + ex.Message, "OK");
        }
    }

    private static string T(string tr, string nl, string en)
        => Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName switch
        {
            "nl" => nl,
            "en" => en,
            _ => tr
        };

    private static async Task<OrderSnapshot?> LoadOrderByNoAsync(string orderNo)
    {
        if (!File.Exists(OrdersFilePath)) return null;
        var json = await File.ReadAllTextAsync(OrdersFilePath);
        var list = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();

        // LINQ yerine List.Find
        return list.Find(o => string.Equals(o.OrderNo, orderNo, StringComparison.OrdinalIgnoreCase));
    }

    private static async Task SaveOrderAsync(OrderSnapshot updated)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(OrdersFilePath)!);

        List<OrderSnapshot> list;
        if (File.Exists(OrdersFilePath))
        {
            var jsonIn = await File.ReadAllTextAsync(OrdersFilePath);
            list = JsonSerializer.Deserialize<List<OrderSnapshot>>(jsonIn) ?? new();
        }
        else list = new();

        list = list.Where(o => !string.Equals(o.OrderNo, updated.OrderNo, StringComparison.OrdinalIgnoreCase)).ToList();
        list.Add(updated);

        var jsonOut = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
        await File.WriteAllTextAsync(OrdersFilePath, jsonOut);
    }

    private static async Task RemoveFromAtolyeListAsync(string orderNo)
    {
        try
        {
            var dir = Path.GetDirectoryName(AtolyeListPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            if (!File.Exists(AtolyeListPath)) return;
            var json = await File.ReadAllTextAsync(AtolyeListPath);
            var list = JsonSerializer.Deserialize<List<AtolyeEntryWrapper>>(json) ?? new();
            list = list.Where(x => !string.Equals(x.Order?.OrderNo, orderNo, StringComparison.OrdinalIgnoreCase)).ToList();
            var outJson = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
            await File.WriteAllTextAsync(AtolyeListPath, outJson);
        }
        catch { }
    }

    private async void OnSelect(object? sender, SelectionChangedEventArgs e)
    {
        var sel = e.CurrentSelection;
        if (sel is { Count: > 0 } && sel[0] is OrderRowVM vm)
        {
            ((CollectionView)sender!).SelectedItem = null;

            if (File.Exists(OrdersFilePath) && !string.IsNullOrWhiteSpace(vm.OrderNo))
            {
                try
                {
                    var json = await File.ReadAllTextAsync(OrdersFilePath);
                    var all = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();

                    var snap = all.Find(o => o.OrderNo == vm.OrderNo);
                    if (snap != null)
                    {
                        var snapJson = JsonSerializer.Serialize(snap);
                        var page = new OrderFormPage { LoadedOrderJson = snapJson };
                        await Navigation.PushAsync(page);
                        return;
                    }
                }
                catch { }
            }

            await DisplayAlert(_txtNotFound, _txtNotFoundBody, "OK");
        }
    }

    private async void OnDelete(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is OrderRowVM vm)
        {
            bool ok = await DisplayAlert(_txtDeleteAsk,
                $"“{vm.Customer} / {vm.OrderNo}” {_txtDeleteBody}",
                _txtYes, _txtCancel);
            if (!ok) return;

            try
            {
                if (File.Exists(OrdersFilePath))
                {
                    var json = await File.ReadAllTextAsync(OrdersFilePath);
                    var list = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();

                    int removed = list.RemoveAll(o => (o.OrderNo ?? "") == (vm.OrderNo ?? ""));
                    if (removed > 0)
                    {
                        var newJson = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
                        await File.WriteAllTextAsync(OrdersFilePath, newJson);
                    }
                }

                await LoadAsync(SearchBox.Text?.Trim());
            }
            catch (Exception ex)
            {
                await DisplayAlert(_txtError, T("Silme sırasında bir hata oluştu:", "Er is een fout opgetreden bij het verwijderen:", "An error occurred while deleting:") + "\n" + ex.Message, "OK");
            }
        }
    }

    private void OnBulkSameCity(object? sender, EventArgs e)
    {
        _ = DisplayAlert(_txtInfo, _txtBulkMsg, "OK");
    }

    private static IEnumerable<OrderRowVM> DemoData()
    {
        yield return new OrderRowVM("DEMO-1", "Ayşe Yılmaz", 180, 250, "Orta", true,
            DateTime.Today.AddDays(2), DateTime.Today.AddDays(7), "Montaj bekleyen", 0, 0, null, "Rotterdam", 5);
        yield return new OrderRowVM("DEMO-2", "Mehmet Demir", 220, 260, "Sık", false,
            null, DateTime.Today.AddDays(3), "Atölye", 0, 0, null, "Delft", 7);
        yield return new OrderRowVM("DEMO-3", "Derya Kurt", 160, 230, "Seyrek", true,
            DateTime.Today.AddDays(-1), null, "Ölçü alınacak", 0, 0, DateTime.Today.AddDays(-1), "Utrecht", null);
    }

    private static TService? SafeGetService<TService>() where TService : class
    {
        try { return ServiceHelper.GetService<TService>(); }
        catch { return null; }
    }

    private sealed class AtolyeEntryWrapper
    {
        public int FormNo { get; set; }
        public OrderSnapshot? Order { get; set; }
    }
}

/* ————— ViewModel ————— */
public record OrderRowVM(
    string OrderNo,
    string Customer,
    double Width,
    double Height,
    string Pleat,
    bool HasMount,
    DateTime? InstallDate,
    DateTime? DeliveryDate,
    string Status,
    double GrandTotal,
    double Prepayment,
    DateTime? MeasurementDate,
    string? City,
    int? FormNo)
{
    public int No { get; set; }
    public bool IsWorkshopMode { get; set; }

    public string Summary => $"{Width:0}×{Height:0} cm • Pile: {Pleat} • Montaj: {(HasMount ? "Var" : "Yok")}";
    public double Remaining => Math.Max(0, GrandTotal - Prepayment);
    public string RemainingText => $"{Remaining:0.##}";

    public string MeasurementDateText => MeasurementDate is null ? "-" : $"{MeasurementDate:dd.MM.yyyy}";
    public string InstallDateText => InstallDate is null ? "-" : $"{InstallDate:dd.MM.yyyy}";
    public string DeliveryDateText => DeliveryDate is null ? "-" : $"{DeliveryDate:dd.MM.yyyy}";

    // Liste için tarih/aksiyon sütunu
    public string Column2Text { get; set; } = "-";

    // Form No
    public string FormNoText => (FormNo.HasValue && FormNo.Value > 0) ? FormNo.Value.ToString() : "-";

    public string Dates =>
        $"{(InstallDate is null ? "" : $"Montaj/Ölçü: {InstallDate:dd.MM.yyyy}   ")}{(DeliveryDate is null ? "" : $"Teslim: {DeliveryDate:dd.MM.yyyy}")}";

    public Color StatusColor => Status switch
    {
        "Tamamlanan" or "Tamamlandı" or "Voltooid" or "Completed" => Colors.SeaGreen,
        "Teslim edilecekler" or "Teslim Edilecek" or "Te leveren" or "To deliver" => Color.FromArgb("#26A69A"),
        "Montaj bekleyen" or "Montaj Bekleyen" or "Wachten op montage" or "Awaiting installation" => Color.FromArgb("#8E24AA"),
        "Atölye" or "Werkplaats" or "Workshop" => Color.FromArgb("#03A9F4"),
        "Ölçü alınacak" or "Ölçü Alınacak" or "Te meten" or "To measure" => Color.FromArgb("#FF9800"),
        "Yaklaşan" or "Upcoming" => Colors.Orange,
        "Devam" or "In progress" => Colors.DodgerBlue,
        _ => Colors.Gray
    };

    public static OrderRowVM FromSnapshot(OrderSnapshot o)
    {
        var l = (o.Lines != null && o.Lines.Count > 0) ? o.Lines[0] : null;

        static bool ParseHasMount(string? choiceRaw)
        {
            var c = (choiceRaw ?? string.Empty).Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(c)) return false;

            if (c.Contains("montaj yok") || c.Contains("ray ve montaj yok") || c.Contains("yok"))
                return false;
            if (c.Contains("sadece ray"))
                return false;
            if (c.Contains("ray ve montaj"))
                return true;
            if (c.Contains("montaj"))
                return true;

            return false;
        }

        return new OrderRowVM(
            o.OrderNo ?? "",
            o.CustomerName ?? "Müşteri",
            l?.WidthCm ?? 0, l?.HeightCm ?? 0,
            l?.Pile ?? "Orta",
            ParseHasMount(o.InstallationChoice),
            o.InstallationDate,
            o.DeliveryDate,
            string.IsNullOrWhiteSpace(o.Stage) ? "Ölçü alınacak" : o.Stage,
            o.GrandTotal,
            o.Prepayment,
            o.MeasurementDate,
            ExtractCity(o.CustomerAddress),
            o.WorkshopFormNo
        );
    }

    public static OrderRowVM FromOrder(object order)
    {
        dynamic o = order;

        string orderNo = TryRead(o, "OrderNo") ?? Guid.NewGuid().ToString("N");
        string customer = TryRead(o, "CustomerName") ?? TryRead(o, "Customer") ?? "Müşteri";
        double width = TryReadDouble(o, "Width");
        double height = TryReadDouble(o, "Height");
        string pleat = TryRead(o, "Pleat") ?? "Orta";
        bool hasMount = TryReadBool(o, "HasMount") ?? false;
        DateTime? ins = TryReadDate(o, "InstallDate");
        DateTime? del = TryReadDate(o, "DeliveryDate");
        string status = TryRead(o, "Status") ?? "Atölye";
        double grand = TryReadDouble(o, "GrandTotal");
        double prepay = TryReadDouble(o, "Prepayment");
        DateTime? mdate = TryReadDate(o, "MeasurementDate");
        string? city = TryRead(o, "City");
        int? formNo = TryReadInt(o, "WorkshopFormNo") ?? TryReadInt(o, "FormNo");

        return new OrderRowVM(orderNo, customer, width, height, pleat, hasMount, ins, del, status, grand, prepay, mdate, city, formNo);
    }

    private static string? TryRead(dynamic o, string name)
    {
        try { var v = (object?)o?.GetType().GetProperty(name)?.GetValue(o); return v?.ToString(); }
        catch { return null; }
    }
    private static bool? TryReadBool(dynamic o, string name)
        => bool.TryParse(TryRead(o, name), out bool b) ? b : null;
    private static double TryReadDouble(dynamic o, string name)
        => double.TryParse(TryRead(o, name), out double d) ? d : 0d;
    private static int? TryReadInt(dynamic o, string name)
        => int.TryParse(TryRead(o, name), out int v) ? v : null;
    private static DateTime? TryReadDate(dynamic o, string name)
        => DateTime.TryParse(TryRead(o, name), out DateTime d) ? d : null;

    private static string? ExtractCity(string? address)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;
        var parts = address.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return null;
        return parts[^1].Trim();
    }
}

/* ————— Donut Çizici ————— */
internal sealed class PieChartDrawable : IDrawable
{
    private (float value, Color color)[] _slices = Array.Empty<(float, Color)>();

    public void SetSlices((float value, Color color)[] slices) => _slices = slices ?? Array.Empty<(float, Color)>();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.Antialias = true;

        float cx = dirtyRect.Center.X;
        float cy = dirtyRect.Center.Y;
        float radius = Math.Min(dirtyRect.Width, dirtyRect.Height) / 2f;
        float thickness = radius * 0.35f;
        float r = radius - thickness / 2f;

        float total = 0f;
        for (int i = 0; i < _slices.Length; i++) total += _slices[i].value;

        if (total <= 0)
        {
            canvas.StrokeSize = thickness;
            canvas.StrokeColor = Colors.LightGray;
            canvas.DrawCircle(cx, cy, r);
            return;
        }

        canvas.StrokeSize = thickness;
        canvas.StrokeLineCap = LineCap.Butt;

        float start = -90f;
        const float gapDeg = 2.5f;
        var segInfo = new List<(float start, float sweep, Color color, float percent)>();

        for (int i = 0; i < _slices.Length; i++)
        {
            var s = _slices[i];
            if (s.value <= 0) continue;
            float sweep = (s.value / total) * 360f;
            float percent = (s.value / total);
            float drawSweep = MathF.Max(0f, sweep - gapDeg);
            if (drawSweep > 0)
            {
                canvas.StrokeColor = s.color;
                canvas.DrawArc(cx - r, cy - r, r * 2, r * 2, start, drawSweep, false, false);
            }
            segInfo.Add((start, drawSweep, s.color, percent));
            start += sweep;
        }

        canvas.FontSize = Math.Max(12f, thickness * 0.45f);
        foreach (var seg in segInfo)
        {
            if (seg.percent < 0.05f || seg.sweep <= 0f) continue;

            float mid = seg.start + seg.sweep / 2f;
            float rad = mid * (MathF.PI / 180f);

            float labelRadius = r - thickness * 0.55f;
            float x = cx + MathF.Cos(rad) * labelRadius;
            float y = cy + MathF.Sin(rad) * labelRadius;

            string text = $"%{MathF.Round(seg.percent * 100f)}";

            var rect = new RectF(x - 24, y - 12, 48, 24);

            canvas.FontColor = Colors.Black;
            canvas.DrawString(text, rect, HorizontalAlignment.Center, VerticalAlignment.Center);
        }
    }
}

/* ————— Bool tersleyici ————— */
public sealed class BoolInverseConverter : IValueConverter
{
    public static readonly BoolInverseConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b ? !b : value;
}
