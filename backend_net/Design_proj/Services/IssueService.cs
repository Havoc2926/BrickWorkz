using Design_proj.Data;
using Design_proj.DTOs;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Services;

public class IssueService(AppDbContext dbContext)
{
    public async Task<Issue> CreateIssueAsync(string externalOrderId, string createdByUserId,
        CreateIssueRequest request, CancellationToken cancellationToken)
    {
        var orderExists = await dbContext.Orders.AnyAsync(o => o.ExternalOrderId == externalOrderId, cancellationToken);

        if (!orderExists)
        {
            throw new InvalidOperationException("Order not found.");
        }
        
        var userExists = await dbContext.Users.AnyAsync(u => u.Id ==  createdByUserId, cancellationToken);

        if (!userExists)
        {
            throw new InvalidOperationException("User not found.");
        }

        string? itemId = string.IsNullOrWhiteSpace(request.ItemId) ? null : request.ItemId.Trim();
        if (itemId is not null)
        {
            var orderItemExists = await dbContext.OrderItems.AnyAsync(oi => oi.ExternalOrderId == externalOrderId && oi.ItemId == itemId, cancellationToken);

            if (!orderItemExists)
            {
                throw new InvalidOperationException("Item does not belong to this order.");
            }
        }

        var issue = new Issue
        {
            Id = Guid.NewGuid().ToString("N"),
            ExternalOrderId = externalOrderId,
            ItemId = itemId,
            CreatedByUserId = createdByUserId,
            Description = request.Description.Trim(),
            Status = IssueStatus.Open,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Issues.Add(issue);
        await dbContext.SaveChangesAsync(cancellationToken);

        return issue;

    }
    
}