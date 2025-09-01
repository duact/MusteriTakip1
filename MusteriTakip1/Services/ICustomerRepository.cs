// Path: MusteriTakip1/Services/ICustomerRepository.cs
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MusteriTakip1.Models;

namespace MusteriTakip1.Services
{
    public interface ICustomerRepository
    {
        Task InsertAsync(Customer customer);
        Task UpdateAsync(Customer customer);
        Task<Customer?> GetAsync(Guid id);
        Task<List<Customer>> GetAllAsync();
        Task<Customer?> FindByPhoneAsync(string phone);
    }
}
