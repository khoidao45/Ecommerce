using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ecommerce.Models;

public enum OrderStatus
{
    PendingPayment = 0,
    Paid = 1,
    Cancelled = 2
}

public class Order
{
    [Key]
    public Guid OrderId { get; set; }

    [Required]
    public Guid CustomerId { get; set; }
    public User? Customer { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    public List<OrderItem> Items { get; set; } = new();
    public List<PaymentTransaction> Payments { get; set; } = new();
}

