// Path: Pages/NewCustomerPage.xaml.cs
using Microsoft.Maui.Controls;
using MusteriTakip1.Models;
using MusteriTakip1.Services;
using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;                    // Thread.CurrentThread için

namespace MusteriTakip1.Pages
{
    public partial class NewCustomerPage : ContentPage
    {
        private readonly IPostcodeLookupService _postcode;
        private bool _changingFirst;
        private bool _changingLast;

        // Canlı düzenleme bayrakları
        private bool _changingPc;
        private bool _changingHno;

        private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

        public NewCustomerPage()
        {
            InitializeComponent();
            _postcode = ServiceHelper.GetService<IPostcodeLookupService>();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            ReloadTexts();
        }

        private static string CurrentLang() => Thread.CurrentThread.CurrentUICulture.TwoLetterISOLanguageName;
        private static string T(string tr, string nl, string en)
            => CurrentLang() switch { "nl" => nl, "en" => en, _ => tr };

        private void ReloadTexts()
        {
            Title = T("Yeni Müşteri", "Nieuwe Klant", "New Customer");

            FirstNameLabel.Text = T("Ad", "Voornaam", "First Name");
            FirstNameEntry.Placeholder = T("Ad", "Voornaam", "First Name");

            LastNameLabel.Text = T("SOYAD", "ACHTERNAAM", "LAST NAME");
            LastNameEntry.Placeholder = T("SOYAD", "ACHTERNAAM", "LAST NAME");

            PhoneLabel.Text = T("Telefon (NL)", "Telefoon (NL)", "Phone (NL)");
            PhoneEntry.Placeholder = T("06xxxxxxxx", "06xxxxxxxx", "06xxxxxxxx");

            PostcodeLabel.Text = T("Posta Kodu", "Postcode", "Postcode");
            PostcodeEntry.Placeholder = T("1234 AB", "1234 AB", "1234 AB");

            HouseNoLabel.Text = T("Kapı No", "Huisnr", "House No");
            HouseNoEntry.Placeholder = T("16a", "16a", "16a");

            FetchAddressButton.Text = T("Adres Getir", "Adres Ophalen", "Fetch Address");

            StreetNoLabel.Text = T("Sokak + No", "Straat + Nr", "Street + No");
            StreetAndNoEntry.Placeholder = T("Sokak 1", "Straat 1", "Street 1");

            CityLabel.Text = T("Şehir", "Stad", "City");
            CityEntry.Placeholder = T("Şehir", "Stad", "City");

            MunicipalityLabel.Text = T("Belediye (Gemeente)", "Gemeente", "Municipality");
            MunicipalityEntry.Placeholder = T("Belediye", "Gemeente", "Municipality");

            AddressLineLabel.Text = T("Adres Satırı", "Adresregel", "Address Line");
            AddressLineEntry.Placeholder = T("Tam adres satırı", "Volledig adres", "Full address");

            SaveContinueButton.Text = T("Kaydet ve Devam", "Opslaan en Verder", "Save & Continue");
        }

        private void OnFirstNameChanged(object? sender, TextChangedEventArgs e)
        {
            if (_changingFirst) return;

            var raw = e.NewTextValue ?? string.Empty;
            if (string.IsNullOrWhiteSpace(raw)) return;

            var trimmed = raw.TrimStart();

            string cased;
            if (trimmed.Length == 0)
            {
                cased = string.Empty;
            }
            else if (trimmed.Length == 1)
            {
                cased = char.ToUpper(trimmed[0], Tr).ToString();
            }
            else
            {
                // CA1845 uyumlu: Substring yok, tek tahsiste oluştur
                var first = char.ToUpper(trimmed[0], Tr);
                cased = string.Create(trimmed.Length, (first, trimmed), static (span, state) =>
                {
                    span[0] = state.first;
                    state.trimmed.AsSpan(1).CopyTo(span[1..]);
                });
            }

            if (!string.Equals(raw, cased, StringComparison.Ordinal))
            {
                _changingFirst = true;
                FirstNameEntry.Text = cased;
                _changingFirst = false;
            }
        }

        private void OnLastNameChanged(object? sender, TextChangedEventArgs e)
        {
            if (_changingLast) return;
            var t = (e.NewTextValue ?? string.Empty).Trim();
            var upper = t.ToUpper(Tr);
            if (!string.Equals(t, upper, StringComparison.Ordinal))
            {
                _changingLast = true;
                LastNameEntry.Text = upper;
                _changingLast = false;
            }
        }

        // Posta kodunu canlı normalize/biçimlendir (örn. 1234ab -> 1234 AB)
        private void OnPostcodeChanged(object? sender, TextChangedEventArgs e)
        {
            if (_changingPc) return;

            var raw = e.NewTextValue ?? string.Empty;

            // Harf/rakam dışını at, harfleri büyüt
            var filtered = Regex.Replace(raw, @"[^A-Za-z0-9]", string.Empty).ToUpperInvariant();

            // Görsel format: 1234 AB  (CA1845: span tabanlı birleştirme)
            string display;
            if (filtered.Length <= 4)
            {
                display = filtered;
            }
            else
            {
                int tailLen = Math.Min(2, filtered.Length - 4);
                display = string.Concat(filtered.AsSpan(0, 4), " ".AsSpan(), filtered.AsSpan(4, tailLen));
            }

            if (!string.Equals(display, raw, StringComparison.Ordinal))
            {
                _changingPc = true;
                PostcodeEntry.Text = display;
                _changingPc = false;
            }
        }

        // Kapı noyu canlı normalize et (örn. 16-a -> 16A)
        private void OnHouseNoChanged(object? sender, TextChangedEventArgs e)
        {
            if (_changingHno) return;

            var raw = e.NewTextValue ?? string.Empty;

            // Boşluk, /, _, - vb. karakterleri at; sadece harf/rakam kalsın
            var filtered = Regex.Replace(raw, @"[^A-Za-z0-9]", string.Empty);

            // Şekil: önde sayılar, sonra ek (harf/rakam) — eki BÜYÜK yap
            var m = Regex.Match(filtered, @"^(?<n>\d+)(?<a>[A-Za-z0-9]*)$");
            if (m.Success)
                filtered = m.Groups["n"].Value + m.Groups["a"].Value.ToUpperInvariant();
            else
                filtered = filtered.ToUpperInvariant();

            if (!string.Equals(filtered, raw, StringComparison.Ordinal))
            {
                _changingHno = true;
                HouseNoEntry.Text = filtered;
                _changingHno = false;
            }
        }

        private async void OnFetchAddress(object? sender, EventArgs e)
        {
            var pc = NormalizePostcode(PostcodeEntry.Text);
            var hno = (HouseNoEntry.Text ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(pc) || string.IsNullOrWhiteSpace(hno))
            {
                await DisplayAlert(
                    T("Uyarı", "Waarschuwing", "Warning"),
                    T("Posta kodu ve kapı numarası gerekli.", "Postcode en huisnummer zijn vereist.", "Postcode and house number are required."),
                    T("Tamam", "OK", "OK"));
                return;
            }

            try
            {
                if (sender is Button b) b.IsEnabled = false;

                var result = await _postcode.LookupAsync(pc, hno);
                if (result == null)
                {
                    await DisplayAlert(
                        T("Adres bulunamadı", "Adres niet gevonden", "Address not found"),
                        T("Eşleşen adres yok veya servis yanıt vermedi.", "Geen overeenkomend adres of service reageerde niet.", "No matching address or the service did not respond."),
                        T("Kapat", "Sluiten", "Close"));
                    return;
                }

                StreetAndNoEntry.Text = result.StreetAndNo ?? string.Empty;
                CityEntry.Text = result.City ?? string.Empty;
                MunicipalityEntry.Text = result.Municipality ?? string.Empty;
                if (ProvinceEntry != null)
                    ProvinceEntry.Text = result.Province ?? string.Empty;

                if (!string.IsNullOrWhiteSpace(result.AddressLine))
                    AddressLineEntry.Text = result.AddressLine;
                else
                    AddressLineEntry.Text = $"{result.StreetAndNo}, {result.Postcode} {result.City}".Trim().Trim(',', ' ');
            }
            catch (Exception ex)
            {
                await DisplayAlert(
                    T("Adres bulunamadı", "Adres niet gevonden", "Address not found"),
                    T("Adres sorgusunda hata oluştu.", "Er is een fout opgetreden bij adresopvraag.", "An error occurred during address lookup.") + "\n" + ex.Message,
                    T("Kapat", "Sluiten", "Close"));
            }
            finally
            {
                if (sender is Button btn) btn.IsEnabled = true;
            }
        }

        private static string NormalizePostcode(string? raw)
        {
            var cleaned = Regex.Replace(raw ?? string.Empty, @"\s+", "");
            var m = Regex.Match(cleaned, @"^(?<d>\d{4})(?<l>[A-Za-z]{2})$");
            if (m.Success)
                return m.Groups["d"].Value + m.Groups["l"].Value.ToUpperInvariant();
            return cleaned.ToUpperInvariant();
        }

        private async void OnSaveAndContinue(object? sender, EventArgs e)
        {
            var customer = new Customer
            {
                FirstName = Capital(FirstNameEntry.Text),
                LastName = (LastNameEntry.Text ?? string.Empty).ToUpper(Tr),
                Phone = (PhoneEntry.Text ?? string.Empty).Trim(),

                // Adres
                StreetAndNo = StreetAndNoEntry.Text ?? string.Empty,
                City = CityEntry.Text ?? string.Empty,
                Municipality = MunicipalityEntry.Text ?? string.Empty,
                Province = ProvinceEntry?.Text ?? string.Empty,
                AddressLine = AddressLineEntry.Text ?? string.Empty,

                // DÜZELTME: Posta kodunu normalize edip modele yaz
                Postcode = NormalizePostcode(PostcodeEntry.Text),

                // Sıralama/raporda kullanılıyor
                CreatedAt = DateTime.Now
            };

            await Navigation.PushAsync(new OrderFormPage(customer));
        }

        private static string Capital(string? s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            s = s.Trim();

            if (s.Length == 1)
                return char.ToUpper(s[0], Tr).ToString();

            // CA1845 uyumlu ve kültür duyarlı: tek tahsiste üret
            var first = char.ToUpper(s[0], Tr);
            return string.Create(s.Length, (first, s), static (span, state) =>
            {
                span[0] = state.first;
                state.s.AsSpan(1).CopyTo(span[1..]);
            });
        }
    }
}
