using Ecommerce.Models;
using Net.payOS.Types;

namespace Ecommerce.Services.Interfaces;

public interface IPayOSService
{
    Task<(string checkoutUrl, string qrCode, long orderCode)> CreatePaymentLinkAsync(Order order);
    Task<PaymentLinkInformation> GetPaymentLinkInformationAsync(long orderCode);
}

