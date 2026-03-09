using System.Text.Json.Serialization;

namespace Design_proj.DTOs;

public record ItemsResponseDto(
    [property: JsonPropertyName("items")] IReadOnlyList<ItemDto> Items
);

public record ItemDto(
    [property: JsonPropertyName("item_id")] string ItemId,
    [property: JsonPropertyName("item_type_id")] string ItemTypeId,
    [property: JsonPropertyName("color_id")] int ColorId,
    [property: JsonPropertyName("item_name")] string ItemName,
    [property: JsonPropertyName("item_type_name")] string ItemTypeName,
    [property: JsonPropertyName("color_name")] string ColorName,
    [property: JsonPropertyName("condition")] string Condition,
    [property: JsonPropertyName("remarks")] string Remarks,
    [property: JsonPropertyName("lot_id")] string LotId,
    [property: JsonPropertyName("price")] decimal Price,
);
