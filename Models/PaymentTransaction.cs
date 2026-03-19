using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Ecommerce.Models;

public enum PaymentProvider
{
    PayOS = 0
}

public enum PaymentStatus
{
    Pending = 0,
    Paid = 1,
    Cancelled = 2,
    Failed = 3
}

public class PaymentTransaction
{
    [Key]
    public Guid PaymentTransactionId { get; set; }

    [Required]
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public PaymentProvider Provider { get; set; } = PaymentProvider.PayOS;

    [Required]
    public long OrderCode { get; set; }

    [MaxLength(2048)]
    public string? CheckoutUrl { get; set; }

    [MaxLength(2048)]
    public string? QrCode { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

