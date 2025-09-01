// Path: MusteriTakip1/Services/CustomerRepositorySqlite.cs
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using MusteriTakip1.Models;
using SQLite;
using Microsoft.Maui.Storage;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// sqlite-net-pcl ile Customer tablosu için kalıcı SQLite repository
    /// </summary>
    public class CustomerRepositorySqlite : ICustomerRepository
    {
        private readonly SQLiteAsyncConnection _db;

        public CustomerRepositorySqlite()
        {
            var path = Path.Combine(FileSystem.AppDataDirectory, "musteri_takip.db3");
            _db = new SQLiteAsyncConnection(path);
            _ = _db.CreateTableAsync<Customer>();
        }

        public async Task InsertAsync(Customer customer)
        {
            Normalize(customer);
            if (customer.Id == Guid.Empty)
                customer.Id = Guid.NewGuid();

            await _db.InsertAsync(customer);
        }

        public async Task UpdateAsync(Customer customer)
        {
            Normalize(customer);
            if (customer.Id == Guid.Empty)
                throw new InvalidOperationException("Customer.Id boş olamaz.");

            await _db.UpdateAsync(customer);
        }

        public async Task<Customer?> GetAsync(Guid id)
        {
            var res = await _db.Table<Customer>()
                               .Where(x => x.Id == id)
                               .FirstOrDefaultAsync();
            return res; // sqlite-net null döndürebilir
        }

        public async Task<List<Customer>> GetAllAsync()
        {
            var list = await _db.Table<Customer>()
                                .OrderByDescending(x => x.CreatedAt)
                                .ToListAsync();
            return list;
        }

        public async Task<Customer?> FindByPhoneAsync(string phone)
        {
            phone = (phone ?? string.Empty).Trim();
            var res = await _db.Table<Customer>()
                               .Where(x => x.Phone == phone)
                               .FirstOrDefaultAsync();
            return res;
        }

        private static void Normalize(Customer c)
        {
            // Ad ilk harf büyük, soyad tamamı büyük
            c.FirstName = ToTitle(c.FirstName);
            c.LastName = (c.LastName ?? string.Empty).Trim().ToUpperInvariant();

            // Posta kodu "1234 AB" normalize
            c.Postcode = NormalizePostcode(c.Postcode);

            // Telefon (sadece trim)
            c.Phone = (c.Phone ?? string.Empty).Trim();
        }

        private static string ToTitle(string? s) =>
            System.Globalization.CultureInfo.CurrentCulture.TextInfo
                .ToTitleCase((s ?? string.Empty).Trim().ToLower());

        private static string NormalizePostcode(string? s)
        {
            s = (s ?? string.Empty).ToUpperInvariant().Replace(" ", "");
            if (s.Length == 6)
                return s[..4] + " " + s[4..];
            return s;
        }
    }
}
