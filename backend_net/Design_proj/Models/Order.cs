using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Models;

public enum OrderStatus
{
    Picked,
    InProgress,
    Canceled,
    Assigned,
    Delivering,
    Delivered
}

public enum OrderPriority
{
    High,
    Medium,
    Low
}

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

    public OrderStatus Status { get; set; } = OrderStatus.Picked;

    public OrderPriority Priority { get; set; } = OrderPriority.Medium;

    [MaxLength(100)]
    public string? PickerId { get; set; }

    public User? Picker { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<OrderItem> OrderItems { get; set; } = [];
}
