using Ecommerce.Configuration;
using Ecommerce.Models;
using Ecommerce.Services.Interfaces;
using Microsoft.Extensions.Options;
using Net.payOS;
using Net.payOS.Types;

namespace Ecommerce.Services.Implementation;

public class PayOSService : IPayOSService
{
    private const int MaxPayOSDescriptionLength = 25;
    private readonly PayOSSettings _settings;
    private PayOS? _payOS;

    public PayOSService(IOptions<PayOSSettings> payOSSettings)
    {
        _settings = payOSSettings.Value;
    }

    public async Task<(string checkoutUrl, string qrCode, long orderCode)> CreatePaymentLinkAsync(Order order)
    {
        EnsureInitialized();
        long orderCode = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        var items = order.Items.Select(i =>
            new ItemData(i.ProductTitleSnapshot, i.Quantity, (int)Math.Round(i.UnitPriceSnapshot, 0))
        ).ToList();

        var description = BuildPayOSDescription(orderCode);

        var paymentData = new PaymentData(
            orderCode,
            (int)Math.Round(order.TotalAmount, 0),
            description,
            items,
            _settings.CancelUrl,
            _settings.ReturnUrl
        );

        var result = await _payOS!.createPaymentLink(paymentData);
        return (result.checkoutUrl, result.qrCode, orderCode);
    }

    public Task<PaymentLinkInformation> GetPaymentLinkInformationAsync(long orderCode)
    {
        EnsureInitialized();
        return _payOS!.getPaymentLinkInformation(orderCode);
    }

    private static string BuildPayOSDescription(long orderCode)
    {
        var description = $"ORDER-{orderCode}";
        if (description.Length <= MaxPayOSDescriptionLength)
        {
            return description;
        }

        return description[..MaxPayOSDescriptionLength];
    }

    private void EnsureInitialized()
    {
        if (_payOS != null) return;

        if (string.IsNullOrWhiteSpace(_settings.ClientId)
            || string.IsNullOrWhiteSpace(_settings.ApiKey)
            || string.IsNullOrWhiteSpace(_settings.ChecksumKey)
            || _settings.ClientId.StartsWith("${", StringComparison.OrdinalIgnoreCase)
            || _settings.ApiKey.StartsWith("${", StringComparison.OrdinalIgnoreCase)
            || _settings.ChecksumKey.StartsWith("${", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("PayOS is not configured. Set CLIENT_ID, PAYOS_API_KEY, CHECKSUM_KEY environment variables.");
        }

        _payOS = new PayOS(_settings.ClientId, _settings.ApiKey, _settings.ChecksumKey);
    }
}

