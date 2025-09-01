using System;
using System.Globalization;
using SQLite;

namespace MusteriTakip1.Models
{
    public class Customer
    {
        [PrimaryKey]
        public Guid Id { get; set; } = Guid.NewGuid();

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        [Ignore]
        public string FullName
        {
            get => $"{FirstName} {LastName}".Trim();
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    FirstName = string.Empty;
                    LastName = string.Empty;
                    return;
                }

                var parts = value.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 1)
                {
                    FirstName = Capitalize(parts[0]);
                    LastName = string.Empty;
                }
                else
                {
                    LastName = parts[^1].ToUpperInvariant();
                    FirstName = Capitalize(string.Join(' ', parts[..^1]));
                }
            }
        }

        public string Phone { get; set; } = string.Empty;

        public string Postcode { get; set; } = string.Empty;
        public string HouseNo { get; set; } = string.Empty;
        public string StreetAndNo { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Municipality { get; set; } = string.Empty;
        public string Province { get; set; } = string.Empty;
        public string AddressLine { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.Now;

        private static string Capitalize(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return string.Empty;
            var ti = CultureInfo.CurrentCulture.TextInfo;
            return ti.ToTitleCase(s.Trim().ToLower());
        }
    }
}
