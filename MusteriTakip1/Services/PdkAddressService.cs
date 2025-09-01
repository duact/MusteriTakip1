using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// PDOK Locatieserver (v3_1) üzerinden adres arama servisi.
    /// Typed HttpClient ile DI üzerinden kullanılır.
    /// </summary>
    public sealed class PdkAddressService : IPostcodeLookupService
    {
        private readonly HttpClient _http;
        private readonly ILogger<PdkAddressService> _logger;
        private static readonly Uri BaseUri = new("https://api.pdok.nl/bzk/locatieserver/search/v3_1/");

        private static readonly JsonSerializerOptions _jsonCaseInsensitive = new()
        {
            PropertyNameCaseInsensitive = true
        };

        public PdkAddressService(HttpClient http, ILogger<PdkAddressService> logger)
        {
            _http = http ?? throw new ArgumentNullException(nameof(http));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));

            // DI katmanında set edilse de, güvence için eksikse tamamla
            if (_http.DefaultRequestHeaders.Accept.Count == 0)
                _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
                _http.DefaultRequestHeaders.UserAgent.ParseAdd("MusteriTakip1/1.0 (+maui)");
        }

        public async Task<AddressLookupResult?> LookupAsync(
            string postcode,
            string houseNumber,
            CancellationToken cancellationToken = default)
        {
            var result = await ResolveInternalAsync(postcode, houseNumber, cancellationToken).ConfigureAwait(false);
            if (result is null) return null;

            return new AddressLookupResult
            {
                Postcode = NormalizePostcode(postcode),
                StreetAndNo = result.Value.StreetAndNo,
                City = result.Value.City,
                Municipality = result.Value.Municipality,
                Province = result.Value.Province,
                AddressLine = result.Value.AddressLine
            };
        }

        private async Task<(string StreetAndNo, string City, string Municipality, string Province, string AddressLine)?>
            ResolveInternalAsync(string postcode, string houseNumber, CancellationToken ct)
        {
            var pc = NormalizePostcode(postcode);
            var (num, add) = SplitHouseNumber(houseNumber);
            if (string.IsNullOrWhiteSpace(pc) || string.IsNullOrWhiteSpace(num))
                return null;

            var qPrimary = BuildPdokQuery(pc, num, add);
            var qFallbackNoAdd = BuildPdokQuery(pc, num, "");
            var qLoose = $"{pc} {num}{add}".Trim();

            _logger.LogInformation("PDOK queries: primary={Primary}, noAdd={NoAdd}, loose={Loose}", qPrimary, qFallbackNoAdd, qLoose);

            PdokDoc[]? docs = null;
            docs ??= await TryGetDocs(qPrimary, ct);
            docs ??= await TryGetDocs(qFallbackNoAdd, ct);
            docs ??= await TryGetDocs(qLoose, ct);

            var doc = ChooseBestDoc(docs, pc, num, add);
            if (doc is null)
            {
                _logger.LogWarning("PDOK: no matching address.");
                return null;
            }

            var straat = (doc.Straatnaam ?? string.Empty).Trim();
            var nr = (doc.Huisnummer ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(nr)) nr = num;

            var apiToe = (doc.Huisnummertoevoeging ?? string.Empty).Trim();
            var toeFinal = string.IsNullOrEmpty(apiToe) ? add : apiToe.ToUpperInvariant();

            var streetAndNo = (straat + " " + nr + (string.IsNullOrEmpty(toeFinal) ? "" : toeFinal)).Trim();
            streetAndNo = Regex.Replace(streetAndNo, @"\s+", " ");
            streetAndNo = Regex.Replace(streetAndNo, @"(\d+)\s+([A-Za-z0-9]+)$", "$1$2");

            if (string.IsNullOrWhiteSpace(streetAndNo) && !string.IsNullOrWhiteSpace(doc.Weergavenaam))
                streetAndNo = doc.Weergavenaam;

            var city = (doc.Woonplaatsnaam ?? doc.Plaatsnaam ?? string.Empty).Trim();
            var municipality = (doc.Gemeentenaam ?? string.Empty).Trim();
            var province = (doc.Provincienaam ?? string.Empty).Trim();
            var pcOut = NormalizePostcode(doc.Postcode ?? pc);

            var addressLine = $"{streetAndNo}, {pcOut} {city}".Trim().Trim(',', ' ');
            _logger.LogInformation("PDOK address: {AddressLine}", addressLine);

            return (streetAndNo, city, municipality, province, addressLine);
        }

        private static string NormalizePostcode(string postcode)
        {
            if (string.IsNullOrWhiteSpace(postcode)) return string.Empty;
            var s = Regex.Replace(postcode, @"\s+", "");
            var m = Regex.Match(s, @"^(?<d>\d{4})(?<l>[A-Za-z]{2})$");
            return m.Success
                ? m.Groups["d"].Value + m.Groups["l"].Value.ToUpperInvariant()
                : s.ToUpperInvariant();
        }

        private static (string Number, string Addition) SplitHouseNumber(string houseNumber)
        {
            var raw = (houseNumber ?? string.Empty).Trim();
            raw = Regex.Replace(raw, @"[\s\-_\/]+", "");
            var m = Regex.Match(raw, @"^(?<num>\d+)(?<add>[A-Za-z0-9]{0,4})?$");
            if (!m.Success) return (raw, string.Empty);
            var num = m.Groups["num"].Value;
            var add = m.Groups["add"].Success ? m.Groups["add"].Value.ToUpperInvariant() : string.Empty;
            return (num, add);
        }

        private static string BuildPdokQuery(string pc, string num, string add) =>
            string.IsNullOrWhiteSpace(add)
                ? $"postcode:{pc} AND huisnummer:{num}"
                : $"postcode:{pc} AND huisnummer:{num} AND huisnummertoevoeging:{add}";

        private static Uri BuildFreeUrl(string query, int rows = 10)
        {
            var encodedQ = Uri.EscapeDataString(query);
            const string fields =
                "weergavenaam,postcode,straatnaam,huisnummer,huisnummertoevoeging,woonplaatsnaam,plaatsnaam,gemeentenaam,provincienaam";
            var rel = $"free?q={encodedQ}&rows={rows}&fq=type:adres&fl={fields}";
            return new Uri(BaseUri, rel);
        }

        private async Task<PdokDoc[]?> TryGetDocs(string q, CancellationToken ct)
        {
            try
            {
                var url = BuildFreeUrl(q, rows: 10);
                _logger.LogInformation("PDOK GET: {Url}", url);

                using var resp = await _http.GetAsync(url, ct).ConfigureAwait(false);
                if (!resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
                    _logger.LogWarning("PDOK non-success: {Code} | {Body}", (int)resp.StatusCode, body);
                    return null;
                }

                var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);

                try
                {
                    var data = JsonSerializer.Deserialize<PdokResponse>(json, _jsonCaseInsensitive);
                    var typed = data?.Response?.Docs;
                    if (typed is { Length: > 0 }) return typed;
                }
                catch (Exception ex)
                {
                    _logger.LogDebug(ex, "Typed JSON parse failed, falling back to JsonDocument.");
                }

                try
                {
                    using var doc = JsonDocument.Parse(json);
                    if (!doc.RootElement.TryGetProperty("response", out var respEl)) return null;
                    if (!respEl.TryGetProperty("docs", out var docsEl) || docsEl.ValueKind != JsonValueKind.Array) return null;

                    static string? GetAnyString(JsonElement obj, string name)
                    {
                        if (!obj.TryGetProperty(name, out var v)) return null;
                        if (v.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return null;
                        return v.ToString();
                    }

                    var list = new List<PdokDoc>();
                    foreach (var e in docsEl.EnumerateArray())
                    {
                        list.Add(new PdokDoc
                        {
                            Weergavenaam = GetAnyString(e, "weergavenaam"),
                            Postcode = GetAnyString(e, "postcode"),
                            Straatnaam = GetAnyString(e, "straatnaam"),
                            Huisnummer = GetAnyString(e, "huisnummer"),
                            Huisnummertoevoeging = GetAnyString(e, "huisnummertoevoeging"),
                            Woonplaatsnaam = GetAnyString(e, "woonplaatsnaam"),
                            Plaatsnaam = GetAnyString(e, "plaatsnaam"),
                            Gemeentenaam = GetAnyString(e, "gemeentenaam"),
                            Provincienaam = GetAnyString(e, "provincienaam")
                        });
                    }

                    return list.Count > 0 ? list.ToArray() : null;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Fallback JSON parse failed.");
                    return null;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "PDOK request error.");
                return null;
            }
        }

        private static PdokDoc? ChooseBestDoc(PdokDoc[]? docs, string pc, string num, string add)
        {
            if (docs is null || docs.Length == 0) return null;

            // exact eşleşme
            for (int i = 0; i < docs.Length; i++)
            {
                var d = docs[i];
                if (string.Equals(d.Postcode, pc, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((d.Huisnummer ?? string.Empty).Trim(), num, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((d.Huisnummertoevoeging ?? string.Empty).Trim(), add, StringComparison.OrdinalIgnoreCase))
                {
                    return d;
                }
            }

            // ek varsa, weergavenaam ile dene
            if (!string.IsNullOrWhiteSpace(add))
            {
                var joined = (num + add).ToUpperInvariant();
                for (int i = 0; i < docs.Length; i++)
                {
                    var d = docs[i];
                    if (string.Equals(d.Postcode, pc, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals((d.Huisnummer ?? string.Empty).Trim(), num, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(d.Weergavenaam) &&
                        d.Weergavenaam!.Contains(joined, StringComparison.OrdinalIgnoreCase))
                    {
                        return d;
                    }
                }
            }

            // yarı eşleşme (postakodu + numara)
            for (int i = 0; i < docs.Length; i++)
            {
                var d = docs[i];
                if (string.Equals(d.Postcode, pc, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals((d.Huisnummer ?? string.Empty).Trim(), num, StringComparison.OrdinalIgnoreCase))
                {
                    return d;
                }
            }

            // fallback: ilk kayıt
            return docs[0];
        }

        private sealed class PdokResponse { public PdokInner? Response { get; set; } }
        private sealed class PdokInner { public PdokDoc[]? Docs { get; set; } }

        private sealed class PdokDoc
        {
            public string? Weergavenaam { get; set; }
            public string? Postcode { get; set; }
            public string? Straatnaam { get; set; }
            public string? Huisnummer { get; set; }
            public string? Huisnummertoevoeging { get; set; }
            public string? Woonplaatsnaam { get; set; }
            public string? Plaatsnaam { get; set; }
            public string? Gemeentenaam { get; set; }
            public string? Provincienaam { get; set; }
        }
    }
}
