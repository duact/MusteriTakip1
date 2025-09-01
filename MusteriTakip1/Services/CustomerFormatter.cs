// Path: Services/CustomerFormatter.cs
using System;
using System.Text;
using MusteriTakip1.Models;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Müşteri bilgilerini ekranda gösterim için biçimlendiren yardımcı servis.
    /// Model: Models/Customer.cs ile birebir uyumludur.
    /// </summary>
    public static class CustomerFormatter
    {
        /// <summary>Ad Soyad + (Telefon) — telefon boşsa sadece ad soyad.</summary>
        public static string FormatHeader(Customer? customer)
        {
            if (customer is null) return string.Empty;

            var name = (customer.FullName ?? string.Empty).Trim();
            var phone = (customer.Phone ?? string.Empty).Trim();

            return string.IsNullOrWhiteSpace(phone) ? name : $"{name}  ({phone})";
        }

        /// <summary>
        /// Tek satır adres: Öncelik AddressLine; yoksa "StreetAndNo, Postcode City".
        /// Boş alanlar otomatik atlanır.
        /// </summary>
        public static string FormatAddressLine(Customer? customer)
        {
            if (customer is null) return string.Empty;

            if (!string.IsNullOrWhiteSpace(customer.AddressLine))
                return customer.AddressLine.Trim();

            var sb = new StringBuilder();

            if (!string.IsNullOrWhiteSpace(customer.StreetAndNo))
                sb.Append(customer.StreetAndNo.Trim());

            var tail = $"{customer.Postcode} {customer.City}".Trim();
            if (!string.IsNullOrWhiteSpace(tail))
            {
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(tail);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Çok satırlı adres:
        /// Satır1: StreetAndNo (veya AddressLine)
        /// Satır2: Postcode City
        /// Satır3: Municipality, Province  (boşlar atlanır)
        /// </summary>
        public static string FormatAddressMultiline(Customer? customer)
        {
            if (customer is null) return string.Empty;

            var line1 = !string.IsNullOrWhiteSpace(customer.AddressLine)
                        ? customer.AddressLine.Trim()
                        : (customer.StreetAndNo ?? string.Empty).Trim();

            var line2 = $"{customer.Postcode} {customer.City}".Trim();

            var hasMun = !string.IsNullOrWhiteSpace(customer.Municipality);
            var hasProv = !string.IsNullOrWhiteSpace(customer.Province);
            string line3 = hasMun && hasProv
                ? $"{customer.Municipality}, {customer.Province}"
                : hasMun ? customer.Municipality!
                : hasProv ? customer.Province!
                : string.Empty;

            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(line1)) sb.AppendLine(line1);
            if (!string.IsNullOrWhiteSpace(line2)) sb.AppendLine(line2);
            if (!string.IsNullOrWhiteSpace(line3)) sb.Append(line3);

            return sb.ToString().TrimEnd();
        }
    }
}
