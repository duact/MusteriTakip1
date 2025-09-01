// Path: Pages/DiagnosticsPage.xaml.cs
using System;
using System.Net.Http;
using Microsoft.Maui.Controls;
using Microsoft.Extensions.Logging;
using MusteriTakip1.Services;

namespace MusteriTakip1.Pages
{
    public partial class DiagnosticsPage : ContentPage
    {
        private readonly IPostcodeLookupService _pdok;
        private readonly ILogger<DiagnosticsPage> _logger;

        // Parametresiz ctor: Sayfa DI ile üretilmiyorsa da çalışsın
        public DiagnosticsPage()
        {
            InitializeComponent();
            _pdok = Services.ServiceHelper.GetService<IPostcodeLookupService>();
            _logger = Services.ServiceHelper.GetService<ILogger<DiagnosticsPage>>();
        }

        private void AddResult(string text, bool ok, string? extraInfo = null)
        {
            int rowIndex = ResultsGrid.RowDefinitions.Count;
            ResultsGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var icon = new Label
            {
                Text = ok ? "✔" : "✖",
                TextColor = ok ? Colors.Green : Colors.Red,
                FontSize = 18,
                VerticalTextAlignment = TextAlignment.Center
            };

            var label = new Label
            {
                Text = text + (ok ? " — OK" : " — HATA") + (string.IsNullOrWhiteSpace(extraInfo) ? string.Empty : $" ({extraInfo})"),
                VerticalTextAlignment = TextAlignment.Center
            };

            ResultsGrid.Add(icon, 0, rowIndex);
            ResultsGrid.Add(label, 1, rowIndex);
        }

        // "PDOK Bağlantı Testi" butonu
        private async void OnPdokTestClicked(object sender, EventArgs e)
        {
            // 1) Servis üstünden dene
            try
            {
                _logger.LogInformation("PDOK bağlantı testi (servis) başlıyor...");
                var r = await _pdok.LookupAsync("1012JS", "1");
                bool ok = r != null && !string.IsNullOrWhiteSpace(r.StreetAndNo);
                var info = ok ? (r!.AddressLine ?? ($"{r.StreetAndNo}, {r.Postcode} {r.City}")) : "Sonuç yok";
                AddResult("PDOK Bağlantı (Servis)", ok, info);
            }
            catch (Exception ex)
            {
                AddResult("PDOK Bağlantı (Servis)", false, ex.GetType().Name);
                _logger.LogError(ex, "PDOK servis testinde hata");
            }

            // 2) Ham GET
            try
            {
                var url = BuildPdokTestUrl("1012JS", "1");
                var httpFactory = Services.ServiceHelper.GetService<IHttpClientFactory>();
                using var client = httpFactory != null
                    ? httpFactory.CreateClient("default")
                    : new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

                if (client.DefaultRequestHeaders.Accept.Count == 0)
                    client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
                if (client.DefaultRequestHeaders.UserAgent.Count == 0)
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("MusteriTakip1/1.0 (+maui)");

                var resp = await client.GetAsync(url);
                var status = (int)resp.StatusCode;
                var ok = resp.IsSuccessStatusCode;
                string snippet;
                try
                {
                    var txt = await resp.Content.ReadAsStringAsync();
                    snippet = txt.Length > 300 ? txt[..300] + "…" : txt;
                }
                catch (Exception readEx)
                {
                    snippet = "<response read error: " + readEx.GetType().Name + ">";
                }

                AddResult("PDOK Bağlantı (Ham GET)", ok, $"{status} | {snippet}");
            }
            catch (Exception ex)
            {
                AddResult("PDOK Bağlantı (Ham GET)", false, ex.GetType().Name + ": " + ex.Message);
                _logger.LogError(ex, "PDOK ham GET testinde hata");
            }
        }

        private static string BuildPdokTestUrl(string pc, string num, string add = "")
        {
            var fields = "weergavenaam,postcode,straatnaam,huisnummer,huisnummertoevoeging,woonplaatsnaam,plaatsnaam,gemeentenaam,provincienaam";
            var q = string.IsNullOrWhiteSpace(add)
                ? $"postcode:{pc} AND huisnummer:{num}"
                : $"postcode:{pc} AND huisnummer:{num} AND huisnummertoevoeging:{add}";
            var encodedQ = Uri.EscapeDataString(q);
            return $"https://api.pdok.nl/bzk/locatieserver/search/v3_1/free?q={encodedQ}&rows=5&fq=type:adres&fl={fields}";
        }

        private async void OnStartAnywayClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//DashboardPage");
        }

        private async void OnSkipClicked(object sender, EventArgs e)
        {
            await Shell.Current.GoToAsync("//DashboardPage");
        }
    }
}

