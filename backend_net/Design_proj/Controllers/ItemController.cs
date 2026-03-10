using Design_proj.DTOs;
using Design_proj.Mapping;
using Design_proj.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Design_proj.Selectors;

namespace Design_proj.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ItemController(ItemService itemService, ItemSelectors itemSelectors) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<object>> ListItems([FromQuery] int limit = 500, CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
        {
            return BadRequest(new { error = "limit must be greater than 0" });
        }

        var items = await itemSelectors.ListItemsAsync(limit, cancellationToken);
        // var payload = items.Select(i => new
        // {
        //     item_id = i.ItemId,
        //     item_name = i.ItemName,
        //     price = i.Price
        // });
        var dtos = items.Select(i => i.ToDto()).ToList();

        return Ok(new ItemsResponseDto(dtos));
    }

    [HttpPost]
    public async Task<ActionResult<object>> CreateItem([FromBody] CreateItemRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var item = await itemService.CreateItemAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, new { item_id = item.ItemId });
        }
        catch (DbUpdateException ex) when (ItemService.IsUniqueViolation(ex))
        {
            return BadRequest(new { error = "Item with this item_id already exists." });
        }
    }

    [HttpGet("{itemId}")]
    public async Task<ActionResult<ItemDto>> ItemDetail(string itemId, CancellationToken cancellationToken)
    {
        var item = await itemSelectors.GetItemByItemIdAsync(itemId, cancellationToken);

        if (item is null)
        {
            return NotFound(new { error = "Item not found" });
        }

        return Ok(item.ToDto());
    }
}
