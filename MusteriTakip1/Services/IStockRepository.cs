// Path: MusteriTakip1/Services/IStockRepository.cs
using MusteriTakip1.Models;

namespace MusteriTakip1.Services;

public interface IStockRepository
{
    Task<List<Product>> GetProductsAsync();
    Task SaveProductAsync(Product product);
}
