namespace DefaultNamespace;

public class ItemMapping
{
    public static ItemDto ToDto(this Item item)
    {
        return new ItemDto(
            item.ItemId,
            item.ItemTypeId,
            item.ColorId,
            item.ItemTypeName,
            item.ColorName,
            item.Condition,
            item.Remarks,
            item.LotId,
            item.Price
        );   
    }
}