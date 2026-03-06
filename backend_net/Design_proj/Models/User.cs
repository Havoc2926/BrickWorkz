using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
namespace Design_proj.Models;


public enum UserRole
{
    Admin,
    Expediter,
    Picker
}

public class User
{
    [Key]
    [MaxLength(100)]
    public string Id { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(100)]
    public string PasswordHash { get; set; } = string.Empty;

    public UserRole Role { get; set; } = UserRole.Picker;
    
    public DateTime CreatedAt { get; set; }
}