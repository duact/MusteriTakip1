// Path: Pages/OrderFormPage.Events.cs
using System;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;                        // <-- gerekli
using CommunityToolkit.Maui.Views;                   // Popup
using Microsoft.Maui.ApplicationModel;               // Launcher
using Microsoft.Maui.ApplicationModel.DataTransfer;  // Share
using Microsoft.Maui.Controls;
using MusteriTakip1.Services;                        // ProductCatalogStore & INotifier, ServiceHelper
using MusteriTakip1.Models;                          // OrderSnapshot, OrderLineSnapshot

namespace MusteriTakip1.Pages
{
    // Bu dosya: sadece event handler gövdeleri
    public partial class OrderFormPage : ContentPage
    {
        // ---- Picker zinciri ----
        private void OnRoomChanged(object? sender, EventArgs e)
        {
            try { UpdateVisibility(); ValidateForm(false); } catch { }
        }

        private void OnWindowChanged(object? sender, EventArgs e)
        {
            try { UpdateVisibility(); ValidateForm(false); } catch { }
        }

        private void OnProductChanged(object? sender, EventArgs e)
        {
            try { UpdateVisibility(); ValidateForm(false); } catch { }
        }

        // ---- Serbest metin alanları ----
        private void OnFieldsChanged(object? sender, TextChangedEventArgs e)
        {
            try { UpdateVisibility(); ValidateForm(false); } catch { }
        }

        private void OnRecalcRequested(object? sender, TextChangedEventArgs e)
        {
            try { Recalculate(); ValidateForm(false); } catch { }
        }

        private void OnPileChanged(object? sender, EventArgs e)
        {
            try { UpdateVisibility(); Recalculate(); ValidateForm(false); } catch { }
        }

        private void OnAppearanceChanged(object? sender, EventArgs e)
        {
            try { UpdateVisibility(); Recalculate(); ValidateForm(false); } catch { }
        }

        // ---- BTW / Ön ödeme ----
        private void OnBtwChanged(object? sender, EventArgs e)
        {
            try { RecalcTotals(); } catch { }
        }

        private void OnPrepaymentChanged(object? sender, TextChangedEventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(PrepaymentEntry.Text))
                    PrepaymentDateLabel.Text = string.Empty;
                else
                    PrepaymentDateLabel.Text = DateTime.Now.ToString("d", System.Threading.Thread.CurrentThread.CurrentUICulture);

                RecalcTotals();
            }
            catch { }
        }

        // ---- Kurulum (ray/montaj) ----
        private void OnInstallationChanged(object? sender, EventArgs e)
        {
            try { RebuildServiceLine(); Renumber(); } catch { }
        }

        // ---- Katalogtan seçim ----
        private async void OnPickFromCatalog(object? sender, EventArgs e)
        {
            try
            {
                await ProductCatalogStore.EnsureLoadedAsync();

                var popup = new ProductPickerPopup();
                var selected = await this.ShowPopupAsync(popup) as ProductCatalogStore.ProductItem;
                if (selected is null) return;

                var tr = CultureInfo.GetCultureInfo("tr-TR");

                ProductNameEntry.Text = selected.UrunAdi ?? string.Empty;
                ProductColorEntry.Text = selected.Renk ?? string.Empty;
                UnitPriceEntry.Text = selected.BirimFiyat > 0 ? selected.BirimFiyat.ToString("0.##", tr) : string.Empty;

                UpdateVisibility();
                Recalculate();
                ValidateForm(false);
            }
            catch (Exception ex)
            {
                await ServiceHelper.GetService<INotifier>().Error($"Katalog seçiminde sorun oluştu.\n{ex.Message}", "Hata");
            }
        }

        // ---- Satır ekle/güncelle/sil ----
        private void OnAddOrUpdate(object? sender, EventArgs e)
        {
            try
            {
                if (!ValidateForm(true)) return;

                var line = BuildCurrentLine();
                if (line is null)
                {
                    _ = ServiceHelper.GetService<INotifier>().Info("Satır bilgileri eksik veya geçersiz.", "Uyarı");
                    return;
                }

                // BİÇİMLEMELER
                var tr = CultureInfo.GetCultureInfo("tr-TR");
                var nl = CultureInfo.GetCultureInfo("nl-NL");
                line.FormattedWidth = line.WidthCm > 0 ? line.WidthCm.ToString("0.##", tr) : "";
                line.FormattedHeight = line.HeightCm > 0 ? line.HeightCm.ToString("0.##", tr) : "";
                line.FormattedQuantity = line.Quantity > 0 ? line.Quantity.ToString("0.##", tr) : "";
                line.FormattedUnitPrice = line.UnitPrice > 0 ? line.UnitPrice.ToString("C", nl) : "";
                line.FormattedAmount = line.Amount > 0 ? line.Amount.ToString("C", nl) : "";

                if (_isEditing && _editingIndex >= 0 && _editingIndex < _summary.Count)
                {
                    line.No = _summary[_editingIndex].No;
                    _summary[_editingIndex] = line;
                    _isEditing = false;
                    _editingIndex = -1;
                    AddButton.Text = T("Ekle", "Toevoegen", "Add");
                }
                else
                {
                    var service = _summary.FirstOrDefault(x => x.IsService);
                    if (service is null)
                        _summary.Add(line);
                    else
                    {
                        int idx = _summary.IndexOf(service);
                        if (idx < 0) _summary.Add(line);
                        else _summary.Insert(idx, line);
                    }
                }

                RebuildServiceLine();
                Renumber();
                ResetFormForNextItem();
            }
            catch { }
        }

        private void OnEditItem(object? sender, EventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.CommandParameter is not OrderLine ln) return;
                int idx = _summary.IndexOf(ln);
                if (idx < 0 || ln.IsService) return;

                int ri = IndexFromAny(RoomsData, ln.Room);
                int wi = IndexFromAny(WindowsData, ln.Window);
                int pi = IndexFromAny(ProductsData, ln.Product);
                int pli = string.IsNullOrWhiteSpace(ln.Pile) ? -1 : IndexFromAny(PilesData, ln.Pile);
                int api = string.IsNullOrWhiteSpace(ln.Appearance) ? -1 : IndexFromAny(AppearanceData, ln.Appearance);

                RoomPicker.SelectedIndex = ri;
                WindowPicker.SelectedIndex = wi;
                ProductPicker.SelectedIndex = pi;

                ProductNameEntry.Text = ln.ProductName;
                ProductColorEntry.Text = ln.Color;

                var tr = CultureInfo.GetCultureInfo("tr-TR");
                UnitPriceEntry.Text = ln.UnitPrice > 0 ? ln.UnitPrice.ToString("0.##", tr) : "";
                WidthEntry.Text = ln.WidthCm > 0 ? ln.WidthCm.ToString("0.##", tr) : "";
                HeightEntry.Text = ln.HeightCm > 0 ? ln.HeightCm.ToString("0.##", tr) : "";
                QuantityEntry.Text = ln.Quantity > 0 ? ln.Quantity.ToString("0.##", tr) : "";
                AmountEntry.Text = ln.Amount > 0 ? ln.Amount.ToString("0.##", tr) : "";

                UpdateVisibility();
                if (pli >= 0) PilePicker.SelectedIndex = pli;
                if (api >= 0) AppearancePicker.SelectedIndex = api;

                _isEditing = true;
                _editingIndex = idx;
                AddButton.Text = T("Güncelle", "Bijwerken", "Update");
            }
            catch { }
        }

        private async void OnDeleteItem(object? sender, EventArgs e)
        {
            try
            {
                if (sender is not Button btn || btn.CommandParameter is not OrderLine ln) return;
                if (ln.IsService) return;

                bool ok = await DisplayAlert(
                    T("Sil", "Verwijderen", "Delete"),
                    T("Seçili satırı silmek istiyor musunuz?", "Geselecteerde regel verwijderen?", "Delete selected line?"),
                    T("Evet", "Ja", "Yes"),
                    T("Hayır", "Nee", "No"));

                if (!ok) return;

                int idx = _summary.IndexOf(ln);
                if (idx >= 0) _summary.RemoveAt(idx);

                if (_isEditing && idx == _editingIndex)
                {
                    _isEditing = false;
                    _editingIndex = -1;
                    AddButton.Text = T("Ekle", "Toevoegen", "Add");
                    ResetFormForNextItem();
                }

                RebuildServiceLine();
                Renumber();
            }
            catch { }
        }

        // ---- Aksiyon butonları ----
        private async void OnMarkToMeasure(object? sender, EventArgs e)
        {
            try
            {
                if (!IsFinalizeReady(out var msg))
                {
                    await ServiceHelper.GetService<INotifier>().Info(msg, "Uyarı");
                    return;
                }

                _selectedMeasureDate ??= DateTime.Today;

                var snap = BuildOrderSnapshot("Ölçü Alınacak", _selectedMeasureDate);
                await SaveOrderLocallyAsync(snap);
                await SaveToOlcuListAsync(snap);

                await ServiceHelper.GetService<INotifier>().Info("Sipariş 'Ölçü Alınacak' listesine eklendi.", "Bilgi");

                BtnToMeasure.IsVisible = false;
                BtnMeasured.IsVisible = true;
                BtnPrintBon.IsVisible = false;

                try { await Navigation.PopToRootAsync(); } catch { /* güvenli çıkış */ }
            }
            catch (Exception ex)
            {
                await ServiceHelper.GetService<INotifier>().Error(ex.Message, "Hata");
            }
        }

        private async void OnMarkMeasured(object? sender, EventArgs e)
        {
            try
            {
                if (!IsFinalizeReady(out var msg))
                {
                    await ServiceHelper.GetService<INotifier>().Info(msg, "Uyarı");
                    return;
                }

                var snap = BuildOrderSnapshot("Atölye", _selectedMeasureDate);

                int formNo = await SaveToAtolyeAsync(snap);
                snap.WorkshopFormNo = formNo;
                _loadedStage = "Atölye";
                _loadedOrderNo = snap.OrderNo;

                FormNoCaption.IsVisible = true;
                FormNoLabel.IsVisible = true;
                FormNoLabel.Text = formNo.ToString();

                await RemoveFromOlcuListAsync(snap.OrderNo ?? string.Empty);
                await SaveOrderLocallyAsync(snap);

                BtnToMeasure.IsVisible = false;
                BtnMeasured.IsVisible = false;
                BtnPrintBon.IsVisible = true;

                await ServiceHelper.GetService<INotifier>().Info($"Sipariş atölyeye aktarıldı. Form No: {formNo}", "Bilgi");

                try { await Navigation.PopToRootAsync(); } catch { /* güvenli çıkış */ }
            }
            catch (Exception ex)
            {
                await ServiceHelper.GetService<INotifier>().Error(ex.Message, "Hata");
            }
        }

        private async void OnPrintBons(object? sender, EventArgs e)
        {
            try
            {
                if (!IsFinalizeReady(out var msg))
                {
                    await ServiceHelper.GetService<INotifier>().Info(msg, "Uyarı");
                    return;
                }

                var snap = BuildOrderSnapshot(_loadedStage ?? "Atölye", _selectedMeasureDate);
                var htmlPath = await CreateBonsHtmlAsync(snap);

#if ANDROID
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Bonlar", File = new ShareFile(htmlPath) });
#elif WINDOWS
                await Launcher.Default.OpenAsync(new OpenFileRequest("Bonlar", new ReadOnlyFile(htmlPath)));
#else
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Bonlar", File = new ShareFile(htmlPath) });
#endif
            }
            catch (Exception ex)
            {
                await ServiceHelper.GetService<INotifier>().Error($"Bonlar hazırlanırken bir sorun oluştu:\n{ex.Message}", "Hata");
            }
        }

        private async void OnPrintForm(object? sender, EventArgs e)
        {
            try
            {
                if (!IsFinalizeReady(out var msg))
                {
                    await ServiceHelper.GetService<INotifier>().Info(msg, "Uyarı");
                    return;
                }

                var order = BuildOrderSnapshot(_loadedStage ?? "Sipariş", _selectedMeasureDate);
                var htmlPath = await CreatePrintableHtmlAsync(order);

#if ANDROID
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Sipariş Formu", File = new ShareFile(htmlPath) });
#elif WINDOWS
                await Launcher.Default.OpenAsync(new OpenFileRequest("Sipariş Formu", new ReadOnlyFile(htmlPath)));
#else
                await Share.Default.RequestAsync(new ShareFileRequest { Title = "Sipariş Formu", File = new ShareFile(htmlPath) });
#endif
            }
            catch (Exception ex)
            {
                await ServiceHelper.GetService<INotifier>().Error($"Yazdırma sırasında bir sorun oluştu:\n{ex.Message}", "Hata");
            }
        }
    }
}
