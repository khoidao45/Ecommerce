using Ecommerce.Configuration;
using Ecommerce.Services.Interfaces;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Ecommerce.Services.Implementation;

public class EmailServiceImpl : IEmailService
{
    private readonly EmailSettings _settings;
    private readonly ILogger<EmailServiceImpl> _logger;

    public EmailServiceImpl(IOptions<EmailSettings> settings, ILogger<EmailServiceImpl> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(_settings.Username)
            || string.IsNullOrWhiteSpace(_settings.Password)
            || _settings.Username.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
            || _settings.Password.Contains("CHANGE_ME", StringComparison.OrdinalIgnoreCase)
            || _settings.Password.StartsWith("${", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Email not configured. To={ToEmail}, Subject={Subject}, Body={Body}", toEmail, subject, body);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.SenderName, _settings.SenderEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.SmtpServer, _settings.Port, MailKit.Security.SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(_settings.Username, _settings.Password);
        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}

