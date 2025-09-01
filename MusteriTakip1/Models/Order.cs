using SQLite;

namespace MusteriTakip1.Models;

public class Order
{
    [PrimaryKey] public Guid Id { get; set; } = Guid.NewGuid();

    [Indexed] public Guid CustomerId { get; set; }

    // Ölçüler (cm)
    public double WidthCm { get; set; }
    public double HeightCm { get; set; }

    // Pile (pleat) oranı — örn: "1x", "1.5x", "2x"
    public string Pleat { get; set; } = "2x";

    // Montaj yapılacak mı?
    public bool IncludeInstallation { get; set; }

    // Randevu ve teslim
    public DateTime? AppointmentDate { get; set; }
    public DateTime? DeliveryDate { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Draft;

    // Notlar
    public string Notes { get; set; } = "";
}
