using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Design_proj.Models;

namespace Design_proj.DTOs;

public class CreateIssueRequest
{
    [JsonPropertyName("item_id")]
    public string? ItemId { get; set; }

    [Required]
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}

public class UpdateIssueStatusRequest
{
    [Required]
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;

    public IssueStatus ParseStatus()
    {
        if (!Enum.TryParse<IssueStatus>(Status, true, out var parsedStatus))
        {
            throw new InvalidOperationException("Invalid issue status.");
        }

        return parsedStatus;
    }
}