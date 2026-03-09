using Design_proj.DTOs;
using Design_proj.Models;

namespace Design_proj.Mapping;

public static class OrderMapping
{
    public static OrderDto ToDto(this Order order)
    {
        var items = order.OrderItems
            .Select(oi => new OrderItemDto(
                oi.ItemId,
                oi.Item.ItemName,
                oi.Quantity,
                oi.Status,
                oi.Item.Price
            ))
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
            items
        );
    }

    public static ItemDto ToDto(this Item item)
    {
        return new ItemDto(
            item.ItemId,
            item.ItemName,
            item.Price
        );
    }

}
