// Path: Pages/OrderFormPage.Persistence.cs
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using MusteriTakip1.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MusteriTakip1.Services;

namespace MusteriTakip1.Pages
{
    public partial class OrderFormPage : ContentPage
    {
        private static string SiparislerDir => Path.Combine(FileSystem.AppDataDirectory, "siparisler");
        private static string OlcuListPath => Path.Combine(SiparislerDir, "olcualinacak.json");
        private static string AtolyeListPath => Path.Combine(SiparislerDir, "atolye.json");

        private sealed class AtolyeEntry
        {
            public int FormNo { get; set; }
            public OrderSnapshot Order { get; set; } = new OrderSnapshot();
            public bool BonsPrinted { get; set; }
            public DateTime? BonsPrintedAt { get; set; }
        }

        private static async Task<List<OrderSnapshot>> ReadOlcuListAsync()
        {
            try
            {
                if (!File.Exists(OlcuListPath)) return new();
                var json = await File.ReadAllTextAsync(OlcuListPath);
                return JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();
            }
            catch { return new(); }
        }

        private static async Task SaveToOlcuListAsync(OrderSnapshot order)
        {
            Directory.CreateDirectory(SiparislerDir);
            var list = await ReadOlcuListAsync();
            list = list.Where(o => !string.Equals(o.OrderNo, order.OrderNo, StringComparison.OrdinalIgnoreCase)).ToList();
            list.Add(order);
            var json = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
            await File.WriteAllTextAsync(OlcuListPath, json);
        }

        private static async Task RemoveFromOlcuListAsync(string orderNo)
        {
            if (!File.Exists(OlcuListPath)) return;
            try
            {
                var json = await File.ReadAllTextAsync(OlcuListPath);
                var list = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new();
                list = list.Where(o => !string.Equals(o.OrderNo, orderNo, StringComparison.OrdinalIgnoreCase)).ToList();
                var outJson = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
                await File.WriteAllTextAsync(OlcuListPath, outJson);
            }
            catch { }
        }

        private static async Task<List<AtolyeEntry>> ReadAtolyeListAsync()
        {
            try
            {
                if (!File.Exists(AtolyeListPath)) return new();
                var json = await File.ReadAllTextAsync(AtolyeListPath);
                return JsonSerializer.Deserialize<List<AtolyeEntry>>(json) ?? new();
            }
            catch { return new(); }
        }

        private static async Task<int> NextFormNoAsync()
        {
            var list = await ReadAtolyeListAsync();
            return list.Count == 0 ? 1 : list.Max(x => x.FormNo) + 1;
        }

        private static async Task<int> SaveToAtolyeAsync(OrderSnapshot order, int? specifiedFormNo = null)
        {
            Directory.CreateDirectory(SiparislerDir);
            var list = await ReadAtolyeListAsync();
            var next = specifiedFormNo ?? (list.Count == 0 ? 1 : list.Max(x => x.FormNo) + 1);
            list.Add(new AtolyeEntry { FormNo = next, Order = order });
            var json = JsonSerializer.Serialize(list, ServiceHelper.JsonIndentedOptions);
            await File.WriteAllTextAsync(AtolyeListPath, json);
            return next;
        }

        private static string OrdersFilePath => Path.Combine(FileSystem.AppDataDirectory, "orders.json");

        private static async Task SaveOrderLocallyAsync(OrderSnapshot order)
        {
            List<OrderSnapshot>? all;
            if (File.Exists(OrdersFilePath))
            {
                var json = await File.ReadAllTextAsync(OrdersFilePath);
                all = JsonSerializer.Deserialize<List<OrderSnapshot>>(json) ?? new List<OrderSnapshot>();
            }
            else all = new List<OrderSnapshot>();

            all = all.Where(o => !string.Equals(o.OrderNo, order.OrderNo, StringComparison.OrdinalIgnoreCase)).ToList();
            all.Add(order);

            var outJson = JsonSerializer.Serialize(all, ServiceHelper.JsonIndentedOptions);
            await File.WriteAllTextAsync(OrdersFilePath, outJson);
        }

        private static string IndexToInstallChoice(int idx) => idx switch
        {
            0 => INSTALL_NONE,
            1 => INSTALL_RAIL,
            2 => INSTALL_BOTH,
            _ => ""
        };

        private static int ChoiceToIndex(string? choice) => choice switch
        {
            INSTALL_NONE => 0,
            INSTALL_RAIL => 1,
            INSTALL_BOTH => 2,
            _ => -1
        };

        private OrderSnapshot BuildOrderSnapshot(string stage, DateTime? measureDate)
        {
            var lines = _summary.Where(x => !x.IsService)
                                .Select(x => new OrderLineSnapshot
                                {
                                    Room = x.Room,
                                    Window = x.Window,
                                    Product = x.Product,
                                    ProductName = x.ProductName,
                                    Color = x.Color,
                                    Pile = x.Pile,
                                    Appearance = x.Appearance,
                                    WidthCm = x.WidthCm,
                                    HeightCm = x.HeightCm,
                                    Quantity = x.Quantity,
                                    UnitPrice = x.UnitPrice,
                                    Amount = x.Amount
                                })
                                .ToList();

            var service = _summary.FirstOrDefault(x => x.IsService);

            var orderNo = string.IsNullOrWhiteSpace(_loadedOrderNo)
                          ? "ORD-" + DateTime.Now.ToString("yyyyMMdd-HHmmss")
                          : _loadedOrderNo!;

            // --- YENİ: mevcut ekranda varsa Form No'yu snapshot'a koy ---
            int? workshopFormNo = null;
            if (int.TryParse(FormNoLabel?.Text, out var parsed))
                workshopFormNo = parsed;
            // --- /YENİ ---

            return new OrderSnapshot
            {
                OrderNo = orderNo,
                Stage = stage,
                MeasurementDate = measureDate,
                CustomerName = CustomerNameLabel.Text ?? "-",
                CustomerPhone = CustomerPhoneLabel.Text ?? "-",
                CustomerAddress = CustomerAddressLabel.Text ?? "-",
                CreatedAt = DateTime.Now,
                Subtotal = _lastSubtotal,
                Vat = _lastVat,
                GrandTotal = _lastGrandTotal,
                Prepayment = Calc_ReadDoubleTr(PrepaymentEntry.Text),
                PrepaymentDate = string.IsNullOrEmpty(PrepaymentDateLabel.Text) ? null : DateTime.Now,
                InstallationChoice = IndexToInstallChoice(InstallationPicker.SelectedIndex),
                InstallationAmount = service?.Amount ?? 0,
                Lines = lines,
                WorkshopFormNo = workshopFormNo          // <<< YENİ: PDF/Bon'da Form No görünsün
            };
        }

        private void ClearWholeForm()
        {
            _summary.Clear();
            InstallationPicker.SelectedIndex = -1;

            PrepaymentEntry.Text = "";
            PrepaymentDateLabel.Text = "";
            BtwPicker.SelectedIndex = 0;

            _loadedStage = null;
            _loadedOrderNo = null;

            ResetFormForNextItem();
            RecalcTotals();
            UpdateFinalizeButtons();

            FormNoCaption.IsVisible = false;
            FormNoLabel.IsVisible = false;
            FormNoLabel.Text = "";
        }

        // JSON'dan forma yükleme
        private void LoadFromSnapshot(OrderSnapshot s)
        {
            _loadedStage = s.Stage;
            _loadedOrderNo = s.OrderNo?.Trim();

            CustomerNameLabel.Text = s.CustomerName ?? "-";
            CustomerPhoneLabel.Text = s.CustomerPhone ?? "-";
            CustomerAddressLabel.Text = s.CustomerAddress ?? "-";
            CustomerNameCopyLabel.Text = CustomerNameLabel.Text;
            TodayLabel.Text = DateTime.Now.ToString("d", System.Threading.Thread.CurrentThread.CurrentUICulture);

            var hasFormNo = s.WorkshopFormNo.HasValue && s.WorkshopFormNo.Value > 0;
            FormNoCaption.IsVisible = hasFormNo && string.Equals(s.Stage, "Atölye", StringComparison.OrdinalIgnoreCase);
            FormNoLabel.IsVisible = FormNoCaption.IsVisible;
            FormNoLabel.Text = hasFormNo ? s.WorkshopFormNo!.Value.ToString() : "";

            _summary.Clear();

            var nl = CultureInfo.GetCultureInfo("nl-NL");
            var tr = CultureInfo.GetCultureInfo("tr-TR");

            foreach (var ln in s.Lines ?? new())
            {
                _summary.Add(new OrderLine
                {
                    No = _summary.Count + 1,
                    Room = LocalizeFromAny(RoomsData, ln.Room),
                    Window = LocalizeFromAny(WindowsData, ln.Window),
                    Product = LocalizeFromAny(ProductsData, ln.Product),
                    ProductName = ln.ProductName,
                    Color = ln.Color,
                    Pile = LocalizeFromAny(PilesData, string.IsNullOrWhiteSpace(ln.Pile) ? "-" : ln.Pile),
                    Appearance = LocalizeFromAny(AppearanceData, string.IsNullOrWhiteSpace(ln.Appearance) ? "-" : ln.Appearance),
                    WidthCm = ln.WidthCm,
                    HeightCm = ln.HeightCm,
                    Quantity = ln.Quantity,
                    UnitPrice = ln.UnitPrice,
                    Amount = ln.Amount,
                    Description = "",
                    FormattedUnitPrice = ln.UnitPrice > 0 ? ln.UnitPrice.ToString("C", nl) : "",
                    FormattedAmount = ln.Amount > 0 ? ln.Amount.ToString("C", nl) : "",
                    FormattedQuantity = ln.Quantity > 0 ? ln.Quantity.ToString("0.##", tr) : "",
                    FormattedWidth = ln.WidthCm > 0 ? ln.WidthCm.ToString("0.##", tr) : "",
                    FormattedHeight = ln.HeightCm > 0 ? ln.HeightCm.ToString("0.##", tr) : "",
                    IsService = false
                });
            }

            InstallationPicker.SelectedIndex = ChoiceToIndex(s.InstallationChoice);
            RebuildServiceLine();

            BtwPicker.SelectedIndex = Math.Abs(s.Vat) > 0.0001 ? 0 : 1;

            PrepaymentEntry.Text = s.Prepayment > 0 ? s.Prepayment.ToString("0.##", tr) : "";
            PrepaymentDateLabel.Text = s.PrepaymentDate.HasValue ? s.PrepaymentDate.Value.ToString("d", System.Threading.Thread.CurrentThread.CurrentUICulture) : "";

            _selectedMeasureDate = s.MeasurementDate;

            try
            {
                if (string.Equals(s.Stage, "Ölçü Alınacak", StringComparison.OrdinalIgnoreCase))
                {
                    BtnToMeasure.IsVisible = false;
                    BtnMeasured.IsVisible = true;
                    BtnPrintBon.IsVisible = false;
                }
                else if (string.Equals(s.Stage, "Atölye", StringComparison.OrdinalIgnoreCase))
                {
                    BtnToMeasure.IsVisible = false;
                    BtnMeasured.IsVisible = false;
                    BtnPrintBon.IsVisible = true;
                }
                else
                {
                    BtnToMeasure.IsVisible = _fromNewCustomer;
                    BtnMeasured.IsVisible = true;
                    BtnPrintBon.IsVisible = false;
                }
            }
            catch { }

            Renumber();
            RecalcTotals();
            UpdateFinalizeButtons();
        }
    }
}
