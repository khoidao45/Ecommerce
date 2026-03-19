using Ecommerce.DTOs.Common;
using Ecommerce.DTOs.Orders;

namespace Ecommerce.Services.Interfaces;

public interface IOrderService
{
    Task<ResponseDto<CheckoutResponseDto>> CheckoutAsync(string customerId);
    Task<ResponseDto<OrderDto>> GetOrderAsync(string customerId, Guid orderId);
}

