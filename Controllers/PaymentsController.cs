using Ecommerce.Common;
using Ecommerce.Data;
using Ecommerce.DTOs.Common;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Ecommerce.Controllers;

[ApiController]
[Route("api/payments")]
public class PaymentsController : ControllerBase
{
    private readonly EcommerceDbContext _dbContext;
    private readonly IPayOSService _payOSService;
    private readonly ILogger<PaymentsController> _logger;

    public PaymentsController(EcommerceDbContext dbContext, IPayOSService payOSService, ILogger<PaymentsController> logger)
    {
        _dbContext = dbContext;
        _payOSService = payOSService;
        _logger = logger;
    }

    [HttpGet("payos/{orderCode:long}")]
    [ProducesResponseType(typeof(ResponseDto<object>), 200)]
    public async Task<IActionResult> GetPayOSStatus(long orderCode)
    {
        var tx = await _dbContext.PaymentTransactions
            .Include(t => t.Order)
            .FirstOrDefaultAsync(t => t.OrderCode == orderCode);

        if (tx == null) return NotFound(ResponseDto<object>.Failure("Payment not found"));

        try
        {
            var info = await _payOSService.GetPaymentLinkInformationAsync(orderCode);
            var mappedStatus = MapPayOSStatus(info.status);
            var changed = ApplyPaymentStatus(tx, mappedStatus, "poll");

            if (changed)
            {
                await _dbContext.SaveChangesAsync();
            }

            return Ok(ResponseDto<object>.Success(new
            {
                orderCode,
                payosStatus = info.status,
                txStatus = tx.Status.ToString(),
                orderStatus = tx.Order?.Status.ToString()
            }, "Status updated"));
        }
        catch (Exception ex)
        {
            return BadRequest(ResponseDto<object>.Failure($"PayOS error: {ex.Message}"));
        }
    }

    // Minimal webhook endpoint (for demo). In production you'd validate signature/checksum.
    [HttpPost("payos/webhook")]
    [ProducesResponseType(typeof(ResponseDto<string>), 200)]
    public async Task<IActionResult> PayOSWebhook([FromBody] JsonElement payload)
    {
        try
        {
            if (!TryExtractOrderCode(payload, out var orderCode))
            {
                return BadRequest(ResponseDto<string>.Failure("Webhook payload missing orderCode"));
            }

            var payloadStatus = TryExtractStatus(payload, out var webhookStatusRaw)
                ? MapPayOSStatus(webhookStatusRaw)
                : null;

            PaymentStatus? resolvedStatus = payloadStatus;
            string payosRawStatus = webhookStatusRaw ?? string.Empty;

            // Prefer source-of-truth from PayOS API when available.
            try
            {
                var info = await _payOSService.GetPaymentLinkInformationAsync(orderCode);
                var apiStatus = MapPayOSStatus(info.status);
                if (apiStatus.HasValue)
                {
                    resolvedStatus = apiStatus;
                    payosRawStatus = info.status ?? payosRawStatus;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not query PayOS status for orderCode {OrderCode} while handling webhook", orderCode);
            }

            var tx = await _dbContext.PaymentTransactions
                .Include(t => t.Order)
                .FirstOrDefaultAsync(t => t.OrderCode == orderCode);

            if (tx == null) return NotFound(ResponseDto<string>.Failure("Payment not found"));

            var changed = ApplyPaymentStatus(tx, resolvedStatus, "webhook");
            if (changed)
            {
                await _dbContext.SaveChangesAsync();
            }

            return Ok(ResponseDto<string>.Success(string.Empty,
                $"Webhook processed. orderCode={orderCode}, payosStatus={payosRawStatus}, txStatus={tx.Status}"));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Webhook processing failed");
            return BadRequest(ResponseDto<string>.Failure($"Webhook error: {ex.Message}"));
        }
    }

    // Manual fallback when webhook cannot reach this service in production.
    [HttpPost("payos/manual-hook")]
    [HttpPost("payos/reconcile")]
    [Authorize(Roles = AppRoles.Seller)]
    [ProducesResponseType(typeof(ResponseDto<object>), 200)]
    public async Task<IActionResult> ManualPayOSHook([FromBody] ManualPayOSHookRequest request)
    {
        if (request.OrderCode <= 0)
        {
            return BadRequest(ResponseDto<object>.Failure("orderCode is required and must be > 0"));
        }

        var tx = await _dbContext.PaymentTransactions
            .Include(t => t.Order)
            .FirstOrDefaultAsync(t => t.OrderCode == request.OrderCode);

        if (tx == null)
        {
            return NotFound(ResponseDto<object>.Failure("Payment not found"));
        }

        PaymentStatus? resolvedStatus = null;
        string resolvedFrom = string.Empty;
        string rawStatus = string.Empty;

        if (request.QueryPayOSFirst)
        {
            try
            {
                var info = await _payOSService.GetPaymentLinkInformationAsync(request.OrderCode);
                resolvedStatus = MapPayOSStatus(info.status);
                rawStatus = info.status ?? string.Empty;
                if (resolvedStatus.HasValue)
                {
                    resolvedFrom = "payos";
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Manual hook could not query PayOS for orderCode {OrderCode}", request.OrderCode);
            }
        }

        if (!resolvedStatus.HasValue)
        {
            resolvedStatus = MapManualStatus(request.Status);
            rawStatus = request.Status ?? rawStatus;
            if (resolvedStatus.HasValue)
            {
                resolvedFrom = "manual";
            }
        }

        if (!resolvedStatus.HasValue)
        {
            return BadRequest(ResponseDto<object>.Failure(
                "Could not determine payment status. Provide status: PAID/CANCELLED/FAILED, or enable QueryPayOSFirst with valid PayOS config."));
        }

        var changed = ApplyPaymentStatus(tx, resolvedStatus, "manual-hook");
        if (changed)
        {
            await _dbContext.SaveChangesAsync();
        }

        return Ok(ResponseDto<object>.Success(new
        {
            orderCode = tx.OrderCode,
            changed,
            resolvedFrom,
            rawStatus,
            txStatus = tx.Status.ToString(),
            orderStatus = tx.Order?.Status.ToString(),
            updatedAt = tx.UpdatedAt
        }, changed ? "Manual hook applied" : "No state change"));
    }

    private bool ApplyPaymentStatus(PaymentTransaction tx, PaymentStatus? incomingStatus, string source)
    {
        if (!incomingStatus.HasValue)
        {
            return false;
        }

        var next = incomingStatus.Value;
        var now = DateTime.UtcNow;
        var changed = false;

        // Never downgrade from PAID due to duplicate/out-of-order callbacks.
        if (tx.Status == PaymentStatus.Paid && next != PaymentStatus.Paid)
        {
            _logger.LogInformation("Ignored payment status downgrade for orderCode {OrderCode} from {Current} to {Next} via {Source}",
                tx.OrderCode, tx.Status, next, source);
            return false;
        }

        if (tx.Status != next)
        {
            _logger.LogInformation("Payment status changed for orderCode {OrderCode}: {Previous} -> {Next} via {Source}",
                tx.OrderCode, tx.Status, next, source);

            tx.Status = next;
            tx.UpdatedAt = now;
            changed = true;
        }

        if (tx.Order == null)
        {
            return changed;
        }

        var targetOrderStatus = MapOrderStatus(next);
        if (!targetOrderStatus.HasValue)
        {
            return changed;
        }

        if (tx.Order.Status == OrderStatus.Paid && targetOrderStatus != OrderStatus.Paid)
        {
            _logger.LogInformation("Ignored order status downgrade for orderId {OrderId} from {Current} to {Next} via {Source}",
                tx.Order.OrderId, tx.Order.Status, targetOrderStatus, source);
            return changed;
        }

        if (tx.Order.Status != targetOrderStatus)
        {
            _logger.LogInformation("Order status changed for orderId {OrderId}: {Previous} -> {Next} via {Source}",
                tx.Order.OrderId, tx.Order.Status, targetOrderStatus, source);

            tx.Order.Status = targetOrderStatus.Value;
            tx.Order.UpdatedAt = now;
            changed = true;
        }

        return changed;
    }

    private static PaymentStatus? MapPayOSStatus(string? payOSStatus)
    {
        var status = (payOSStatus ?? string.Empty).Trim().ToUpperInvariant();

        return status switch
        {
            "PAID" => PaymentStatus.Paid,
            "CANCELLED" => PaymentStatus.Cancelled,
            "FAILED" => PaymentStatus.Failed,
            "EXPIRED" => PaymentStatus.Failed,
            _ => null
        };
    }

    private static PaymentStatus? MapManualStatus(string? inputStatus)
    {
        var status = (inputStatus ?? string.Empty).Trim().ToUpperInvariant();

        return status switch
        {
            "PAID" => PaymentStatus.Paid,
            "SUCCESS" => PaymentStatus.Paid,
            "CANCELLED" => PaymentStatus.Cancelled,
            "CANCELED" => PaymentStatus.Cancelled,
            "FAILED" => PaymentStatus.Failed,
            "EXPIRED" => PaymentStatus.Failed,
            _ => null
        };
    }

    private static OrderStatus? MapOrderStatus(PaymentStatus paymentStatus)
    {
        return paymentStatus switch
        {
            PaymentStatus.Paid => OrderStatus.Paid,
            PaymentStatus.Cancelled => OrderStatus.Cancelled,
            PaymentStatus.Failed => OrderStatus.Cancelled,
            _ => null
        };
    }

    private static bool TryExtractOrderCode(JsonElement payload, out long orderCode)
    {
        orderCode = 0;

        if (TryGetLong(payload, "orderCode", out orderCode))
        {
            return true;
        }

        if (payload.TryGetProperty("data", out var data)
            && TryGetLong(data, "orderCode", out orderCode))
        {
            return true;
        }

        return false;
    }

    private static bool TryExtractStatus(JsonElement payload, out string? status)
    {
        status = null;

        if (TryGetString(payload, "status", out status))
        {
            return true;
        }

        if (payload.TryGetProperty("data", out var data)
            && TryGetString(data, "status", out status))
        {
            return true;
        }

        return false;
    }

    private static bool TryGetLong(JsonElement element, string propertyName, out long value)
    {
        value = 0;
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.Number)
        {
            return property.TryGetInt64(out value);
        }

        if (property.ValueKind == JsonValueKind.String)
        {
            return long.TryParse(property.GetString(), out value);
        }

        return false;
    }

    private static bool TryGetString(JsonElement element, string propertyName, out string? value)
    {
        value = null;
        if (!element.TryGetProperty(propertyName, out var property))
        {
            return false;
        }

        if (property.ValueKind == JsonValueKind.String)
        {
            value = property.GetString();
            return !string.IsNullOrWhiteSpace(value);
        }

        if (property.ValueKind == JsonValueKind.Number
            || property.ValueKind == JsonValueKind.True
            || property.ValueKind == JsonValueKind.False)
        {
            value = property.ToString();
            return !string.IsNullOrWhiteSpace(value);
        }

        return false;
    }

    public sealed class ManualPayOSHookRequest
    {
        public long OrderCode { get; set; }
        public string? Status { get; set; }
        public bool QueryPayOSFirst { get; set; } = true;
    }
}

