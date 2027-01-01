using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace HostelManager.Services;

// Sends emails using MailKit + SMTP settings from User Secrets or environment variables.
// If SMTP is not configured yet, it can log the email to the console in Development for safe testing.
public class EmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailSender> _logger;

    public EmailSender(IConfiguration config, ILogger<EmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_config["Email:SmtpHost"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:SmtpUser"]) &&
        !string.IsNullOrWhiteSpace(_config["Email:SmtpPassword"]);

    public async Task SendEmailAsync(string toEmail, string subject, string body)
    {
        await SendEmailAsync(toEmail, subject, body, allowConsoleFallback: true);
    }

    public async Task<bool> SendEmailAsync(string toEmail, string subject, string body, bool allowConsoleFallback)
    {
        if (!IsConfigured)
        {
            if (!allowConsoleFallback)
            {
                return false;
            }

            _logger.LogInformation(
                "=== EMAIL (Console Fallback) ===\nTo: {To}\nSubject: {Subject}\nBody:\n{Body}\n================================",
                toEmail, subject, body);
            return true;
        }

        string host = _config["Email:SmtpHost"]!;
        string user = _config["Email:SmtpUser"]!;
        string password = _config["Email:SmtpPassword"]!;
        string? fromEmailConfig = _config["Email:FromEmail"];
        string fromEmail = string.IsNullOrWhiteSpace(fromEmailConfig) ? user : fromEmailConfig;
        int port = int.TryParse(_config["Email:SmtpPort"], out int p) ? p : 587;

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
        return true;
    }
}
