using Ecommerce.Data;
using Ecommerce.DTOs.Common;
using Ecommerce.DTOs.Products;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services.Implementation;

public class ProductServiceImpl : IProductService
{
    private readonly EcommerceDbContext _dbContext;
    private readonly IPhotoService _photoService;

    public ProductServiceImpl(EcommerceDbContext dbContext, IPhotoService photoService)
    {
        _dbContext = dbContext;
        _photoService = photoService;
    }

    public async Task<ResponseDto<ProductDto>> CreateProductAsync(string sellerId, ProductCreateDto dto)
    {
        if (!Guid.TryParse(sellerId, out var sellerGuid))
            return ResponseDto<ProductDto>.Failure("Invalid seller id");

        var user = await _dbContext.Users.FirstOrDefaultAsync(u => u.UserId == sellerGuid && u.IsActive);
        if (user == null)
            return ResponseDto<ProductDto>.Failure("Seller not found");

        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            SellerId = sellerGuid,
            Title = dto.Title,
            Description = dto.Description,
            Price = dto.Price,
            Stock = dto.Stock,
            Status = ProductStatus.Active,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Products.Add(product);
        await _dbContext.SaveChangesAsync();

        return ResponseDto<ProductDto>.Success(MapToDto(product), "Product created");
    }

    public async Task<ResponseDto<ProductDto>> UpdateProductAsync(string sellerId, Guid productId, ProductUpdateDto dto)
    {
        if (!Guid.TryParse(sellerId, out var sellerGuid))
            return ResponseDto<ProductDto>.Failure("Invalid seller id");

        var product = await _dbContext.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.SellerId == sellerGuid);

        if (product == null)
            return ResponseDto<ProductDto>.Failure("Product not found");

        product.Title = dto.Title;
        product.Description = dto.Description;
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        return ResponseDto<ProductDto>.Success(MapToDto(product), "Product updated");
    }

    public async Task<ResponseDto<string>> DeleteProductAsync(string sellerId, Guid productId)
    {
        if (!Guid.TryParse(sellerId, out var sellerGuid))
            return ResponseDto<string>.Failure("Invalid seller id");

        var product = await _dbContext.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.SellerId == sellerGuid);

        if (product == null)
            return ResponseDto<string>.Failure("Product not found");

        foreach (var image in product.Images)
        {
            if (!string.IsNullOrEmpty(image.PublicId))
            {
                await _photoService.DeletePhotoAsync(image.PublicId);
            }
        }

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync();

        return ResponseDto<string>.Success(string.Empty, "Product deleted");
    }

    public async Task<ResponseDto<ProductDto>> GetProductByIdAsync(Guid productId)
    {
        var product = await _dbContext.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.Status == ProductStatus.Active);

        if (product == null)
            return ResponseDto<ProductDto>.Failure("Product not found");

        return ResponseDto<ProductDto>.Success(MapToDto(product));
    }

    public async Task<ResponseDto<List<ProductDto>>> GetProductsAsync()
    {
        var products = await _dbContext.Products
            .Include(p => p.Images)
            .Where(p => p.Status == ProductStatus.Active)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = products.Select(MapToDto).ToList();
        return ResponseDto<List<ProductDto>>.Success(dtos);
    }

    public async Task<ResponseDto<List<ProductDto>>> GetMyProductsAsync(string sellerId)
    {
        if (!Guid.TryParse(sellerId, out var sellerGuid))
            return ResponseDto<List<ProductDto>>.Failure("Invalid seller id");

        var products = await _dbContext.Products
            .Include(p => p.Images)
            .Where(p => p.SellerId == sellerGuid)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = products.Select(MapToDto).ToList();
        return ResponseDto<List<ProductDto>>.Success(dtos);
    }

    public async Task<ResponseDto<ProductDto>> AddProductImageAsync(string sellerId, Guid productId, IFormFile file)
    {
        if (!Guid.TryParse(sellerId, out var sellerGuid))
            return ResponseDto<ProductDto>.Failure("Invalid seller id");

        var product = await _dbContext.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.ProductId == productId && p.SellerId == sellerGuid);

        if (product == null)
            return ResponseDto<ProductDto>.Failure("Product not found");

        if (file == null || file.Length == 0)
            return ResponseDto<ProductDto>.Failure("Image file is required");

        var uploadResult = await _photoService.AddPhotoAsync(file, "ecommerce/products");
        if (uploadResult.Error != null)
            return ResponseDto<ProductDto>.Failure($"Cloudinary error: {uploadResult.Error.Message}");

        var sortOrder = product.Images.Count == 0 ? 0 : product.Images.Max(i => i.SortOrder) + 1;

        var image = new ProductImage
        {
            ProductImageId = Guid.NewGuid(),
            ProductId = product.ProductId,
            Url = uploadResult.SecureUrl?.ToString() ?? string.Empty,
            PublicId = uploadResult.PublicId ?? string.Empty,
            SortOrder = sortOrder
        };

        _dbContext.ProductImages.Add(image);
        await _dbContext.SaveChangesAsync();

        await _dbContext.Entry(product).Collection(p => p.Images).LoadAsync();

        return ResponseDto<ProductDto>.Success(MapToDto(product), "Image added");
    }

    private static ProductDto MapToDto(Product product)
    {
        return new ProductDto
        {
            ProductId = product.ProductId,
            Title = product.Title,
            Description = product.Description,
            Price = product.Price,
            Stock = product.Stock,
            Status = product.Status.ToString(),
            CreatedAt = product.CreatedAt,
            Images = product.Images
                .OrderBy(i => i.SortOrder)
                .Select(i => new ProductImageDto
                {
                    ProductImageId = i.ProductImageId,
                    Url = i.Url,
                    SortOrder = i.SortOrder
                })
                .ToList()
        };
    }
}

