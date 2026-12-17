using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace HostelManager.Services;

// Sends emails using MailKit + SMTP settings from User Secrets.
// If SMTP is not configured yet, it logs the email to the console so you can test safely.
public class EmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IConfiguration config, ILogger<EmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        string? host = _config["Email:SmtpHost"];
        string? user = _config["Email:SmtpUser"];
        string? password = _config["Email:SmtpPassword"];
        string? fromEmailConfig = _config["Email:FromEmail"];
        string fromEmail = string.IsNullOrWhiteSpace(fromEmailConfig) ? user ?? string.Empty : fromEmailConfig;
        int port = int.TryParse(_config["Email:SmtpPort"], out int p) ? p : 587;

        // Fall back to console logging when SMTP secrets are not configured.
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
        {
            _logger.LogInformation(
                "=== EMAIL (Console Fallback) ===\nTo: {To}\nSubject: {Subject}\nBody:\n{Body}\n================================",
                toEmail, subject, body);
            return;
        }

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(fromEmail));
        message.To.Add(MailboxAddress.Parse(toEmail));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.StartTls);
        await client.AuthenticateAsync(user, password);
        await client.SendAsync(new SmtpSendRequest(message));
        await client.DisconnectAsync(true);
    }
}
