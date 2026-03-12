using Design_proj.Data;
using Design_proj.DTOs;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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
            Currency = request.Currency,
            Priority = ParseOrderPriority(request.Priority, OrderPriority.Medium)
        };
        
        var normalizedPickerId = NormalizePickerId(request.PickerId);
        if (normalizedPickerId is not null)
        {
            await EnsurePickerExistsAsync(normalizedPickerId, cancellationToken);
            order.PickerId = normalizedPickerId;
            order.Status = OrderStatus.Assigned;
        }
        else if (request.Service.Equals("offline", StringComparison.OrdinalIgnoreCase))
        {
            order.Status = OrderStatus.InProgress;
        }
        else
        {
            order.Status = ParseOrderStatus(request.Status, OrderStatus.Picked);
        }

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
    
    public async Task<Order> UpdateOrderMetadataAsync(
        string externalOrderId,
        UpdateOrderMetadataRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var order = await dbContext.Orders
            .FirstOrDefaultAsync(o => o.ExternalOrderId == externalOrderId, cancellationToken);

        if (order is null)
        {
            throw new KeyNotFoundException("Order not found");
        }

        var role = user.FindFirstValue(ClaimTypes.Role);
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdminOrExpediter = role is nameof(UserRole.Admin) or nameof(UserRole.Expediter);
        var isPicker = role == nameof(UserRole.Picker);

        if (!isAdminOrExpediter && !isPicker)
        {
            throw new UnauthorizedAccessException("You are not allowed to update orders.");
        }

        var hasStatus = !string.IsNullOrWhiteSpace(request.Status);
        var hasPriority = !string.IsNullOrWhiteSpace(request.Priority);
        var hasPickerField = request.PickerId is not null;

        if (!hasStatus && !hasPriority && !hasPickerField)
        {
            throw new InvalidOperationException("No updates provided.");
        }

        if (isPicker)
        {
            if (hasPriority)
            {
                throw new UnauthorizedAccessException("Pickers cannot update order priority.");
            }

            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("Pickers can only assign themselves.");
            }

            if (hasPickerField)
            {
                var requestedPickerId = NormalizePickerId(request.PickerId);
                if (requestedPickerId != userId)
                {
                    throw new UnauthorizedAccessException("You can only assign yourself.");
                }

                if (!string.IsNullOrWhiteSpace(order.PickerId) && order.PickerId != userId)
                {
                    throw new UnauthorizedAccessException("Order is already assigned.");
                }

                if (string.IsNullOrWhiteSpace(order.PickerId))
                {
                    order.PickerId = userId;
                    order.Status = OrderStatus.Assigned;
                }
            }

            if (hasStatus)
            {
                if (order.PickerId != userId)
                {
                    throw new UnauthorizedAccessException("You can only update status for orders assigned to you.");
                }

                order.Status = ParseOrderStatus(request.Status, order.Status);
            }

            await dbContext.SaveChangesAsync(cancellationToken);
            return order;
        }

        if (hasStatus)
        {
            order.Status = ParseOrderStatus(request.Status, order.Status);
        }

        if (hasPriority)
        {
            order.Priority = ParseOrderPriority(request.Priority, order.Priority);
        }

        if (hasPickerField)
        {
            var requestedPickerId = NormalizePickerId(request.PickerId);

            if (requestedPickerId is null)
            {
                order.PickerId = null;
            }
            else
            {
                await EnsurePickerExistsAsync(requestedPickerId, cancellationToken);
                order.PickerId = requestedPickerId;
                order.Status = OrderStatus.Assigned;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }
    
    public async Task<IReadOnlyList<PickerDto>> ListPickersAsync(CancellationToken cancellationToken)
    {
        return await dbContext.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Picker)
            .OrderBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            .Select(u => new PickerDto(
                u.Id,
                $"{u.FirstName} {u.LastName}".Trim()
            ))
            .ToListAsync(cancellationToken);
    }

    private async Task EnsurePickerExistsAsync(string pickerId, CancellationToken cancellationToken)
    {
        var picker = await dbContext.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == pickerId, cancellationToken);

        if (picker is null)
        {
            throw new InvalidOperationException("Picker user not found.");
        }

        if (picker.Role != UserRole.Picker)
        {
            throw new InvalidOperationException("Assigned user must have picker role.");
        }
    }

    private static string? NormalizePickerId(string? pickerId)
    {
        if (string.IsNullOrWhiteSpace(pickerId))
        {
            return null;
        }

        return pickerId.Trim();
    }

    private static OrderStatus ParseOrderStatus(string? value, OrderStatus defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        if (Enum.TryParse<OrderStatus>(value, true, out var parsed))
        {
            return parsed;
        }

        throw new InvalidOperationException("Invalid order status.");
    }
    
    private static OrderPriority ParseOrderPriority(string? value, OrderPriority defaultValue)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaultValue;
        }

        if (Enum.TryParse<OrderPriority>(value, true, out var parsed))
        {
            return parsed;
        }

        throw new InvalidOperationException("Invalid order priority.");
    }

    public async Task<OrderItem> UpdateOrderItemStatusAsync(
        string externalOrderId,
        string itemId,
        UpdateOrderItemRequest request,
        ClaimsPrincipal user,
        CancellationToken cancellationToken)
    {
        var orderItem = await dbContext.OrderItems
            .Include(oi => oi.Order)
            .Include(oi => oi.Item)
            .FirstOrDefaultAsync(
                oi => oi.ExternalOrderId == externalOrderId && oi.ItemId == itemId,
                cancellationToken);

        if (orderItem is null)
        {
            throw new KeyNotFoundException("Item not found");
        }

        var role = user.FindFirstValue(ClaimTypes.Role);
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var isAdminOrExpediter = role is nameof(UserRole.Admin) or nameof(UserRole.Expediter);
        var isPicker = role == nameof(UserRole.Picker);

        if (!isAdminOrExpediter && !isPicker)
        {
            throw new UnauthorizedAccessException("You are not allowed to update items.");
        }

        if (string.IsNullOrWhiteSpace(request.Status))
        {
            throw new InvalidOperationException("No status provided.");
        }

        if (isPicker)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                throw new UnauthorizedAccessException("Pickers can only update items assigned to them.");
            }

            if (orderItem.Order.PickerId != userId)
            {
                throw new UnauthorizedAccessException("You can only update status for items assigned to you.");
            }
        }

        orderItem.Status = request.Status.Trim();

        var orderItems = await dbContext.OrderItems
            .Where(oi => oi.ExternalOrderId == externalOrderId)
            .ToListAsync(cancellationToken);

        var allPicked = orderItems.Count > 0 && orderItems.All(oi =>
            oi.Status.Equals(nameof(OrderStatus.Picked), StringComparison.OrdinalIgnoreCase));

        if (allPicked)
        {
            orderItem.Order.Status = OrderStatus.Picked;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return orderItem;
    }
}
