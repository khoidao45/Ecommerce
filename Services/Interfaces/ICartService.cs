using Ecommerce.DTOs.Cart;
using Ecommerce.DTOs.Common;

namespace Ecommerce.Services.Interfaces;

public interface ICartService
{
    Task<ResponseDto<CartDto>> GetCartAsync(string customerId);
    Task<ResponseDto<CartDto>> AddItemAsync(string customerId, AddCartItemDto dto);
    Task<ResponseDto<CartDto>> UpdateItemAsync(string customerId, Guid cartItemId, UpdateCartItemDto dto);
    Task<ResponseDto<string>> RemoveItemAsync(string customerId, Guid cartItemId);
    Task<ResponseDto<string>> ClearCartAsync(string customerId);
}

