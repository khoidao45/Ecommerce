using Ecommerce.Data;
using Ecommerce.DTOs.Cart;
using Ecommerce.DTOs.Common;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services.Implementation;

public class CartServiceImpl : ICartService
{
    private readonly EcommerceDbContext _dbContext;

    public CartServiceImpl(EcommerceDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ResponseDto<CartDto>> GetCartAsync(string customerId)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<CartDto>.Failure("Invalid customer id");

        var cart = await GetOrCreateCartAsync(customerGuid);
        await _dbContext.Entry(cart).Collection(c => c.Items).Query()
            .Include(i => i.Product)!.ThenInclude(p => p!.Images)
            .LoadAsync();

        return ResponseDto<CartDto>.Success(MapCart(cart));
    }

    public async Task<ResponseDto<CartDto>> AddItemAsync(string customerId, AddCartItemDto dto)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<CartDto>.Failure("Invalid customer id");

        var product = await _dbContext.Products
            .Include(p => p.Images)
            .FirstOrDefaultAsync(p => p.ProductId == dto.ProductId && p.Status == ProductStatus.Active);

        if (product == null)
            return ResponseDto<CartDto>.Failure("Product not found");

        if (dto.Quantity <= 0)
            return ResponseDto<CartDto>.Failure("Quantity must be >= 1");

        if (product.Stock < dto.Quantity)
            return ResponseDto<CartDto>.Failure("Not enough stock");

        var cart = await GetOrCreateCartAsync(customerGuid);

        var existing = await _dbContext.CartItems.FirstOrDefaultAsync(i => i.CartId == cart.CartId && i.ProductId == product.ProductId);
        if (existing != null)
        {
            var newQty = existing.Quantity + dto.Quantity;
            if (product.Stock < newQty) return ResponseDto<CartDto>.Failure("Not enough stock");
            existing.Quantity = newQty;
            existing.UnitPriceSnapshot = product.Price;
            existing.UpdatedAt = DateTime.UtcNow;
        }
        else
        {
            var item = new CartItem
            {
                CartItemId = Guid.NewGuid(),
                CartId = cart.CartId,
                ProductId = product.ProductId,
                Quantity = dto.Quantity,
                UnitPriceSnapshot = product.Price,
                CreatedAt = DateTime.UtcNow
            };
            _dbContext.CartItems.Add(item);
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        return await GetCartAsync(customerId);
    }

    public async Task<ResponseDto<CartDto>> UpdateItemAsync(string customerId, Guid cartItemId, UpdateCartItemDto dto)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<CartDto>.Failure("Invalid customer id");

        var cart = await _dbContext.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerGuid);
        if (cart == null) return ResponseDto<CartDto>.Failure("Cart not found");

        var item = await _dbContext.CartItems.Include(i => i.Product).FirstOrDefaultAsync(i => i.CartItemId == cartItemId && i.CartId == cart.CartId);
        if (item == null) return ResponseDto<CartDto>.Failure("Cart item not found");

        if (dto.Quantity <= 0) return ResponseDto<CartDto>.Failure("Quantity must be >= 1");
        if (item.Product == null) return ResponseDto<CartDto>.Failure("Product not found");
        if (item.Product.Stock < dto.Quantity) return ResponseDto<CartDto>.Failure("Not enough stock");

        item.Quantity = dto.Quantity;
        item.UnitPriceSnapshot = item.Product.Price;
        item.UpdatedAt = DateTime.UtcNow;
        cart.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        return await GetCartAsync(customerId);
    }

    public async Task<ResponseDto<string>> RemoveItemAsync(string customerId, Guid cartItemId)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<string>.Failure("Invalid customer id");

        var cart = await _dbContext.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerGuid);
        if (cart == null) return ResponseDto<string>.Failure("Cart not found");

        var item = await _dbContext.CartItems.FirstOrDefaultAsync(i => i.CartItemId == cartItemId && i.CartId == cart.CartId);
        if (item == null) return ResponseDto<string>.Failure("Cart item not found");

        _dbContext.CartItems.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
        return ResponseDto<string>.Success(string.Empty, "Item removed");
    }

    public async Task<ResponseDto<string>> ClearCartAsync(string customerId)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<string>.Failure("Invalid customer id");

        var cart = await _dbContext.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerGuid);
        if (cart == null) return ResponseDto<string>.Success(string.Empty, "Cart cleared");

        var items = await _dbContext.CartItems.Where(i => i.CartId == cart.CartId).ToListAsync();
        _dbContext.CartItems.RemoveRange(items);
        cart.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
        return ResponseDto<string>.Success(string.Empty, "Cart cleared");
    }

    private async Task<Cart> GetOrCreateCartAsync(Guid customerId)
    {
        var cart = await _dbContext.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerId);
        if (cart != null) return cart;

        cart = new Cart
        {
            CartId = Guid.NewGuid(),
            CustomerId = customerId,
            CreatedAt = DateTime.UtcNow
        };
        _dbContext.Carts.Add(cart);
        await _dbContext.SaveChangesAsync();
        return cart;
    }

    private static CartDto MapCart(Cart cart)
    {
        var items = cart.Items.Select(i =>
        {
            var title = i.Product?.Title ?? string.Empty;
            var thumb = i.Product?.Images?.OrderBy(x => x.SortOrder).FirstOrDefault()?.Url;
            var unit = i.UnitPriceSnapshot;
            return new CartItemDto
            {
                CartItemId = i.CartItemId,
                ProductId = i.ProductId,
                Title = title,
                UnitPrice = unit,
                Quantity = i.Quantity,
                LineTotal = unit * i.Quantity,
                ThumbnailUrl = thumb
            };
        }).ToList();

        return new CartDto
        {
            CartId = cart.CartId,
            Items = items,
            Subtotal = items.Sum(x => x.LineTotal)
        };
    }
}

