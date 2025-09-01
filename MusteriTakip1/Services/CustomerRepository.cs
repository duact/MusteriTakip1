// Path: MusteriTakip1/Services/CustomerRepository.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MusteriTakip1.Models;

namespace MusteriTakip1.Services
{
    /// <summary>
    /// Bu sınıf sadece DEBUG build’lerinde kullanılabilen 
    /// basit in-memory repository’dir. 
    /// Release build’lerinde Sqlite implementasyonu devreye girer.
    /// </summary>
#if DEBUG
    public class CustomerRepository : ICustomerRepository
    {
        private readonly List<Customer> _items = new();

        public Task InsertAsync(Customer customer)
        {
            if (customer.Id == Guid.Empty)
                customer.Id = Guid.NewGuid();

            Normalize(customer);
            _items.Add(customer);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Customer customer)
        {
            Normalize(customer);
            var ix = _items.FindIndex(x => x.Id == customer.Id);
            if (ix >= 0) _items[ix] = customer;
            return Task.CompletedTask;
        }

        public Task<Customer?> GetAsync(Guid id)
            => Task.FromResult(_items.Find(x => x.Id == id));

        public Task<List<Customer>> GetAllAsync()
            => Task.FromResult(new List<Customer>(_items));

        public Task<Customer?> FindByPhoneAsync(string phone)
            => Task.FromResult(_items.Find(x => x.Phone == (phone ?? string.Empty).Trim()));

        private static void Normalize(Customer c)
        {
            c.FirstName = System.Globalization.CultureInfo.CurrentCulture.TextInfo
                               .ToTitleCase((c.FirstName ?? string.Empty).Trim().ToLower());
            c.LastName = (c.LastName ?? string.Empty).Trim().ToUpperInvariant();
        }
    }
#endif
}
