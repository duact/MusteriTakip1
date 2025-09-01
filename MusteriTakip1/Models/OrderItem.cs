using SQLite;

namespace MusteriTakip1.Models;

[Table("OrderItems")]
public class OrderItem
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Indexed]
    public Guid OrderId { get; set; }

    // Perde ürün bilgileri
    public string ProductCode { get; set; } = "";
    public string ProductName { get; set; } = "";

    // Ölçüler
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    // İleri aşamada: genişlik, yükseklik, pile, montaj gibi alanları buraya ekleyeceğiz
}
