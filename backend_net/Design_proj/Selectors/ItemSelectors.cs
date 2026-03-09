using Design_proj.Data;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Selectors;

public class ItemSelectors(AppDbContext dbContext)
{
    public async Task<List<Item>> ListItemsAsync(int limit, CancellationToken cancellationToken)
    {
        return await dbContext.Items
            .AsNoTracking()
            .OrderBy(i => i.ItemName)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    public async Task<Item?> GetItemByItemIdAsync(string itemId, CancellationToken cancellationToken)
    {
        return await dbContext.Items
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.ItemId == itemId, cancellationToken);
    }
}
