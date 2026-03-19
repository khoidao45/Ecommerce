using System.Security.Claims;
using Ecommerce.Common;
using Ecommerce.DTOs.Cart;
using Ecommerce.DTOs.Common;
using Ecommerce.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers;

[ApiController]
[Route("api/cart")]
[Authorize(Roles = AppRoles.Customer)]
public class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ResponseDto<CartDto>), 200)]
    public async Task<IActionResult> GetCart()
    {
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _cartService.GetCartAsync(customerId);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("items")]
    [ProducesResponseType(typeof(ResponseDto<CartDto>), 200)]
    public async Task<IActionResult> AddItem([FromBody] AddCartItemDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<CartDto>.Failure("Invalid request"));
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _cartService.AddItemAsync(customerId, dto);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPatch("items/{itemId:guid}")]
    [ProducesResponseType(typeof(ResponseDto<CartDto>), 200)]
    public async Task<IActionResult> UpdateItem(Guid itemId, [FromBody] UpdateCartItemDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<CartDto>.Failure("Invalid request"));
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _cartService.UpdateItemAsync(customerId, itemId, dto);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("items/{itemId:guid}")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> RemoveItem(Guid itemId)
    {
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _cartService.RemoveItemAsync(customerId, itemId);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> ClearCart()
    {
        var customerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _cartService.ClearCartAsync(customerId);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}

