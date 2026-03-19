using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class Cart
{
    [Key]
    public Guid CartId { get; set; }

    [Required]
    public Guid CustomerId { get; set; }
    public User? Customer { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public List<CartItem> Items { get; set; } = new();
}

