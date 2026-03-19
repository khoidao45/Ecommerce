using System.Security.Claims;
using Ecommerce.Common;
using Ecommerce.DTOs.Common;
using Ecommerce.DTOs.Orders;
using Ecommerce.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers;

[ApiController]
[Route("api/orders")]
[Authorize(Roles = AppRoles.Customer)]
public class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost("checkout")]
    [ProducesResponseType(typeof(ResponseDto<CheckoutResponseDto>), 200)]
    public async Task<IActionResult> Checkout()
    {
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _orderService.CheckoutAsync(customerId);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{orderId:guid}")]
    [ProducesResponseType(typeof(ResponseDto<OrderDto>), 200)]
    public async Task<IActionResult> GetOrder(Guid orderId)
    {
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _orderService.GetOrderAsync(customerId, orderId);
        return result.IsSuccess ? Ok(result) : NotFound(result);
    }
}

