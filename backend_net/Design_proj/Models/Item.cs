using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Models;

public class Item
{
    [Key]
    [MaxLength(100)]
    public string ItemId { get; set; } = string.Empty;

    [MaxLength(10)]
    public string ItemTypeId { get; set; } = string.Empty;

    public int ColorId { get; set; }

    public string ItemName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string ItemTypeName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string ColorName { get; set; } = string.Empty;

    [MaxLength(10)]
    public string Condition { get; set; } = string.Empty;

    public string? Remarks { get; set; }

    [MaxLength(100)]
    public string LotId { get; set; } = string.Empty;

    [Precision(10, 3)]
    public decimal Price { get; set; }
    
    public string? ItemDescription { get; set; }
    
    public int AvailableQuantity { get; set; } 
    
    public string? Warnings { get; set; }
    
    public string? iamgePath { get; set; }

    public ICollection<OrderItem> ItemOrders { get; set; } = [];
}
