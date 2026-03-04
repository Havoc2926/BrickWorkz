using Design_proj.Data;
using Design_proj.DTOs;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Services;

public class OrderService(AppDbContext dbContext)
{
    public async Task<Order> CreateOrderWithItemsAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        await using var tx = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var order = new Order
        {
            ExternalOrderId = request.ExternalOrderId,
            Service = request.Service,
            OrderDate = request.OrderDate,
            Customer = request.Customer,
            Subtotal = request.Subtotal,
            GrandTotal = request.GrandTotal,
            Payment = request.Payment,
            Currency = request.Currency
        };

        dbContext.Orders.Add(order);

        var lineItemIds = request.LineItems.Select(li => li.ItemId).Distinct().ToList();
        var itemsById = await dbContext.Items
            .Where(i => lineItemIds.Contains(i.ItemId))
            .ToDictionaryAsync(i => i.ItemId, cancellationToken);

        var missingItemId = lineItemIds.FirstOrDefault(id => !itemsById.ContainsKey(id));
        if (missingItemId is not null)
        {
            throw new InvalidOperationException($"Item not found: {missingItemId}");
        }

        var orderItems = request.LineItems.Select(line => new OrderItem
        {
            ExternalOrderId = request.ExternalOrderId,
            ItemId = line.ItemId,
            Quantity = line.Quantity,
            Status = line.Status
        });

        dbContext.OrderItems.AddRange(orderItems);
        await dbContext.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return order;
    }
}
