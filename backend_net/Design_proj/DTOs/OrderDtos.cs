using System.Text.Json.Serialization;

namespace Design_proj.DTOs;

public record OrdersResponseDto(
    [property: JsonPropertyName("orders")] IReadOnlyList<OrderDto> Orders
);

public record OrderDto(
    [property: JsonPropertyName("external_order_id")] string ExternalOrderId,
    [property: JsonPropertyName("service")] string Service,
    [property: JsonPropertyName("order_date")] DateTime OrderDate,
    [property: JsonPropertyName("customer")] string Customer,
    [property: JsonPropertyName("subtotal")] decimal Subtotal,
    [property: JsonPropertyName("grand_total")] decimal GrandTotal,
    [property: JsonPropertyName("payment")] decimal Payment,
    [property: JsonPropertyName("currency")] string Currency,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("priority")] string Priority,
    [property: JsonPropertyName("picker_id")] string? PickerId,
    [property: JsonPropertyName("picker_name")] string? PickerName,
    [property: JsonPropertyName("items")] IReadOnlyList<OrderItemDto> Items
);

public record PickersResponseDto(
    [property: JsonPropertyName("pickers")] IReadOnlyList<PickerDto> Pickers
);

public record PickerDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("name")] string Name
);

public record OrderItemDto(
    [property: JsonPropertyName("item_id")] string ItemId,
    [property: JsonPropertyName("item_name")] string ItemName,
    [property: JsonPropertyName("color_name")] string ColorName,
    [property: JsonPropertyName("quantity")] int Quantity,
    [property: JsonPropertyName("status")] string Status,
    [property: JsonPropertyName("price")] decimal Price
);
