// Path: MusteriTakip1/Services/OrderRepository.cs
using MusteriTakip1.Models;

namespace MusteriTakip1.Services;

/// <summary>
/// DEBUG build’lerinde kullanılabilen basit in-memory Order repository.
/// Release build’lerinde Sqlite implementasyonu devreye girer.
/// </summary>
#if DEBUG
public class OrderRepository : IOrderRepository
{
    private readonly List<Order> _orders = new();

    public Task<List<Order>> GetOrdersAsync() =>
        Task.FromResult(new List<Order>(_orders));

    public Task<Order?> GetOrderAsync(Guid id) =>
        Task.FromResult(_orders.FirstOrDefault(o => o.Id == id));

    public Task SaveOrderAsync(Order order)
    {
        var idx = _orders.FindIndex(o => o.Id == order.Id);
        if (idx >= 0)
            _orders[idx] = order;
        else
            _orders.Add(order);

        return Task.CompletedTask;
    }
}
#endif
