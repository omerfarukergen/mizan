using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Mizan.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(
            IConfiguration configuration,
            IHttpClientFactory httpClientFactory,
            ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        public bool AyarliMi =>
            !string.IsNullOrWhiteSpace(_configuration["EmailSettings:ResendApiKey"]) ||
            !string.IsNullOrWhiteSpace(_configuration["EmailSettings:SenderEmail"]) &&
            !string.IsNullOrWhiteSpace(_configuration["EmailSettings:AppPassword"]);

        public async Task<bool> SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(toEmail))
            {
                _logger.LogInformation("Alıcı e-posta adresi boş olduğu için gönderim atlandı. Konu: {Subject}", subject);
                return false;
            }

            // 1. Öncelik: Resend API (tek anahtarla hızlı ve güvenilir gönderim)
            var resendApiKey = _configuration["EmailSettings:ResendApiKey"];
            if (!string.IsNullOrWhiteSpace(resendApiKey))
            {
                return await SendViaResendAsync(resendApiKey, toEmail, subject, htmlBody, cancellationToken);
            }

            // 2. Öncelik: MailKit SMTP
            var smtpHost = _configuration["EmailSettings:SmtpHost"] ?? "smtp.gmail.com";
            var smtpPort = int.TryParse(_configuration["EmailSettings:SmtpPort"], out var port) ? port : 587;
            var senderName = _configuration["EmailSettings:SenderName"] ?? "Mizan Hatırlatıcı";
            var senderEmail = _configuration["EmailSettings:SenderEmail"];
            var appPassword = _configuration["EmailSettings:AppPassword"];

            if (string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(appPassword))
            {
                _logger.LogInformation(
                    "E-posta ayarları boş olduğu için gönderilmedi. Konu: {Subject}", subject);
                return false;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(senderName, senderEmail));
                message.To.Add(MailboxAddress.Parse(toEmail));
                message.Subject = subject;

                var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
                message.Body = bodyBuilder.ToMessageBody();

                using var client = new SmtpClient();
                await client.ConnectAsync(smtpHost, smtpPort, SecureSocketOptions.StartTls, cancellationToken);
                await client.AuthenticateAsync(senderEmail, appPassword, cancellationToken);
                await client.SendAsync(FormatOptions.Default, new MailKit.SendRequest(message), cancellationToken);
                await client.DisconnectAsync(true, cancellationToken);

                _logger.LogInformation("Hatırlatma e-postası SMTP ile gönderildi. Alıcı: {ToEmail}, Konu: {Subject}", toEmail, subject);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "SMTP e-posta gönderimi sırasında hata oluştu. Alıcı: {ToEmail}", toEmail);
                return false;
            }
        }

        private async Task<bool> SendViaResendAsync(string apiKey, string toEmail, string subject, string htmlBody, CancellationToken cancellationToken)
        {
            try
            {
                var fromAddress = _configuration["EmailSettings:ResendFrom"];
                if (string.IsNullOrWhiteSpace(fromAddress))
                {
                    fromAddress = "Mizan Hatırlatıcı <onboarding@resend.dev>";
                }

                var client = _httpClientFactory.CreateClient();
                using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey.Trim());

                var payload = new
                {
                    from = fromAddress,
                    to = new[] { toEmail },
                    subject,
                    html = htmlBody
                };

                request.Content = new StringContent(
                    JsonSerializer.Serialize(payload),
                    Encoding.UTF8,
                    "application/json");

                using var response = await client.SendAsync(request, cancellationToken);
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation("Hatırlatma e-postası Resend ile gönderildi. Alıcı: {ToEmail}, Konu: {Subject}", toEmail, subject);
                    return true;
                }

                _logger.LogError("Resend e-posta gönderimi başarısız oldu ({StatusCode}): {Body}", response.StatusCode, responseBody);
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resend API çağrısı sırasında hata oluştu. Alıcı: {ToEmail}", toEmail);
                return false;
            }
        }
    }
}
