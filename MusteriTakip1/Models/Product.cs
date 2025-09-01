// Path: MusteriTakip1/Models/Product.cs
using SQLite;

namespace MusteriTakip1.Models;

public class Product
{
    [PrimaryKey] public string Code { get; set; } = Guid.NewGuid().ToString("N");
    [Indexed] public string Name { get; set; } = string.Empty;
    public int StockQty { get; set; }
    public decimal UnitPrice { get; set; }
}
