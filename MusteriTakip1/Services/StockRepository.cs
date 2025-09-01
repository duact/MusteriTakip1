// Path: MusteriTakip1/Services/StockRepository.cs
using MusteriTakip1.Models;

namespace MusteriTakip1.Services;

/// <summary>
/// DEBUG build’lerinde kullanılabilen basit in-memory stok repository.
/// Release build’lerinde Sqlite implementasyonu devreye girer.
/// </summary>
#if DEBUG
public class StockRepository : IStockRepository
{
    private readonly List<Product> _products = new();

    public Task<List<Product>> GetProductsAsync() =>
        Task.FromResult(new List<Product>(_products));

    public Task SaveProductAsync(Product product)
    {
        var idx = _products.FindIndex(p => p.Code == product.Code);
        if (idx >= 0)
            _products[idx] = product;
        else
            _products.Add(product);

        return Task.CompletedTask;
    }
}
#endif
