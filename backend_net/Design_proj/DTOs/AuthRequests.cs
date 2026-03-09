using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Design_proj.DTOs;

public class RegisterRequest
{
    [Required]
    [JsonPropertyName("first_name")]
    public string FirstName { get; set; } = string.Empty;
    
    [Required]
    
    [JsonPropertyName("last_name")]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress]
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8)]
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;
}

public class LoginRequest
{
    [Required, EmailAddress]
    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;
}