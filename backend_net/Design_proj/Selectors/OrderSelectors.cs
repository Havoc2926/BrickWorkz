using Design_proj.Data;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Selectors;

public class OrderSelectors(AppDbContext dbContext)
{
    public async Task<Order?> GetOrderByExternalIdAsync(string externalOrderId, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Picker)
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Item)
            .FirstOrDefaultAsync(o => o.ExternalOrderId == externalOrderId, cancellationToken);
    }

    public async Task<List<Order>> ListOrdersAsync(int limit, CancellationToken cancellationToken)
    {
        return await dbContext.Orders
            .AsNoTracking()
            .Include(o => o.Picker)
            .Include(o => o.OrderItems)
            .ThenInclude(oi => oi.Item)
            .OrderByDescending(o => o.OrderDate)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }
}
