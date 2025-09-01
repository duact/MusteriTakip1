// Path: MusteriTakip1/Services/OrderRepositorySqlite.cs
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MusteriTakip1.Models;
using MusteriTakip1.Storage;
using SQLite;

namespace MusteriTakip1.Services;

/// <summary>
/// sqlite-net-pcl ile Order tablosu için kalıcı SQLite repository
/// </summary>
public class OrderRepositorySqlite : IOrderRepository
{
    private readonly SQLiteAsyncConnection _db;

    public OrderRepositorySqlite(DatabaseService database)
    {
        _db = database.Connection;
        _ = _db.CreateTableAsync<Order>();
    }

    public async Task<List<Order>> GetOrdersAsync()
    {
        var list = await _db.Table<Order>()
                            .OrderByDescending(o => o.AppointmentDate)
                            .ToListAsync();
        return list;
    }

    public async Task<Order?> GetOrderAsync(Guid id)
    {
        var res = await _db.Table<Order>()
                           .Where(o => o.Id == id)
                           .FirstOrDefaultAsync();
        return res; // sqlite-net null döndürebilir
    }

    public async Task SaveOrderAsync(Order order)
    {
        if (order.Id == Guid.Empty)
            order.Id = Guid.NewGuid();

        var exists = await GetOrderAsync(order.Id);
        if (exists is null)
            await _db.InsertAsync(order);
        else
            await _db.UpdateAsync(order);
    }
}
