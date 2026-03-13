using System.ComponentModel.DataAnnotations;

namespace Design_proj.Models;

public class OrderItem
{
    [MaxLength(100)]
    public string ExternalOrderId { get; set; } = string.Empty;

    [MaxLength(100)]
    public string ItemId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    [MaxLength(10)] //edittt
    public string Status { get; set; } = string.Empty;

    public Order Order { get; set; } = null!;
    public Item Item { get; set; } = null!;
}
