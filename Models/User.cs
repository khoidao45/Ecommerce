using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class User
{
    [Key]
    public Guid UserId { get; set; }

    [MaxLength(256)]
    public string UserName { get; set; } = string.Empty;

    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? PhoneNumber { get; set; }

    [MaxLength(256)]
    public string PasswordHash { get; set; } = string.Empty;

    [MaxLength(50)]
    public string UserRole { get; set; } = string.Empty;

    public bool IsVerified { get; set; }

    [MaxLength(16)]
    public string? VerificationToken { get; set; }

    public DateTime? VerificationTokenExpiry { get; set; }

    [MaxLength(16)]
    public string? ResetToken { get; set; }

    public DateTime? ResetTokenExpiry { get; set; }

    public string? RefreshToken { get; set; }
    public DateTime? RefreshTokenExpiry { get; set; }

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();
}

