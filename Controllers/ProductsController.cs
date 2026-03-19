using System.Security.Claims;
using Ecommerce.Common;
using Ecommerce.DTOs.Common;
using Ecommerce.DTOs.Products;
using Ecommerce.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Ecommerce.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _productService;

    public ProductsController(IProductService productService)
    {
        _productService = productService;
    }

    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ResponseDto<List<ProductDto>>), 200)]
    public async Task<IActionResult> GetProducts()
    {
        var result = await _productService.GetProductsAsync();
        return Ok(result);
    }

    [HttpGet("mine")]
    [HttpGet("my-products")]
    [HttpGet("~/api/seller/products")]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<List<ProductDto>>), 200)]
    [ProducesResponseType(typeof(ResponseDto<List<ProductDto>>), 401)]
    public async Task<IActionResult> GetMyProducts()
    {
        var sellerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        if (string.IsNullOrWhiteSpace(sellerId))
        {
            return Unauthorized(ResponseDto<List<ProductDto>>.Failure("Unauthorized"));
        }

        var result = await _productService.GetMyProductsAsync(sellerId);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(ResponseDto<ProductDto>), 200)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var result = await _productService.GetProductByIdAsync(id);
        if (!result.IsSuccess) return NotFound(result);
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<ProductDto>), 200)]
    public async Task<IActionResult> Create([FromBody] ProductCreateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<ProductDto>.Failure("Invalid request"));
        var sellerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _productService.CreateProductAsync(sellerId, dto);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<ProductDto>), 200)]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProductUpdateDto dto)
    {
        if (!ModelState.IsValid) return BadRequest(ResponseDto<ProductDto>.Failure("Invalid request"));
        var sellerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _productService.UpdateProductAsync(sellerId, id, dto);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var sellerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _productService.DeleteProductAsync(sellerId, id);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }

    [HttpPost("{id:guid}/images")]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<ProductDto>), 200)]
    public async Task<IActionResult> UploadImage(Guid id, IFormFile file)
    {
        var sellerId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? string.Empty;
        var result = await _productService.AddProductImageAsync(sellerId, id, file);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}

