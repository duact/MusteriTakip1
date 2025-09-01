using System;
using System.Collections.Generic;

namespace MusteriTakip1.Models
{
    public sealed class OrderSnapshot
    {
        public string? OrderNo { get; set; }
        public string Stage { get; set; } = "Ölçü Alınacak";

        // Tarihler
        public DateTime? MeasurementDate { get; set; }   // Ölçü
        public DateTime? InstallationDate { get; set; }  // Montaj  (YENİ)
        public DateTime? DeliveryDate { get; set; }      // Teslim  (YENİ)

        public string? CustomerName { get; set; }
        public string? CustomerPhone { get; set; }
        public string? CustomerAddress { get; set; }

        public DateTime CreatedAt { get; set; }

        public double Subtotal { get; set; }
        public double Vat { get; set; }
        public double GrandTotal { get; set; }

        public double Prepayment { get; set; }
        public DateTime? PrepaymentDate { get; set; }

        public string? InstallationChoice { get; set; } // "Ray ve montaj", "Sadece ray", "Ray ve montaj yok"
        public double InstallationAmount { get; set; }

        public int? WorkshopFormNo { get; set; }

        public List<OrderLineSnapshot>? Lines { get; set; }
    }

    public sealed class OrderLineSnapshot
    {
        public string Room { get; set; } = "-";
        public string Window { get; set; } = "-";
        public string Product { get; set; } = "-";
        public string ProductName { get; set; } = "";
        public string Color { get; set; } = "";
        public string? Pile { get; set; } = "-";
        public string? Appearance { get; set; } = "-";
        public double WidthCm { get; set; }
        public double HeightCm { get; set; }
        public double Quantity { get; set; }
        public double UnitPrice { get; set; }
        public double Amount { get; set; }
    }
}
