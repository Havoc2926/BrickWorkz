using System.Security.Claims;
using Design_proj.DTOs;
using Design_proj.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace Design_Proj.Controllers;

[ApiController]
[Route("api/orders/{externalOrderId}/issues")]
[Authorize]
public class IssueController(IssueService issueService) : ControllerBase
{
    [HttpPost]
    [route]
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
}