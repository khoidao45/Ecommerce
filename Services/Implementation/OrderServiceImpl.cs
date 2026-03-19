using Ecommerce.Data;
using Ecommerce.DTOs.Common;
using Ecommerce.DTOs.Orders;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Services.Implementation;

public class OrderServiceImpl : IOrderService
{
    private readonly EcommerceDbContext _dbContext;
    private readonly IPayOSService _payOSService;

    public OrderServiceImpl(EcommerceDbContext dbContext, IPayOSService payOSService)
    {
        _dbContext = dbContext;
        _payOSService = payOSService;
    }

    public async Task<ResponseDto<CheckoutResponseDto>> CheckoutAsync(string customerId)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<CheckoutResponseDto>.Failure("Invalid customer id");

        var cart = await _dbContext.Carts.FirstOrDefaultAsync(c => c.CustomerId == customerGuid);
        if (cart == null) return ResponseDto<CheckoutResponseDto>.Failure("Cart is empty");

        var cartItems = await _dbContext.CartItems
            .Where(i => i.CartId == cart.CartId)
            .Include(i => i.Product)
            .ToListAsync();

        if (cartItems.Count == 0) return ResponseDto<CheckoutResponseDto>.Failure("Cart is empty");

        foreach (var item in cartItems)
        {
            if (item.Product == null || item.Product.Status != ProductStatus.Active)
                return ResponseDto<CheckoutResponseDto>.Failure("Cart contains unavailable product(s)");
            if (item.Product.Stock < item.Quantity)
                return ResponseDto<CheckoutResponseDto>.Failure($"Not enough stock for '{item.Product.Title}'");
        }

        var order = new Order
        {
            OrderId = Guid.NewGuid(),
            CustomerId = customerGuid,
            Status = OrderStatus.PendingPayment,
            CreatedAt = DateTime.UtcNow
        };

        var orderItems = cartItems.Select(ci =>
        {
            var unit = ci.Product!.Price;
            return new OrderItem
            {
                OrderItemId = Guid.NewGuid(),
                OrderId = order.OrderId,
                ProductId = ci.ProductId,
                ProductTitleSnapshot = ci.Product!.Title,
                Quantity = ci.Quantity,
                UnitPriceSnapshot = unit,
                LineTotal = unit * ci.Quantity
            };
        }).ToList();

        order.TotalAmount = orderItems.Sum(i => i.LineTotal);
        order.Items = orderItems;

        _dbContext.Orders.Add(order);
        _dbContext.OrderItems.AddRange(orderItems);

        foreach (var item in cartItems)
        {
            item.Product!.Stock -= item.Quantity;
            item.Product.UpdatedAt = DateTime.UtcNow;
        }

        _dbContext.CartItems.RemoveRange(cartItems);
        cart.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        (string checkoutUrl, string qrCode, long orderCode) payos;
        try
        {
            payos = await _payOSService.CreatePaymentLinkAsync(order);
        }
        catch (Exception ex)
        {
            var fallback = new CheckoutResponseDto
            {
                Order = MapOrder(order, orderItems),
                OrderCode = 0,
                CheckoutUrl = string.Empty
            };
            return ResponseDto<CheckoutResponseDto>.Success(fallback, $"Checkout created, but PayOS is not configured/failed: {ex.Message}");
        }

        var paymentTx = new PaymentTransaction
        {
            PaymentTransactionId = Guid.NewGuid(),
            OrderId = order.OrderId,
            Provider = PaymentProvider.PayOS,
            OrderCode = payos.orderCode,
            CheckoutUrl = payos.checkoutUrl,
            QrCode = payos.qrCode,
            Status = PaymentStatus.Pending,
            Amount = order.TotalAmount,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.PaymentTransactions.Add(paymentTx);
        await _dbContext.SaveChangesAsync();

        var response = new CheckoutResponseDto
        {
            Order = MapOrder(order, orderItems),
            OrderCode = payos.orderCode,
            CheckoutUrl = payos.checkoutUrl
        };

        return ResponseDto<CheckoutResponseDto>.Success(response, "Checkout created");
    }

    public async Task<ResponseDto<OrderDto>> GetOrderAsync(string customerId, Guid orderId)
    {
        if (!Guid.TryParse(customerId, out var customerGuid))
            return ResponseDto<OrderDto>.Failure("Invalid customer id");

        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderId == orderId && o.CustomerId == customerGuid);

        if (order == null) return ResponseDto<OrderDto>.Failure("Order not found");

        return ResponseDto<OrderDto>.Success(MapOrder(order, order.Items));
    }

    private static OrderDto MapOrder(Order order, IEnumerable<OrderItem> items)
    {
        return new OrderDto
        {
            OrderId = order.OrderId,
            Status = order.Status.ToString(),
            TotalAmount = order.TotalAmount,
            CreatedAt = order.CreatedAt,
            Items = items.Select(i => new OrderItemDto
            {
                OrderItemId = i.OrderItemId,
                ProductId = i.ProductId,
                ProductTitle = i.ProductTitleSnapshot,
                UnitPrice = i.UnitPriceSnapshot,
                Quantity = i.Quantity,
                LineTotal = i.LineTotal
            }).ToList()
        };
    }
}

