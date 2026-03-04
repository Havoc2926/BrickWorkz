using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Models;

public class Order
{
    [Key]
    [MaxLength(100)]
    public string ExternalOrderId { get; set; } = string.Empty;

    [MaxLength(50)]
    public string Service { get; set; } = string.Empty;

    public DateTime OrderDate { get; set; }

    [MaxLength(255)]
    public string Customer { get; set; } = string.Empty;

    [Precision(10, 3)]
    public decimal Subtotal { get; set; }

    [Precision(10, 3)]
    public decimal GrandTotal { get; set; }

    [Precision(10, 3)]
    public decimal Payment { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = [];
}
