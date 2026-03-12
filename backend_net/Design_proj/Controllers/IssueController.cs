using System.Security.Claims;
using Design_proj.DTOs;
using Design_proj.Services;
using Design_proj.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Design_Proj.Controllers;

[ApiController]
[Route("api/orders/{externalOrderId}/issues")]
[Authorize]
public class IssueController(IssueService issueService) : ControllerBase
{

    [Authorize(Roles = "Admin")]
    [HttpGet("/api/issues")]
    public async Task<ActionResult<IEnumerable<object>>> GetAllIssues(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        try
        {
            var issues = await issueService.GetAllIssuesAsync(status, cancellationToken);
            return Ok(issues.Select(ToResponse));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
    
    [HttpGet]
    public async Task<ActionResult<IEnumerable<object>>> GetIssuesByOrder(
        string externalOrderId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        try
        {
            var issues = await issueService.GetIssuesByOrderAsync(externalOrderId, status, cancellationToken);
            return Ok(issues.Select(ToResponse));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    [HttpGet("/api/items/{itemId}/issues")]
    public async Task<ActionResult<IEnumerable<object>>> GetIssuesByItem(
        string itemId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        try
        {
            var issues = await issueService.GetIssuesByItemAsync(itemId, status, cancellationToken);
            return Ok(issues.Select(ToResponse));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }
    
    [HttpPost]
    public async Task<ActionResult<object>> CreateIssue(string externalOrderId, [FromBody] CreateIssueRequest request,
        CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized(new { error = "User id claim is missing." });
        }

        try
        {
            var issue = await issueService.CreateIssueAsync(externalOrderId, userId, request, cancellationToken);

            return StatusCode(StatusCodes.Status201Created, new
            {
                id = issue.Id,
                external_order_id = issue.ExternalOrderId,
                item_id = issue.ItemId,
                description = issue.Description,
                status = issue.Status.ToString(),
                created_at = issue.CreatedAt
            });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPatch("{issueId}/status")]
    public async Task<ActionResult<object>> UpdateIssueStatus(string externalOrderId, string issueId,
        [FromBody] UpdateIssueStatusRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var issue = await issueService.UpdateIssueStatusAsync(externalOrderId, issueId, request, cancellationToken);
            return Ok(ToResponse(issue));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { error = ex.Message });
        }
    }

    private static object ToResponse(Issue issue) => new
    {
        id = issue.Id,
        external_order_id = issue.ExternalOrderId,
        item_id = issue.ItemId,
        description = issue.Description,
        status = issue.Status.ToString(),
        created_at = issue.CreatedAt,
        created_by_user_id = issue.CreatedByUserId
    };
    
    //Testing testing git

}
