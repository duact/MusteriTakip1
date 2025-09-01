using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel; // MainThread
using MusteriTakip1.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace MusteriTakip1.Pages;

public partial class FinanceReportPage : ContentPage
{
    // ---------- ViewModels ----------
    private sealed class CostRowVM
    {
        public int FormNo { get; init; }
        public DateTime Date { get; init; }
        public string DateText => Date == DateTime.MinValue ? "—" : Date.ToString("dd.MM.yyyy");
        public string Customer { get; init; } = "-";
        public decimal Cost { get; init; }
        public string CostText => FormatCurrency(Cost);
    }

    // ---------- State ----------
    private readonly ObservableCollection<CostRowVM> _rows = new();
    private List<OrderSnapshot> _allOrders = new();
    private int _year;
    private int _month;

    // File watcher / polling
    private FileSystemWatcher? _ordersWatcher;
    private CancellationTokenSource? _pollCts;
    private volatile bool _pendingReload;
    private DateTime _lastOrdersWriteUtc;

    public FinanceReportPage()
    {
        InitializeComponent();
        CvWorkshopCosts.ItemsSource = _rows;
        InitPickers();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadOrdersAsync();
        ApplyFiltersAndBind();

        _lastOrdersWriteUtc = GetOrdersWriteUtc();
        StartWatchingOrders();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        StopWatchingOrders();
    }

    // ---------- UI: Year/Month ----------
    private void InitPickers()
    {
        var months = Enumerable.Range(1, 12)
            .Select(m => new { m, name = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(m) })
            .ToList();

        MonthPicker.ItemsSource = months.Select(x => x.name).ToList();

        _year = DateTime.Now.Year;
        _month = DateTime.Now.Month;

        YearPicker.ItemsSource = new List<int> { _year - 1, _year, _year + 1 };
        YearPicker.SelectedItem = _year;
        MonthPicker.SelectedIndex = _month - 1;
    }

    private void OnYearChanged(object? sender, EventArgs e)
    {
        if (YearPicker.SelectedItem is int y) { _year = y; ApplyFiltersAndBind(); }
    }

    private void OnMonthChanged(object? sender, EventArgs e)
    {
        if (MonthPicker.SelectedIndex >= 0) { _month = MonthPicker.SelectedIndex + 1; ApplyFiltersAndBind(); }
    }

    // ---------- Data load ----------
    private static string OrdersFilePath => Path.Combine(FileSystem.AppDataDirectory, "orders.json");

    private async Task LoadOrdersAsync()
    {
        try
        {
            if (File.Exists(OrdersFilePath))
            {
                var json = await File.ReadAllTextAsync(OrdersFilePath, Encoding.UTF8);
                _allOrders = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();
            }
            else _allOrders = new();
        }
        catch
        {
            _allOrders = new();
        }
    }

    // ---------- Filtering & binding ----------
    private void ApplyFiltersAndBind()
    {
        _rows.Clear();

        bool IsInMonth(OrderSnapshot o)
        {
            var d = GetOrderDate(o);

            // EKSİK TARİHLİ (yeni) formlar: seçili ay/yıl “şu an” ise dahil et
            if (d == DateTime.MinValue)
            {
                var now = DateTime.Now;
                return now.Year == _year && now.Month == _month;
            }

            return d.Year == _year && d.Month == _month;
        }

        static DateTime GetDateForSort(OrderSnapshot o) =>
            o.MeasurementDate ?? o.InstallationDate ?? o.DeliveryDate ?? DateTime.MinValue;

        var monthOrders = _allOrders
            .Where(o => (o.WorkshopFormNo ?? 0) > 0)
            .Where(IsInMonth)
            .GroupBy(o => o.WorkshopFormNo!.Value)
            .Select(g => g.OrderByDescending(GetDateForSort).First())
            .OrderBy(o => o.WorkshopFormNo)
            .ToList();

        decimal totalAtolye = 0m;
        decimal totalPrepay = 0m;
        decimal totalRemain = 0m;

        foreach (var o in monthOrders)
        {
            var cost = CalcAtolyeMaliyeti(o);
            totalAtolye += cost;

            totalPrepay += (decimal)Safe(o.Prepayment);
            totalRemain += (decimal)Math.Max(0, Safe(o.GrandTotal) - Safe(o.Prepayment));

            _rows.Add(new CostRowVM
            {
                FormNo = o.WorkshopFormNo ?? 0,
                Date = GetOrderDate(o), // DateTime.MinValue ise listede "—" görünecek
                Customer = o.CustomerName ?? "-",
                Cost = cost
            });
        }

        // 1) Atölye maliyetleri
        LblWorkshopCost.Text = FormatCurrency(totalAtolye);

        // 2) Ön ödeme & Kalan bakiye
        LblPrepayment.Text = FormatCurrency(totalPrepay);
        LblRemaining.Text = FormatCurrency(totalRemain);

        // 3) Toplam maliyetler & Kâr – henüz tasarlanmadı
        LblTotalCost.Text = "—";
        LblProfit.Text = "—";
        LblProfit.TextColor = Colors.Black;
    }

    private static DateTime GetOrderDate(OrderSnapshot o) =>
        o.MeasurementDate ?? o.InstallationDate ?? o.DeliveryDate ?? DateTime.MinValue;

    // ---------- Hesap: Atölye Maliyetleri ----------
    // 1) "Dalga pile" → miktar × 7.5
    // 2) tek/çift/düz pile ise:
    //    - ürün "perde"      → miktar × 6.5
    //    - ürün "tül perde"  → miktar × 5.5
    private static decimal CalcAtolyeMaliyeti(OrderSnapshot order)
    {
        if (order?.Lines == null) return 0m;

        var orderPleat = DetectPleatFromObject(order);
        decimal total = 0m;

        foreach (var ln in order.Lines)
        {
            double qty = GetQuantity(ln);
            if (qty <= 0) continue;

            var pleat = orderPleat != PleatType.Unknown ? orderPleat : DetectPleatFromObject(ln);
            var prod = DetectProductKind(ln);

            decimal lineCost = 0m;

            if (pleat == PleatType.Dalga)
            {
                lineCost = (decimal)qty * 7.5m;
            }
            else if (pleat == PleatType.Tek || pleat == PleatType.Cift || pleat == PleatType.Duz)
            {
                if (prod == ProductKind.TulPerde)
                    lineCost = (decimal)qty * 5.5m;
                else if (prod == ProductKind.Perde)
                    lineCost = (decimal)qty * 6.5m;
            }

            total += lineCost;
        }

        return decimal.Round(total, 2);
    }

    // ---------- Yardımcılar ----------
    private enum PleatType { Unknown, Dalga, Tek, Cift, Duz }
    private enum ProductKind { Other, Perde, TulPerde }

    private static PleatType DetectPleatFromObject(object? obj)
    {
        if (obj == null) return PleatType.Unknown;

        var keys = new[]
        {
            "Pile","PileType","PileTipi","Pleat","PleatType","Ozet","Ozeti","Summary",
            "SiparisOzeti","Aciklama","Description","Notes","Notlar"
        };

        foreach (var k in keys)
        {
            var s = TryReadString(obj, k);
            if (string.IsNullOrWhiteSpace(s)) continue;

            var n = Normalize(s);
            if (n.Contains("dalga")) return PleatType.Dalga;
            if (n.Contains("tek")) return PleatType.Tek;
            if (n.Contains("cift") || n.Contains("double")) return PleatType.Cift;
            if (n.Contains("duz") || n.Contains("flat")) return PleatType.Duz;
        }

        return PleatType.Unknown;
    }

    private static ProductKind DetectProductKind(object? line)
    {
        var s = string.Join(" ",
            TryReadString(line, "ProductName"),
            TryReadString(line, "UrunAdi"),
            TryReadString(line, "Product"),
            TryReadString(line, "Description"),
            TryReadString(line, "Aciklama"));

        var n = Normalize(s);

        if (n.Contains("tul ") || n.EndsWith("tul") || n.Contains("tul perde"))
            return ProductKind.TulPerde;

        if (n.Contains("perde"))
            return ProductKind.Perde;

        return ProductKind.Other;
    }

    private static string Normalize(string? s)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        s = s.ToLowerInvariant();

        s = s.Replace("ç", "c").Replace("ğ", "g").Replace("ı", "i")
             .Replace("ö", "o").Replace("ş", "s").Replace("ü", "u")
             .Replace("Ç", "c").Replace("Ğ", "g").Replace("İ", "i")
             .Replace("Ö", "o").Replace("Ş", "s").Replace("Ü", "u");

        s = Regex.Replace(s, @"\s+", " ").Trim();
        return s;
    }

    private static double GetQuantity(object? ln)
    {
        if (ln == null) return 0;
        double? q =
            TryReadNumber(ln, "Quantity") ?? TryReadNumber(ln, "Qty") ??
            TryReadNumber(ln, "Miktar") ?? TryReadNumber(ln, "Adet") ??
            TryReadNumber(ln, "Pieces") ?? TryReadNumber(ln, "Piece") ??
            TryReadNumber(ln, "Count") ?? TryReadNumber(ln, "Amount");
        return q ?? 0;
    }

    private static double? TryReadNumber(object? obj, string prop)
    {
        if (obj is null) return null;
        try
        {
            var pi = obj.GetType().GetProperty(prop);
            if (pi == null) return null;
            var v = pi.GetValue(obj);
            if (v is null) return null;

            if (v is double d) return d;
            if (v is float f) return f;
            if (v is int i) return i;
            if (v is long l) return l;
            if (v is decimal m) return (double)m;

            var s = v.ToString();
            if (string.IsNullOrWhiteSpace(s)) return null;

            if (double.TryParse(s, NumberStyles.Any, CultureInfo.CurrentCulture, out var cur)) return cur;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var inv)) return inv;

            var cleaned = Regex.Replace(s, @"[^\d\-,\.]", "").Replace(',', '.');
            if (double.TryParse(cleaned, NumberStyles.Any, CultureInfo.InvariantCulture, out var flex)) return flex;
        }
        catch { }
        return null;
    }

    private static string? TryReadString(object? obj, string prop)
    {
        if (obj is null) return null;
        try { return obj.GetType().GetProperty(prop)?.GetValue(obj)?.ToString(); } catch { return null; }
    }

    private static double Safe(double v) =>
        (double.IsNaN(v) || double.IsInfinity(v)) ? 0 : v;

    private static string FormatCurrency(decimal value) =>
        string.Format(CultureInfo.GetCultureInfo("nl-NL"), "{0:C}", value);

    // ---------- File watcher + polling yedek ----------

    private void StartWatchingOrders()
    {
        StopWatchingOrders();

        try
        {
            var dir = Path.GetDirectoryName(OrdersFilePath);
            var file = Path.GetFileName(OrdersFilePath);

            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
            {
                _ordersWatcher = new FileSystemWatcher(dir, file)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName | NotifyFilters.CreationTime,
                    IncludeSubdirectories = false,
                    EnableRaisingEvents = true
                };

                _ordersWatcher.Changed += OnOrdersFileChanged;
                _ordersWatcher.Created += OnOrdersFileChanged;
                _ordersWatcher.Renamed += OnOrdersFileChanged;
                _ordersWatcher.Deleted += OnOrdersFileChanged;
            }
        }
        catch { }

        _pollCts = new CancellationTokenSource();
        _ = PollOrdersFileAsync(_pollCts.Token);
    }

    private void StopWatchingOrders()
    {
        try
        {
            if (_ordersWatcher != null)
            {
                _ordersWatcher.EnableRaisingEvents = false;
                _ordersWatcher.Changed -= OnOrdersFileChanged;
                _ordersWatcher.Created -= OnOrdersFileChanged;
                _ordersWatcher.Renamed -= OnOrdersFileChanged;
                _ordersWatcher.Deleted -= OnOrdersFileChanged;
                _ordersWatcher.Dispose();
            }
        }
        catch { }
        finally { _ordersWatcher = null; }

        try { _pollCts?.Cancel(); } catch { }
        _pollCts = null;
    }

    private void OnOrdersFileChanged(object? sender, FileSystemEventArgs e)
    {
        _pendingReload = true;
        _ = ReloadFromWatcherAsync();
    }

    private async Task ReloadFromWatcherAsync()
    {
        await Task.Delay(250); // debounce
        if (!_pendingReload) return;
        _pendingReload = false;

        var currentUtc = GetOrdersWriteUtc();
        if (currentUtc <= _lastOrdersWriteUtc) return;
        _lastOrdersWriteUtc = currentUtc;

        await MainThread.InvokeOnMainThreadAsync(async () =>
        {
            await LoadOrdersAsync();
            ApplyFiltersAndBind();
        });
    }

    private async Task PollOrdersFileAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var t = GetOrdersWriteUtc();
                if (t > _lastOrdersWriteUtc)
                {
                    _lastOrdersWriteUtc = t;
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        await LoadOrdersAsync();
                        ApplyFiltersAndBind();
                    });
                }
            }
            catch { }
            await Task.Delay(1500, ct);
        }
    }

    private static DateTime GetOrdersWriteUtc()
    {
        try
        {
            if (File.Exists(OrdersFilePath))
                return File.GetLastWriteTimeUtc(OrdersFilePath);
        }
        catch { }
        return DateTime.MinValue;
    }
}
