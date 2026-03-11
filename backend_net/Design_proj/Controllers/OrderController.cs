using Design_proj.DTOs;
using Design_proj.Mapping;
using Design_proj.Selectors;
using Design_proj.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrderController(
    OrderSelectors orderSelectors,
    OrderService orderService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<OrdersResponseDto>> OrdersList([FromQuery] int limit = 100, CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
        {
            return BadRequest(new { error = "limit must be greater than 0" });
        }

        var orders = await orderSelectors.ListOrdersAsync(limit, cancellationToken);
        var dtos = orders.Select(o => o.ToDto()).ToList();
        return Ok(new OrdersResponseDto(dtos));
    }

    [HttpGet("{externalOrderId}")]
    public async Task<ActionResult<OrderDto>> OrderDetail(string externalOrderId, CancellationToken cancellationToken)
    {
        var order = await orderSelectors.GetOrderByExternalIdAsync(externalOrderId, cancellationToken);
        if (order is null)
        {
            return NotFound(new { error = "Order not found" });
        }

        return Ok(order.ToDto());
    }

    [HttpPost]
    public async Task<ActionResult<object>> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var order = await orderService.CreateOrderWithItemsAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { external_order_id = order.ExternalOrderId });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (DbUpdateException ex) when (ItemService.IsUniqueViolation(ex))
        {
            return BadRequest(new { error = "Order already exists or duplicate line item." });
        }
    }
    
    [Authorize(Roles = "Admin,Expediter,Picker")]
    [HttpPatch("{externalOrderId}")]
    public async Task<ActionResult<OrderDto>> UpdateOrder(
        string externalOrderId,
        [FromBody] UpdateOrderMetadataRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var _ = await orderService.UpdateOrderMetadataAsync(externalOrderId, request, User, cancellationToken);
            var updatedOrder = await orderSelectors.GetOrderByExternalIdAsync(externalOrderId, cancellationToken);

            if (updatedOrder is null)
            {
                return NotFound(new { error = "Order not found" });
            }

            return Ok(updatedOrder.ToDto());
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
    }
    
    [Authorize(Roles = "Admin,Expediter,Picker")]
    [HttpGet("pickers")]
    public async Task<ActionResult<PickersResponseDto>> Pickers(CancellationToken cancellationToken)
    {
        var pickers = await orderService.ListPickersAsync(cancellationToken);
        return Ok(new PickersResponseDto(pickers));
    }
    
    [Authorize(Roles = "Admin,Expediter,Picker")]
    [HttpPatch("/order/{externalOrderId}/item/{itemId}")]
    public async Task<ActionResult<OrderItemDto>> UpdateOrderItemStatus(
        string externalOrderId,
        string itemId,
        [FromBody] UpdateOrderItemRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var _ = await orderService.UpdateOrderItemStatusAsync(
                externalOrderId,
                itemId,
                request,
                User,
                cancellationToken);
            var updatedOrderItem = await orderSelectors.GetOrderItemAsync(externalOrderId, itemId, cancellationToken);

            if (updatedOrderItem is null)
            {
                return NotFound(new { error = "Item not found" });
            }

            return Ok(updatedOrderItem.ToDto());
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = ex.Message });
        }
    }
}
