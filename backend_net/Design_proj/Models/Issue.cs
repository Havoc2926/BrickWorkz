using Design_proj.Models;
using System.ComponentModel.DataAnnotations;

namespace Design_proj.Models;

public enum IssueStatus
{
    Open,
    Resolved,
    InProgress
}

public class Issue
{
    [Key] 
    public string Id { get; set; } = string.Empty;
    public string ExternalOrderId { get; set; } = string.Empty;
    public string? ItemId { get; set; }
    public string CreatedByUserId { get; set; } = string.Empty;
    public User CreatedByUser { get; set; } = null!;
    public string Description { get; set; } = string.Empty;
    public IssueStatus Status { get; set; } = IssueStatus.Open;
    public DateTime CreatedAt { get; set; }
    public Order Order { get; set; } = null!;
    public OrderItem? OrderItem { get; set; }
}