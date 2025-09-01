using System.Threading;
using System.Threading.Tasks;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// NL posta kodu + kapı numarasına göre adres arama sözleşmesi.
    /// Implementasyon: PdkAddressService (veya adapter).
    /// </summary>
    public interface IPostcodeLookupService
    {
        /// <param name="postcode">1234AB (boşluksuz, uppercase)</param>
        /// <param name="houseNumber">12A (harf dahil)</param>
        Task<AddressLookupResult?> LookupAsync(
            string postcode,
            string houseNumber,
            CancellationToken cancellationToken = default);
    }

    /// <summary>
    /// Adres sorgusunun uygulama-genel DTO sonucu.
    /// </summary>
    public sealed class AddressLookupResult
    {
        public string Postcode { get; init; } = string.Empty;       // 1234AB
        public string StreetAndNo { get; init; } = string.Empty;    // Örn: "Bakerstraat 12A"
        public string City { get; init; } = string.Empty;           // Örn: "Amsterdam"
        public string Municipality { get; init; } = string.Empty;   // Örn: "Amsterdam"
        public string Province { get; init; } = string.Empty;       // Örn: "Noord-Holland"
        public string AddressLine { get; init; } = string.Empty;    // "Bakerstraat 12A, 1234AB Amsterdam"
    }
}
