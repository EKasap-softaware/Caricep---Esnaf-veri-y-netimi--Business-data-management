using System.Net;
using System.Net.Mail;

namespace ksp1.Services.Email
{
    public sealed class ConfigurableEmailSender : IEmailSender
    {
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _environment;
        private readonly ILogger<ConfigurableEmailSender> _logger;

        public ConfigurableEmailSender(
            IConfiguration configuration,
            IHostEnvironment environment,
            ILogger<ConfigurableEmailSender> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        public async Task<EmailSendResult> SendAsync(EmailMessage message, string? previewUrl, CancellationToken cancellationToken = default)
        {
            var host = _configuration["Email:SmtpHost"];
            if (string.IsNullOrWhiteSpace(host))
            {
                await WriteOutboxAsync(message, previewUrl, cancellationToken);
                _logger.LogInformation("E-posta sunucusu bağlı değil. Doğrulama {Email} için kuyruğa alındı.", message.To);
                return new EmailSendResult
                {
                    SentToInbox = false,
                    PreviewUrl = previewUrl
                };
            }

            try
            {
                var from = _configuration["Email:From"] ?? "noreply@caricep.com.tr";
                var fromName = _configuration["Email:FromName"] ?? "Caricep";
                var port = int.TryParse(_configuration["Email:SmtpPort"], out var parsedPort) ? parsedPort : 587;
                var enableSsl = !string.Equals(_configuration["Email:EnableSsl"], "false", StringComparison.OrdinalIgnoreCase);

                using var client = new SmtpClient(host, port)
                {
                    EnableSsl = enableSsl,
                    DeliveryMethod = SmtpDeliveryMethod.Network
                };

                var user = _configuration["Email:SmtpUser"];
                var password = _configuration["Email:SmtpPassword"];
                if (!string.IsNullOrWhiteSpace(user))
                {
                    client.Credentials = new NetworkCredential(user, password);
                }

                using var mail = new MailMessage
                {
                    From = new MailAddress(from, fromName),
                    Subject = message.Subject,
                    Body = message.Body,
                    IsBodyHtml = false
                };
                mail.To.Add(message.To);
                await client.SendMailAsync(mail, cancellationToken);
                return new EmailSendResult { SentToInbox = true };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Doğrulama e-postası gönderilemedi: {Email}", message.To);
                await WriteOutboxAsync(message, previewUrl, cancellationToken);
                return new EmailSendResult
                {
                    SentToInbox = false,
                    PreviewUrl = _environment.IsDevelopment() ? previewUrl : null
                };
            }
        }

        private async Task WriteOutboxAsync(EmailMessage message, string? previewUrl, CancellationToken cancellationToken)
        {
            var folder = Path.Combine(_environment.ContentRootPath, "App_Data", "outbox");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, DateTime.UtcNow.ToString("yyyyMMddHHmmssfff") + ".txt");
            var body = message.Subject + Environment.NewLine + message.To + Environment.NewLine + previewUrl + Environment.NewLine + message.Body;
            await File.WriteAllTextAsync(file, body, cancellationToken);
        }
    }
}
