using System.Text.Json.Serialization;


namespace Design_proj.DTOs;

public record ItemsResponseDto(
    [property: JsonPropertyName("items")] IReadOnlyList<ItemDto> Items
);
public record ItemDto(
    [property: JsonPropertyName("item_id")] string ItemId,
    [property: JsonPropertyName("item_name")] string ItemName,
    [property: JsonPropertyName("price")] decimal Price
    );
