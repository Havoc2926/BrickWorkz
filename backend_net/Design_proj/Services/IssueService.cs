using Design_proj.Data;
using Design_proj.DTOs;
using Design_proj.Models;
using Microsoft.EntityFrameworkCore;

namespace Design_proj.Services;

public class IssueService(AppDbContext dbContext)
{

    public async Task<List<Issue>> GetAllIssuesAsync(string? status, CancellationToken cancellationToken)
    {
        var query = dbContext.Issues
            .AsNoTracking()
            .OrderByDescending(i => i.CreatedAt)
            .AsQueryable();

        var parsedStatus = ParseStatusFilter(status);
        if (parsedStatus.HasValue)
        {
            query = query.Where(i => i.Status == parsedStatus.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
    
    public async Task<List<Issue>> GetIssuesByOrderAsync(
        string externalOrderId,
        string? status,
        CancellationToken cancellationToken)
    {
        var orderExists = await dbContext.Orders
            .AnyAsync(o => o.ExternalOrderId == externalOrderId, cancellationToken);

        if (!orderExists)
        {
            throw new KeyNotFoundException("Order not found.");
        }

        var query = dbContext.Issues
            .AsNoTracking()
            .Where(i => i.ExternalOrderId == externalOrderId)
            .OrderByDescending(i => i.CreatedAt)
            .AsQueryable();

        var parsedStatus = ParseStatusFilter(status);
        if (parsedStatus.HasValue)
        {
            query = query.Where(i => i.Status == parsedStatus.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }

    public async Task<List<Issue>> GetIssuesByItemAsync(
        string itemId,
        string? status,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Issues
            .AsNoTracking()
            .Where(i => i.ItemId == itemId)
            .OrderByDescending(i => i.CreatedAt)
            .AsQueryable();

        var parsedStatus = ParseStatusFilter(status);
        if (parsedStatus.HasValue)
        {
            query = query.Where(i => i.Status == parsedStatus.Value);
        }

        return await query.ToListAsync(cancellationToken);
    }
    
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
    
    public async Task<Issue> UpdateIssueStatusAsync(
        string externalOrderId,
        string issueId,
        UpdateIssueStatusRequest request,
        CancellationToken cancellationToken)
    {
        var issue = await dbContext.Issues
            .FirstOrDefaultAsync(i => i.ExternalOrderId == externalOrderId && i.Id == issueId, cancellationToken);

        if (issue is null)
        {
            throw new KeyNotFoundException("Issue not found.");
        }

        issue.Status = request.ParseStatus();
        await dbContext.SaveChangesAsync(cancellationToken);

        return issue;
    }
    
    private static IssueStatus? ParseStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        if (!Enum.TryParse<IssueStatus>(status, true, out var parsedStatus))
        {
            throw new InvalidOperationException("Invalid issue status filter.");
        }

        return parsedStatus;
    }
    
}
