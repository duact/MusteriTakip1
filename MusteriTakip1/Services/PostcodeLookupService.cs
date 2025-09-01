// Path: MusteriTakip1/Services/PostcodeLookupService.cs
using System;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Kullanıcı girişini normalize eder ve IPostcodeLookupService sağlayıcısına delege eder.
    /// Yalnızca DI ile kullanılmalıdır.
    /// </summary>
    public sealed class PostcodeLookupService
    {
        private readonly IPostcodeLookupService _provider;

        // Yalnız DI ile kullanım (önerilen ve zorunlu)
        public PostcodeLookupService(IPostcodeLookupService provider)
        {
            _provider = provider ?? throw new ArgumentNullException(nameof(provider));
        }

        /// <summary>
        /// Posta kodu (örn: 1234AB) ve kapı numarası (örn: 12A) ile adres arar.
        /// Girişler normalize edilir; geçersizse null döner.
        /// </summary>
        public async Task<AddressLookupResult?> LookupAsync(
            string postcodeInput,
            string houseNumberInput,
            CancellationToken cancellationToken = default)
        {
            var pc = NormalizeNlPostcode(postcodeInput);
            var hn = NormalizeHouseNumber(houseNumberInput);
            if (string.IsNullOrWhiteSpace(pc) || string.IsNullOrWhiteSpace(hn))
                return null;

            try
            {
                return await _provider.LookupAsync(pc, hn, cancellationToken).ConfigureAwait(false);
            }
            catch
            {
                // Sağlayıcı hatalarını UI'a sızdırmayalım; üst katman kullanıcıya nazik mesaj versin.
                return null;
            }
        }

        /// <summary>
        /// NL Postcode: 4 rakam + 2 harf, boşluksuz/uppercase (örn: "1234AB").
        /// Uyumlu değilse boş string döner.
        /// </summary>
        public static string NormalizeNlPostcode(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            var s = Regex.Replace(input, @"\s+", "").ToUpperInvariant();
            var m = Regex.Match(s, @"^(\d{4})([A-Z]{2})$");
            return m.Success ? m.Groups[1].Value + m.Groups[2].Value : string.Empty;
        }

        /// <summary>
        /// Kapı no/harf: boşlukları temizle, uppercase ("12 a" -> "12A").
        /// </summary>
        public static string NormalizeHouseNumber(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return string.Empty;
            return Regex.Replace(input.Trim(), @"\s+", "").ToUpperInvariant();
        }
    }
}
