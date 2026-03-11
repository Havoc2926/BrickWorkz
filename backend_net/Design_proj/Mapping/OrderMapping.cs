using Design_proj.DTOs;
using Design_proj.Models;

namespace Design_proj.Mapping;

public static class OrderMapping
{
    public static OrderItemDto ToDto(this OrderItem orderItem)
    {
        return new OrderItemDto(
            orderItem.ItemId,
            orderItem.Item.ItemName,
            orderItem.Item.ColorName,
            orderItem.Quantity,
            orderItem.Status,
            orderItem.Item.Price
        );
    }

    public static OrderDto ToDto(this Order order)
    {
        var items = order.OrderItems
            .Select(oi => oi.ToDto())
            .ToList();

        return new OrderDto(
            order.ExternalOrderId,
            order.Service,
            order.OrderDate,
            order.Customer,
            order.Subtotal,
            order.GrandTotal,
            order.Payment,
            order.Currency,
            order.Status.ToString(),
            order.Priority.ToString(),
            order.PickerId,
            order.Picker is null ? null : $"{order.Picker.FirstName} {order.Picker.LastName}".Trim(),
            items
        );
    }
}
