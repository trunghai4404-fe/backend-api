using Backend.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Options;

namespace Backend.Infrastructure.Email;


public class SmtpEmailSender : IEmailSender
{
    private readonly EmailSettings _Settings;

    public SmtpEmailSender(IOptions<EmailSettings> options)
    {
        _Settings = options.Value;
    }

    public async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_Settings.FromName, _Settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;

        var body = new BodyBuilder
        {
            HtmlBody = htmlBody
        };
        message.Body = body.ToMessageBody();

        using var client = new SmtpClient();
        var secureOption = _Settings.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;

        await client.ConnectAsync(_Settings.SmtpHost, _Settings.SmtpPort, secureOption, ct);
        await client.AuthenticateAsync(_Settings.Username, _Settings.Password, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(true, ct);
    }
}