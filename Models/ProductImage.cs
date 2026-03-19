using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Models;

public class ProductImage
{
    [Key]
    public Guid ProductImageId { get; set; }

    [Required]
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }

    [Required]
    [MaxLength(2048)]
    public string Url { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string PublicId { get; set; } = string.Empty;

    public int SortOrder { get; set; } = 0;
}

