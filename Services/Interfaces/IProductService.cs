using Ecommerce.DTOs.Products;
using Ecommerce.DTOs.Common;

namespace Ecommerce.Services.Interfaces;

public interface IProductService
{
    Task<ResponseDto<ProductDto>> CreateProductAsync(string sellerId, ProductCreateDto dto);
    Task<ResponseDto<ProductDto>> UpdateProductAsync(string sellerId, Guid productId, ProductUpdateDto dto);
    Task<ResponseDto<string>> DeleteProductAsync(string sellerId, Guid productId);
    Task<ResponseDto<ProductDto>> GetProductByIdAsync(Guid productId);
    Task<ResponseDto<List<ProductDto>>> GetProductsAsync();
    Task<ResponseDto<List<ProductDto>>> GetMyProductsAsync(string sellerId);
    Task<ResponseDto<ProductDto>> AddProductImageAsync(string sellerId, Guid productId, IFormFile file);
}

