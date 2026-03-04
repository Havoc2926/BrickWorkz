using Design_proj.Data;
using Design_proj.DTOs;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Services;

public class ItemService(AppDbContext dbContext)
{
    public async Task<Item> CreateItemAsync(CreateItemRequest request, CancellationToken cancellationToken)
    {
        var item = new Item
        {
            ItemId = request.ItemId,
            ItemTypeId = request.ItemTypeId,
            ColorId = request.ColorId,
            ItemName = request.ItemName,
            ItemTypeName = request.ItemTypeName,
            ColorName = request.ColorName,
            Condition = request.Condition,
            Remarks = request.Remarks,
            LotId = request.LotId,
            Price = request.Price
        };

        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);
        return item;
    }

    public static bool IsUniqueViolation(DbUpdateException ex)
    {
        return ex.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true;
    }
}
