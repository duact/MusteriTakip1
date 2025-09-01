// Path: MusteriTakip1/Services/IOrderRepository.cs
using MusteriTakip1.Models;

namespace MusteriTakip1.Services;

public interface IOrderRepository
{
    Task<List<Order>> GetOrdersAsync();
    Task<Order?> GetOrderAsync(Guid id);
    Task SaveOrderAsync(Order order);
}
