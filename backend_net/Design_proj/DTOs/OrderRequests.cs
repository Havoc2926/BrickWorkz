using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Design_proj.DTOs;

public class CreateItemRequest
{
    [Required]
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("item_type_id")]
    public string ItemTypeId { get; set; } = string.Empty;

    [JsonPropertyName("color_id")]
    public int ColorId { get; set; }

    [Required]
    [JsonPropertyName("item_name")]
    public string ItemName { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("item_type_name")]
    public string ItemTypeName { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("color_name")]
    public string ColorName { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("condition")]
    public string Condition { get; set; } = string.Empty;

    [JsonPropertyName("remarks")]
    public string? Remarks { get; set; }

    [Required]
    [JsonPropertyName("lot_id")]
    public string LotId { get; set; } = string.Empty;

    [JsonPropertyName("price")]
    public decimal Price { get; set; }
}

public class CreateOrderRequest
{
    [Required]
    [JsonPropertyName("external_order_id")]
    public string ExternalOrderId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("service")]
    public string Service { get; set; } = string.Empty;

    [JsonPropertyName("order_date")]
    public DateTime OrderDate { get; set; }

    [Required]
    [JsonPropertyName("customer")]
    public string Customer { get; set; } = string.Empty;

    [JsonPropertyName("subtotal")]
    public decimal Subtotal { get; set; }

    [JsonPropertyName("grand_total")]
    public decimal GrandTotal { get; set; }

    [JsonPropertyName("payment")]
    public decimal Payment { get; set; }

    [Required]
    [JsonPropertyName("currency")]
    public string Currency { get; set; } = string.Empty;
    
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("priority")]
    public string? Priority { get; set; }
    
    [JsonPropertyName("picker_id")]
    public string? PickerId { get; set; }

    [Required]
    [JsonPropertyName("line_items")]
    public List<CreateOrderLineItemRequest> LineItems { get; set; } = [];
}

public class UpdateOrderMetadataRequest
{
    [JsonPropertyName("status")]
    public string? Status { get; set; }
    
    [JsonPropertyName("priority")]
    public string? Priority { get; set; }
    
    [JsonPropertyName("picker_id")]
    public string? PickerId { get; set; }
}

public class CreateOrderLineItemRequest
{
    [Required]
    [JsonPropertyName("item_id")]
    public string ItemId { get; set; } = string.Empty;

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [Required]
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

public class UpdateOrderItemRequest
{
    [Required]
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}
