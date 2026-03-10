using Design_proj.DTOs;
using Design_proj.Models;

namespace Design_proj.Mapping;

public static class ItemMapping
{
    public static ItemDto ToDto(this Item item)
    {
        return new ItemDto(
            item.ItemId,
            item.ItemTypeId,
            item.ColorId,
            item.ItemName,
            item.ItemTypeName,
            item.ColorName,
            item.Condition,
            item.Remarks ?? string.Empty,
            item.LotId,
            item.Price
        );
    }
}
