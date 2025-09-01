// Path: MusteriTakip1/Services/StockRepositorySqlite.cs
using MusteriTakip1.Models;
using MusteriTakip1.Storage;
using SQLite;

namespace MusteriTakip1.Services;

/// <summary>
/// sqlite-net-pcl ile Product tablosu için kalıcı SQLite repository
/// </summary>
public class StockRepositorySqlite : IStockRepository
{
    private readonly SQLiteAsyncConnection _db;

    public StockRepositorySqlite(DatabaseService database)
    {
        _db = database.Connection;
        _ = _db.CreateTableAsync<Product>();
    }

    public Task<List<Product>> GetProductsAsync() =>
        _db.Table<Product>()
           .OrderBy(p => p.Name)
           .ToListAsync();

    public async Task SaveProductAsync(Product product)
    {
        if (string.IsNullOrWhiteSpace(product.Code))
            throw new InvalidOperationException("Ürün kodu boş olamaz.");

        var exists = await _db.Table<Product>()
                              .Where(p => p.Code == product.Code)
                              .FirstOrDefaultAsync();

        if (exists is null)
        {
            // PK = Code, ayrıca Id alanı yok; doğrudan ekle
            await _db.InsertAsync(product);
        }
        else
        {
            // Var olan kaydı güncelle
            await _db.UpdateAsync(product);
        }
    }
}
